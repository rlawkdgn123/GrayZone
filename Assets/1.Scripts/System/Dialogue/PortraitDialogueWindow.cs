using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 초상화, 보직, 이름, 대사를 띄우는 대화창입니다(Figma `Tutorial_text`).
/// </summary>
/// <remarks>
/// 다른 전투 HUD와 같은 방식입니다: UI를 만들지 않고, 씬에 미리 배치된 자식을 이름으로 찾아 값만 채웁니다.
/// <para>
/// 대사 뒤 반투명 박스는 처음부터 씬에 배치한 크기로 나오고, 폭은 바꾸지 않습니다. 대사가 대사 칸 폭을 넘으면
/// 아래로 줄을 바꾸고, 늘어난 줄 수만큼 박스 높이만 키웁니다. 박스는 씬에 배치한 가운데 높이를 지킨 채 위아래로 함께 커지고,
/// 대사 칸은 박스 위쪽에 붙어 있어 박스와 함께 올라갑니다. 박스의 pivot과 상관없이 같습니다.
/// </para>
/// 창이 나타날 때와 사라질 때 <see cref="m_fadeSeconds"/> 동안 페이드합니다. 줄이 바뀔 때도 사라졌다가 새 줄로 다시 나타납니다.
/// </remarks>
[DisallowMultipleComponent]
public sealed class PortraitDialogueWindow : DialogueWindow
{
    private const string ContentName = "Content";
    private const string BaseName = "Content/Base";
    private const string TextName = "Content/Base/Text";
    private const string PortraitName = "Content/Portrait";
    private const string RoleName = "Content/Role";
    private const string RoleLineName = "Content/RoleLine";
    private const string NameName = "Content/Name";

    [Header("References (비워두면 자식 이름으로 자동 탐색)")]
    [Tooltip("표시를 켜고 끌 루트입니다. 비어 있으면 자식 'Content'를 찾습니다.")]
    [SerializeField] private GameObject m_content;

    [Tooltip("페이드용 CanvasGroup입니다. 비어 있으면 Content에서 찾고, 없으면 페이드 없이 켜고 끕니다.")]
    [SerializeField] private CanvasGroup m_canvasGroup;

    [Tooltip("대사 뒤 반투명 박스입니다. 줄이 늘면 높이만 커집니다. 비어 있으면 'Content/Base'를 찾습니다.")]
    [SerializeField] private RectTransform m_base;

    [Tooltip("대사 텍스트입니다. 박스의 자식이어야 합니다. 폭은 씬에 배치한 값을 그대로 씁니다. 비어 있으면 'Content/Base/Text'를 찾습니다.")]
    [SerializeField] private TMP_Text m_text;

    [Tooltip("초상화 이미지입니다. 비어 있으면 'Content/Portrait'를 찾습니다.")]
    [SerializeField] private Image m_portrait;

    [Tooltip("보직 텍스트입니다. 비어 있으면 'Content/Role'을 찾습니다.")]
    [SerializeField] private TMP_Text m_role;

    [Tooltip("보직 아래 노란 선입니다. 보직이 없으면 함께 숨깁니다. 비어 있으면 'Content/RoleLine'을 찾습니다.")]
    [SerializeField] private GameObject m_roleLine;

    [Tooltip("이름 텍스트입니다. 비어 있으면 'Content/Name'을 찾습니다.")]
    [SerializeField] private TMP_Text m_name;

    /// <summary>보직·이름과 대사 사이에 최소로 둘 간격(px)입니다.</summary>
    private const float NameToTextGap = 8.0f;

    [Header("Fade")]
    [Min(0.0f)]
    [Tooltip("창이 나타나고 사라질 때 페이드 시간(초)입니다. 0이면 바로 켜고 끕니다.")]
    [SerializeField] private float m_fadeSeconds = 0.2f;

    [Header("Typing")]
    [Min(0.0f)]
    [Tooltip("초당 표시 글자 수입니다. 0이면 한 번에 표시합니다.")]
    [SerializeField] private float m_charactersPerSecond = 30.0f;

    private Coroutine m_typingRoutine;
    private System.Action m_pendingLine;
    private Coroutine m_fadeRoutine;
    private TMP_Text m_hintAction;
    private TMP_Text m_hintKey;
    private bool m_hintIntroduced;
    private float m_hintPulseEnd;
    private string m_lastHintAction;
    private string m_lastHintKey;

    public override bool CanRevealText => m_pendingLine != null || (m_typingRoutine != null && m_text != null
        && m_text.maxVisibleCharacters < m_text.textInfo.characterCount);

    /// <summary>씬에 배치된 박스 높이입니다. 한 줄일 때의 높이로 쓰며, 처음 찾을 때 한 번 기억합니다.</summary>
    private float m_baseHeight = -1.0f;

    /// <summary>씬에 배치된 대사 칸 높이입니다. 줄이 늘어난 만큼을 재는 기준입니다.</summary>
    private float m_textHeight = -1.0f;

    /// <summary>씬에 배치된 박스 위치입니다. 박스가 커져도 가운데 높이가 그대로이도록 옮길 때 기준으로 씁니다.</summary>
    private Vector2 m_basePosition;

    private void Reset()
    {
        AutoFindReferences();
    }

    private void Awake()
    {
        AutoFindReferences();
        SetVisibleImmediate(false);
    }

    private void OnDisable()
    {
        SetAdvanceHint(null, false);
        StopTyping();
        StopFade();
    }

    /// <inheritdoc/>
    public override void ShowLine(string speakerName, string role, string text, Sprite portrait)
    {
        AutoFindReferences();
        StopTyping();

        // 이미 떠 있으면 사라졌다가 새 줄로 다시 나타나게 합니다. 꺼져 있으면 바로 채우고 나타납니다.
        bool isVisible = m_content != null && m_content.activeSelf && m_canvasGroup != null && m_canvasGroup.alpha > 0.0f;
        if (isVisible && m_fadeSeconds > 0.0f && isActiveAndEnabled)
        {
            StopFade();
            m_pendingLine = () => ApplyLine(speakerName, role, text, portrait);
            m_fadeRoutine = StartCoroutine(SwapRoutine());
            return;
        }

        ApplyLine(speakerName, role, text, portrait);
        FadeTo(1.0f);
        if (m_text != null)
        {
            StartTyping();
        }
    }

    private IEnumerator SwapRoutine()
    {
        yield return FadeRoutine(0.0f, false);

        m_pendingLine?.Invoke();
        m_pendingLine = null;
        if (m_text != null)
        {
            StartTyping();
        }

        yield return FadeRoutine(1.0f, true);
    }

    private void ApplyLine(string speakerName, string role, string text, Sprite portrait)
    {
        if (m_portrait != null)
        {
            m_portrait.sprite = portrait;
            m_portrait.enabled = portrait != null;
        }

        bool hasRole = !string.IsNullOrWhiteSpace(role);
        if (m_role != null)
        {
            GameplayTextLocalization.SetText(m_role, hasRole ? role : string.Empty);
        }

        if (m_roleLine != null)
        {
            m_roleLine.SetActive(hasRole);
        }

        if (m_name != null)
        {
            GameplayTextLocalization.SetText(m_name, speakerName ?? string.Empty);
        }

        if (m_text != null)
        {
            GameplayTextLocalization.SetText(m_text, text ?? string.Empty);
            FitBaseHeight();
        }
    }

    /// <inheritdoc/>
    public override void Hide()
    {
        SetAdvanceHint(null, false);
        StopTyping();
        FadeTo(0.0f);
    }

    /// <inheritdoc/>
    public override float GetRevealSeconds(string text)
    {
        int length = string.IsNullOrEmpty(text) ? 0 : text.Length;
        float typing = m_charactersPerSecond > 0.0f ? length / m_charactersPerSecond : 0.0f;
        return m_fadeSeconds * 2.0f + typing;
    }

    /// <summary>
    /// 대사 줄 수에 맞춰 박스와 대사 칸의 높이를 바꾸고, 박스 가운데가 제자리에 있도록 박스를 옮깁니다.
    /// 한 줄이면 씬에 배치한 크기와 위치 그대로입니다.
    /// </summary>
    private void FitBaseHeight()
    {
        if (m_base == null)
        {
            return;
        }

        RectTransform textRect = m_text.rectTransform;
        float width = textRect.rect.width;

        // 한 줄 높이를 기준으로 늘어난 줄 수만큼만 키웁니다. 폰트 줄 높이와 Figma 글자 상자가 달라도 한 줄일 때는 배치한 크기 그대로입니다.
        float height = m_text.GetPreferredValues(m_text.text, width, float.PositiveInfinity).y;
        float oneLine = m_text.GetPreferredValues("가", width, float.PositiveInfinity).y;
        float extra = Mathf.Max(0.0f, height - oneLine);

        textRect.sizeDelta = new Vector2(textRect.sizeDelta.x, m_textHeight + extra);
        m_base.sizeDelta = new Vector2(m_base.sizeDelta.x, m_baseHeight + extra);

        // 가운데는 위치 + (0.5 - pivot) x 높이입니다. 높이가 extra만큼 늘어도 가운데가 같으려면 위치를 (pivot - 0.5) x extra만큼 옮깁니다.
        // pivot이 위쪽(1)이면 extra의 절반만큼 올라가, 박스가 위아래로 절반씩 커집니다.
        m_base.anchoredPosition = m_basePosition + new Vector2(0.0f, (m_base.pivot.y - 0.5f) * extra);
    }

    private void FadeTo(float target)
    {
        if (m_content == null)
        {
            return;
        }

        StopFade();
        if (target > 0.0f && !m_content.activeSelf)
        {
            if (m_canvasGroup != null)
            {
                m_canvasGroup.alpha = 0.0f;
            }

            m_content.SetActive(true);
        }

        if (m_canvasGroup == null || m_fadeSeconds <= 0.0f || !isActiveAndEnabled)
        {
            SetVisibleImmediate(target > 0.0f);
            return;
        }

        if (!m_content.activeSelf)
        {
            return;
        }

        m_fadeRoutine = StartCoroutine(FadeRoutine(target, true));
    }

    /// <param name="finish">켜면 끝난 뒤 표시 상태를 확정합니다(0이면 끔). 줄 교체 중간처럼 이어서 다시 나타날 때는 끕니다.</param>
    private IEnumerator FadeRoutine(float target, bool finish)
    {
        // 사라지는 중에 다음 줄이 오면 지금 투명도에서 다시 올라오므로, 줄이 바뀔 때 깜빡이지 않습니다.
        float start = m_canvasGroup.alpha;
        float duration = m_fadeSeconds * Mathf.Abs(target - start);
        float elapsed = 0.0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            m_canvasGroup.alpha = Mathf.Lerp(start, target, elapsed / duration);
            yield return null;
        }

        if (!finish)
        {
            m_canvasGroup.alpha = target;
            yield break;
        }

        m_fadeRoutine = null;
        SetVisibleImmediate(target > 0.0f);
    }

    private void StopFade()
    {
        m_pendingLine = null;
        if (m_fadeRoutine != null)
        {
            StopCoroutine(m_fadeRoutine);
            m_fadeRoutine = null;
        }
    }

    public override bool TryRevealText()
    {
        if (!CanRevealText)
        {
            return false;
        }

        System.Action pendingLine = m_pendingLine;
        StopFade();
        pendingLine?.Invoke();
        StopTyping();
        if (m_text != null)
        {
            m_text.maxVisibleCharacters = int.MaxValue;
        }

        SetVisibleImmediate(true);
        return true;
    }

    public override void SetAdvanceHint(string key, bool reveal)
    {
        if (string.IsNullOrEmpty(key) || !isActiveAndEnabled || m_base == null || m_text == null
            || !m_base.gameObject.activeInHierarchy)
        {
            if (m_hintKey != null && m_hintKey.gameObject.activeSelf)
            {
                m_hintKey.gameObject.SetActive(false);
                m_hintAction.gameObject.SetActive(false);
                m_hintPulseEnd = 0f;
            }
            return;
        }

        if (m_hintKey == null)
        {
            // Final's dialogue body ends 22 units above the panel bottom, also on wrapped lines.
            m_hintKey = MakeHintLabel("AdvanceKey", -144f, 28f, TextAlignmentOptions.Center);
            m_hintAction = MakeHintLabel("AdvanceAction", -113f, 104f, TextAlignmentOptions.Left);
        }

        if (!m_hintKey.gameObject.activeSelf)
        {
            m_hintKey.gameObject.SetActive(true);
            m_hintAction.gameObject.SetActive(true);
        }

        if (m_lastHintKey != key)
        {
            m_lastHintKey = key;
            m_hintKey.text = "[" + key + "]";
        }

        string action = reveal ? "바로 읽기" : "대사 넘기기";
        if (m_lastHintAction != action)
        {
            m_lastHintAction = action;
            GameplayTextLocalization.SetText(m_hintAction, action);
        }

        const float pulseSeconds = 0.45f;
        if (!m_hintIntroduced)
        {
            m_hintIntroduced = true;
            m_hintPulseEnd = Time.unscaledTime + pulseSeconds;
        }
        float pulse = Mathf.Clamp01((m_hintPulseEnd - Time.unscaledTime) / pulseSeconds);
        m_hintKey.color = Color.Lerp(Color.white, new Color(1f, 0.8f, 0.23f), pulse);
        float scale = 1f + 0.12f * pulse;
        if (!Mathf.Approximately(m_hintKey.rectTransform.localScale.x, scale))
            m_hintKey.rectTransform.localScale = Vector3.one * scale;
    }

    private TMP_Text MakeHintLabel(string labelName, float left, float width, TextAlignmentOptions alignment)
    {
        var go = new GameObject(labelName, typeof(RectTransform), typeof(TextMeshProUGUI));
        var label = go.GetComponent<TextMeshProUGUI>();
        var rect = label.rectTransform;
        rect.SetParent(m_base, false);
        rect.anchorMin = rect.anchorMax = Vector2.right;
        rect.sizeDelta = new Vector2(width, 18f);
        rect.anchoredPosition = new Vector2(left + width * 0.5f, 11f);
        label.font = m_text.font;
        label.fontSharedMaterial = m_text.fontSharedMaterial;
        label.fontSize = 15f;
        label.color = new Color(0.88f, 0.88f, 0.88f);
        label.alignment = alignment;
        label.raycastTarget = false;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        return label;
    }

    private void StartTyping()
    {
        StopTyping();
        if (m_charactersPerSecond <= 0.0f || !isActiveAndEnabled)
        {
            m_text.maxVisibleCharacters = int.MaxValue;
            return;
        }

        m_typingRoutine = StartCoroutine(TypeRoutine());
    }

    private void StopTyping()
    {
        if (m_typingRoutine != null)
        {
            StopCoroutine(m_typingRoutine);
            m_typingRoutine = null;
        }
    }

    private IEnumerator TypeRoutine()
    {
        m_text.ForceMeshUpdate();
        int total = m_text.textInfo.characterCount;
        m_text.maxVisibleCharacters = 0;

        // 컷신이나 안내 중에 게임 시간이 멈춰도 글자가 이어서 나오도록 실제 시간으로 셉니다.
        float elapsed = 0.0f;
        while (m_text.maxVisibleCharacters < total)
        {
            elapsed += Time.unscaledDeltaTime;
            m_text.maxVisibleCharacters = Mathf.Min(total, Mathf.FloorToInt(elapsed * m_charactersPerSecond));
            yield return null;
        }

        m_typingRoutine = null;
    }

    private void SetVisibleImmediate(bool visible)
    {
        if (m_canvasGroup != null)
        {
            m_canvasGroup.alpha = visible ? 1.0f : 0.0f;
        }

        if (m_content != null && m_content.activeSelf != visible)
        {
            m_content.SetActive(visible);
        }
    }

    private void AutoFindReferences()
    {
        if (m_content == null)
        {
            Transform content = transform.Find(ContentName);
            m_content = content != null ? content.gameObject : null;
        }

        if (m_canvasGroup == null && m_content != null)
        {
            m_canvasGroup = m_content.GetComponent<CanvasGroup>();
        }

        if (m_base == null)
        {
            m_base = transform.Find(BaseName) as RectTransform;
        }

        if (m_text == null)
        {
            m_text = FindChild<TMP_Text>(TextName);
        }

        if (m_portrait == null)
        {
            m_portrait = FindChild<Image>(PortraitName);
        }

        if (m_role == null)
        {
            m_role = FindChild<TMP_Text>(RoleName);
        }

        if (m_roleLine == null)
        {
            Transform line = transform.Find(RoleLineName);
            m_roleLine = line != null ? line.gameObject : null;
        }

        if (m_name == null)
        {
            m_name = FindChild<TMP_Text>(NameName);
        }

        // 한 줄일 때 크기는 씬에 배치한 값입니다. 줄 수에 따라 바꾸기 전에 한 번만 기억합니다.
        if (m_baseHeight < 0.0f && m_base != null)
        {
            m_baseHeight = m_base.sizeDelta.y;
            m_basePosition = m_base.anchoredPosition;
        }

        if (m_textHeight < 0.0f && m_text != null)
        {
            m_textHeight = m_text.rectTransform.sizeDelta.y;
            LimitWidthBeforeText(m_role);
            LimitWidthBeforeText(m_name);
        }
    }

    /// <summary>
    /// 보직·이름 칸이 대사 칸을 넘지 않게 오른쪽 끝을 당깁니다. 긴 번역문(Dohyeon 등)은 이 폭에 맞춰 글자가 작아집니다.
    /// </summary>
    private void LimitWidthBeforeText(TMP_Text label)
    {
        if (label == null)
        {
            return;
        }

        RectTransform rect = label.rectTransform;
        RectTransform text = m_text.rectTransform;
        float textLeft = rect.InverseTransformPoint(text.TransformPoint(text.rect.min)).x;
        float excess = rect.rect.xMax - (textLeft - NameToTextGap);
        if (excess <= 0.0f || excess >= rect.rect.width)
        {
            return;
        }

        // 왼쪽 끝은 그대로 두고 오른쪽만 줄입니다.
        rect.sizeDelta -= new Vector2(excess, 0.0f);
        rect.anchoredPosition -= new Vector2(excess * rect.pivot.x, 0.0f);
    }

    private T FindChild<T>(string path) where T : Component
    {
        Transform child = transform.Find(path);
        return child != null ? child.GetComponent<T>() : null;
    }
}
