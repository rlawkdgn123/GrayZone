using System.Text.RegularExpressions;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 튜토리얼 페이지를 화면에 그리는 공용 템플릿입니다. 페이지 순서와 넘김 조건은 <see cref="TutorialManager"/>가 정합니다.
/// </summary>
/// <remarks>
/// 다른 전투 HUD와 같은 방식입니다: 이 컴포넌트는 UI를 만들지 않고, 씬에 미리 배치된 자식을
/// 이름으로 찾아 값(텍스트, 이미지, 표시 여부)만 채웁니다. 레이아웃은 씬에서 조정합니다(Figma `Tutorial HUD` 기준).
///
/// 튜토리얼이 떠 있는 동안 좌측 공지(<see cref="m_noticeRoot"/>)도 함께 띄웁니다. 공지 문구는 씬에 적어 둔 그대로입니다.
///
/// 페이지에 <see cref="TutorialPage.OverridePrefab"/>이 있으면 공용 패널을 끄고 그 프리팹을 이 오브젝트 아래에 띄웁니다.
/// 프리팹 안에 Title/Body/Hint/Image/KeyIcon 이름의 자식이 있으면 같은 내용을 채웁니다.
/// </remarks>
[DisallowMultipleComponent]
public class DefenseTutorialOverlay : MonoBehaviour
{
    private const string PanelName = "Panel";
    private const string TitleName = "Title";
    private const string BodyName = "Body";
    private const string HintName = "Hint";
    private const string ImageName = "Image";
    private const string KeyIconName = "KeyIcon";
    private const string NoticeName = "Notice";
    private const string KeyGaugeFillName = "KeyGauge/Fill";

    [Header("References (비워두면 자식 이름으로 자동 탐색)")]
    [Tooltip("안내 패널 루트입니다. 이 오브젝트를 켜고 끄는 것으로 표시를 전환합니다. 비어 있으면 자식 'Panel'을 찾습니다.")]
    [SerializeField] private GameObject m_panelRoot;

    [Tooltip("페이지 제목 텍스트입니다. 선택 항목이며, 비어 있으면 패널 아래 'Title'을 찾습니다.")]
    [SerializeField] private TMP_Text m_titleText;

    [Tooltip("안내 본문 텍스트입니다. 비어 있으면 자식 'Body'를 찾습니다.")]
    [SerializeField] private TMP_Text m_bodyText;

    [Tooltip("하단 안내 텍스트입니다. 비어 있으면 자식 'Hint'를 찾습니다.")]
    [SerializeField] private TMP_Text m_hintText;

    [Tooltip("페이지 이미지입니다. 선택 항목이며, 비어 있으면 패널 아래 'Image'를 찾습니다.")]
    [SerializeField] private Image m_image;

    [Tooltip("본문 사이에 끼워 넣는 키 아이콘입니다. 선택 항목이며, 비어 있으면 패널 아래 'KeyIcon'을 찾습니다.")]
    [SerializeField] private Image m_keyIcon;

    [Tooltip("넘김 키 게이지의 채움 링입니다(Image, Filled / Radial 360). 선택 항목이며, 비어 있으면 패널 아래 'KeyGauge/Fill'을 찾습니다.")]
    [SerializeField] private Image m_keyGaugeFill;

    [Tooltip("튜토리얼과 함께 띄울 좌측 공지 루트입니다. 선택 항목이며, 비어 있으면 자식 'Notice'를 찾습니다.")]
    [SerializeField] private GameObject m_noticeRoot;

    [Header("Text")]
    [Min(0.0f)]
    [Tooltip("본문 줄 간격(px)입니다. Figma 본문은 39px입니다. 0이면 폰트 기본 줄 간격을 씁니다.")]
    [SerializeField] private float m_bodyLineHeight = 39.0f;

    [Header("Compact")]
    [Range(0.2f, 1.0f)]
    [Tooltip("압축 표시(2회차 시작 안내)에서 패널 높이를 원래 높이의 몇 배로 줄일지입니다. 위쪽은 그대로 두고 아래를 잘라냅니다.")]
    [SerializeField] private float m_compactHeightRatio = 0.5f;

    [Header("Sorting")]
    [Tooltip("안내 창을 그리는 순서입니다. 구조 대기·방어선·목표 마커(0)와 키 안내(500) 위, 결과·게임오버 화면(1000) 아래에 둡니다.")]
    [SerializeField] private int m_sortingOrder = 800;

    /// <summary>현재 페이지를 대신 그리고 있는 프리팹 인스턴스입니다.</summary>
    private GameObject m_overrideInstance;

    /// <summary>프리팹 인스턴스 안의 넘김 키 게이지 채움 링입니다. 없으면 null입니다.</summary>
    private Image m_overrideGaugeFill;
    private static readonly Regex KeyIconTag = new("<key=([^>]+)>");

    /// <summary>글자 기준선에서 키 이미지 가운데까지의 높이입니다(글자 크기 대비). 대문자 높이의 절반입니다.</summary>
    private const float KeyIconCenterRatio = 0.35f;

    /// <summary>키 이미지와 옆 글자 사이 간격(px)입니다.</summary>
    private const float KeyIconGap = 6.0f;

    /// <summary>번역한 제목이 쓸 수 있는 너비(px)입니다. 원문 길이에 맞춘 좁은 칸이면 창마다 제목 크기가 달라집니다.</summary>
    private const float TranslatedTitleWidth = 543.0f;
    private TutorialPage? m_overridePage;
    private (TMP_Text Label, string Text) m_overrideTitle;
    private (TMP_Text Label, string Text) m_overrideBody;
    private (TMP_Text Label, string Text) m_overrideHint;
    private Transform m_overrideKeyIcons;
    private bool m_overrideIconsVisible;
    private TextWrappingModes m_overrideBodyWrapping;
    private float m_overrideBodyWidth;
    private (Vector2 Position, Vector2 Size) m_overrideTitleRect;
    private RectTransform m_overrideHintIcon;
    private Vector2 m_overrideHintPosition;
    private Vector2 m_overrideHintIconPosition;
    private readonly List<(RectTransform Icon, Vector2 Position, bool Active)> m_overrideIcons = new();

    /// <summary>압축 표시 중인지 여부입니다.</summary>
    private bool m_isCompact;

    /// <summary>원래 레이아웃을 기억했는지 여부입니다. 압축 표시에서 되돌릴 때 씁니다.</summary>
    private bool m_hasFullLayout;
    private Vector2 m_fullPanelSize;
    private Vector2 m_fullPanelPosition;
    private float m_fullBodyHeight;
    private Rect m_fullPanelUv;
    private Vector2 m_fullHintPosition;
    private Vector2 m_fullGaugePosition;

    /// <summary>Awake 전에 Show가 불렸는지입니다. 오브젝트가 꺼진 채 시작해 Awake가 늦게 돌 때 표시를 덮어쓰지 않기 위해 씁니다.</summary>
    private bool m_showRequested;

    /// <summary>템플릿에 적혀 있던 공용 패널 제목입니다. 대화창으로 빌려 쓰며 화자 이름으로 바꾼 뒤 되돌릴 때 씁니다.</summary>
    private string m_templateTitle;

    /// <summary>안내가 현재 표시 중인지 여부입니다.</summary>
    public bool IsShown => (m_panelRoot != null && m_panelRoot.activeSelf) || m_overrideInstance != null;

    private void Reset()
    {
        AutoFindReferences();
    }

    private void Awake()
    {
        AutoFindReferences();
        EnsureSortingCanvas();
        GameplayTextLocalization.LanguageChanged += RefreshLanguage;

        // 첫 페이지는 TutorialManager가 띄웁니다. 매니저가 없으면 안내는 뜨지 않습니다.
        if (!m_showRequested)
        {
            SetPanelVisible(false);
            SetNoticeVisible(false);
        }
    }

    /// <summary>
    /// 이 안내 창에 정렬 전용 캔버스를 붙여 <see cref="m_sortingOrder"/> 순서로 그립니다.
    /// </summary>
    /// <remarks>
    /// 구조 대기·방어선·목표 마커는 정렬 0인 별도 캔버스나 같은 HUD 캔버스의 형제라 그리는 순서가 정해져 있지 않아,
    /// 마커가 창을 덮을 수 있었습니다. 자체 캔버스로 정렬값을 올려 항상 마커 위에 그립니다.
    /// </remarks>
    private void EnsureSortingCanvas()
    {
        Canvas canvas = GetComponent<Canvas>();
        if (canvas == null)
        {
            canvas = gameObject.AddComponent<Canvas>();
        }

        canvas.overrideSorting = true;
        canvas.sortingOrder = m_sortingOrder;

        // 창 안 버튼·스크롤이 클릭을 받도록 캔버스마다 필요한 레이캐스터를 붙입니다.
        if (GetComponent<GraphicRaycaster>() == null)
        {
            gameObject.AddComponent<GraphicRaycaster>();
        }
    }

    /// <summary>
    /// 페이지 내용을 표시합니다. 이전 페이지가 띄운 프리팹은 제거합니다.
    /// </summary>
    public void Show(TutorialPage page)
    {
        m_showRequested = true;
        AutoFindReferences();
        ClearOverride();
        ApplyCompactLayout(false);
        SetNoticeVisible(true);

        if (page.OverridePrefab != null)
        {
            SpawnOverride(page.OverridePrefab);
            FillByName(m_overrideInstance.transform, page);
            return;
        }

        ApplyPage(m_titleText, m_bodyText, m_hintText, m_image, m_keyIcon, page);
        FitPanelToBody(true);
        SetPanelVisible(true);
    }

    private void OnDestroy()
    {
        GameplayTextLocalization.LanguageChanged -= RefreshLanguage;
    }

    /// <summary>
    /// 완성된 튜토리얼 패널을 띄웁니다. 한국어가 아니면 페이지 데이터의 번역 문구를 프리팹 텍스트 칸에 표시합니다.
    /// </summary>
    /// <remarks>
    /// 프리팹 루트는 화면(1920x1080) 기준으로 자리를 잡아 둡니다. 넘김 키 게이지는 프리팹 안 'KeyGauge/Fill'을 채웁니다.
    /// </remarks>
    public void ShowPrefab(GameObject panelPrefab, TutorialPage page)
    {
        m_showRequested = true;
        AutoFindReferences();
        ClearOverride();
        ApplyCompactLayout(false);
        SetNoticeVisible(true);
        SpawnOverride(panelPrefab);
        Transform root = m_overrideInstance.transform;
        m_overridePage = page;
        m_overrideTitle = CaptureText(root, TitleName);
        m_overrideBody = CaptureText(root, BodyName);
        m_overrideHint = CaptureText(root, HintName);
        m_overrideBodyWrapping = m_overrideBody.Label != null ? m_overrideBody.Label.textWrappingMode : TextWrappingModes.NoWrap;
        m_overrideBodyWidth = m_overrideBody.Label != null ? m_overrideBody.Label.rectTransform.sizeDelta.x : 0.0f;
        m_overrideKeyIcons = FindDescendant<Transform>(root, "KeyIcons");
        m_overrideIconsVisible = m_overrideKeyIcons != null && m_overrideKeyIcons.gameObject.activeSelf;
        CaptureKeyIcons();
        CaptureTitleAndHint(root);
        RefreshLanguage(GameplayTextLocalization.Language);
    }

    private static (TMP_Text Label, string Text) CaptureText(Transform root, string name)
    {
        TMP_Text label = FindDescendant<TMP_Text>(root, name);
        return (label, label != null ? GameplayTextLocalization.GetOriginalText(label) : null);
    }

    private void RefreshLanguage(SettingsLanguage language)
    {
        if (!m_overridePage.HasValue || m_overrideInstance == null)
        {
            if (m_panelRoot != null && m_panelRoot.activeSelf && !m_isCompact)
            {
                FitPanelToBody(true);
            }
            return;
        }

        TutorialPage page = m_overridePage.Value;
        bool replaceBody = language != SettingsLanguage.Korean && GameplayTextLocalization.Translate(page.Body) != page.Body;
        RestoreKeyIcons();
        if (m_overrideBody.Label != null)
        {
            m_overrideBody.Label.textWrappingMode = replaceBody ? TextWrappingModes.Normal : m_overrideBodyWrapping;

            // 원문 길이에 맞춘 좁은 칸이면 번역문이 일찍 줄바꿈됩니다. 창 오른쪽에도 왼쪽과 같은 여백만 남기고 넓힙니다.
            RectTransform body = m_overrideBody.Label.rectTransform;
            float panelWidth = ((RectTransform)m_overrideInstance.transform).rect.width;
            float width = replaceBody ? Mathf.Max(m_overrideBodyWidth, panelWidth - 2.0f * body.anchoredPosition.x) : m_overrideBodyWidth;
            body.sizeDelta = new Vector2(width, body.sizeDelta.y);
        }

        WidenTitle(language != SettingsLanguage.Korean);
        ApplyPrefabText(m_overrideTitle, page.Title);
        if (replaceBody && m_overrideBody.Label != null)
        {
            ApplyBodyWithKeyIcons(GameplayTextLocalization.Translate(page.Body));
        }
        else
        {
            ApplyPrefabText(m_overrideBody, page.Body);
        }

        ApplyPrefabText(m_overrideHint, FindDescendant<Transform>(m_overrideInstance.transform, "HintKey") != null
            ? "를 길게 누르면 안내를 넘깁니다."
            : page.Hint);
        AlignHint(language != SettingsLanguage.Korean);
    }

    /// <summary>프리팹에 배치된 키 이미지의 원래 자리를 기억합니다. 한국어로 돌아오면 이 자리를 씁니다.</summary>
    private void CaptureKeyIcons()
    {
        m_overrideIcons.Clear();
        if (m_overrideKeyIcons == null)
        {
            return;
        }

        foreach (Transform child in m_overrideKeyIcons)
        {
            if (child is RectTransform icon)
            {
                m_overrideIcons.Add((icon, icon.anchoredPosition, icon.gameObject.activeSelf));
            }
        }
    }

    private void CaptureTitleAndHint(Transform root)
    {
        RectTransform title = m_overrideTitle.Label != null ? m_overrideTitle.Label.rectTransform : null;
        m_overrideTitleRect = title != null ? (title.anchoredPosition, title.sizeDelta) : default;
        m_overrideHintPosition = m_overrideHint.Label != null ? m_overrideHint.Label.rectTransform.anchoredPosition : Vector2.zero;

        // 안내 문구 앞의 F 키 이미지는 문구와 같은 부모 아래에 있습니다.
        RawImage icon = m_overrideHint.Label != null && m_overrideHint.Label.transform.parent != root
            ? m_overrideHint.Label.transform.parent.GetComponentInChildren<RawImage>(true)
            : null;
        m_overrideHintIcon = icon != null ? icon.rectTransform : null;
        m_overrideHintIconPosition = m_overrideHintIcon != null ? m_overrideHintIcon.anchoredPosition : Vector2.zero;
    }

    /// <summary>번역한 제목 칸을 가운데 위치는 그대로 두고 넓힙니다. 한국어는 원래 칸을 씁니다.</summary>
    private void WidenTitle(bool translated)
    {
        if (m_overrideTitle.Label == null)
        {
            return;
        }

        RectTransform title = m_overrideTitle.Label.rectTransform;
        (Vector2 position, Vector2 size) = m_overrideTitleRect;
        float extra = translated ? Mathf.Max(0.0f, TranslatedTitleWidth - size.x) : 0.0f;
        title.sizeDelta = new Vector2(size.x + extra, size.y);
        title.anchoredPosition = new Vector2(position.x - extra * (0.5f - title.pivot.x), position.y);
    }

    /// <summary>
    /// 번역한 안내 문구를 [F 키] 문구 (게이지) 순서로 붙여 놓습니다. 한국어는 원래 자리를 씁니다.
    /// </summary>
    /// <remarks>가운데 정렬이라 짧은 번역문은 F 키와 게이지 양쪽에서 멀어집니다. 게이지 옆에 문구를, 그 앞에 F 키를 둡니다.</remarks>
    private void AlignHint(bool translated)
    {
        if (m_overrideHint.Label == null || m_overrideHintIcon == null)
        {
            return;
        }

        RectTransform hint = m_overrideHint.Label.rectTransform;
        hint.anchoredPosition = m_overrideHintPosition;
        m_overrideHintIcon.anchoredPosition = m_overrideHintIconPosition;
        RectTransform gauge = m_overrideGaugeFill != null ? m_overrideGaugeFill.rectTransform.parent as RectTransform : null;
        if (!translated || gauge == null)
        {
            return;
        }

        m_overrideHint.Label.ForceMeshUpdate();
        Transform space = hint.parent;
        Bounds text = m_overrideHint.Label.textBounds;
        float textRight = space.InverseTransformPoint(hint.TransformPoint(text.max)).x;
        float gaugeLeft = space.InverseTransformPoint(gauge.TransformPoint(gauge.rect.min)).x;
        hint.anchoredPosition += new Vector2(gaugeLeft - KeyIconGap - textRight, 0.0f);

        float textLeft = space.InverseTransformPoint(hint.TransformPoint(text.min)).x;
        float iconRight = space.InverseTransformPoint(m_overrideHintIcon.TransformPoint(m_overrideHintIcon.rect.max)).x;
        m_overrideHintIcon.anchoredPosition += new Vector2(textLeft - KeyIconGap - iconRight, 0.0f);
    }

    private void RestoreKeyIcons()
    {
        if (m_overrideKeyIcons != null)
        {
            m_overrideKeyIcons.gameObject.SetActive(m_overrideIconsVisible);
        }

        foreach ((RectTransform icon, Vector2 position, bool active) in m_overrideIcons)
        {
            icon.anchoredPosition = position;
            icon.gameObject.SetActive(active);
        }
    }

    /// <summary>
    /// 번역 본문을 표시하고, 본문의 <c>&lt;key=이름&gt;</c> 자리에 이 창의 키 이미지를 옮깁니다.
    /// </summary>
    /// <remarks>
    /// 언어마다 키가 나오는 순서와 위치가 달라, 이미지 너비만큼 빈칸을 넣어 글자를 배치한 뒤 그 빈칸 위에 이미지를 놓습니다.
    /// 이름은 KeyIcons 자식 이름 전체이거나 마지막 '_' 뒤쪽입니다. 이미지가 없으면 이름을 글자로 보여 줍니다.
    /// </remarks>
    private void ApplyBodyWithKeyIcons(string localized)
    {
        TMP_Text label = m_overrideBody.Label;
        var used = new List<(RectTransform Icon, float CenterFromEnd)>();
        string text = KeyIconTag.Replace(localized, match =>
        {
            string key = match.Groups[1].Value;
            RectTransform icon = m_overrideIcons.Find(entry => entry.Icon.name == key || entry.Icon.name.EndsWith("_" + key)).Icon;
            if (icon == null || used.Exists(entry => entry.Icon == icon))
            {
                return key;
            }

            // 옆 글자와 붙지 않게 띄어쓰기가 없는 쪽에만 여백을 둡니다(일본어 등).
            int next = match.Index + match.Length;
            float left = match.Index > 0 && char.IsWhiteSpace(localized[match.Index - 1]) ? 0.0f : KeyIconGap;
            float right = next < localized.Length && char.IsWhiteSpace(localized[next]) ? 0.0f : KeyIconGap;
            used.Add((icon, right + icon.rect.width * 0.5f));
            string width = (left + icon.rect.width + right).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture);
            return $"<link=\"key\"><mspace={width}px>\u00A0</mspace></link>";
        });

        GameplayTextLocalization.SetTranslated(label, m_overrideBody.Text, text);
        label.ForceMeshUpdate();
        foreach ((RectTransform icon, _, _) in m_overrideIcons)
        {
            icon.gameObject.SetActive(used.Exists(entry => entry.Icon == icon));
        }

        TMP_TextInfo info = label.textInfo;
        for (int i = 0; i < used.Count && i < info.linkCount; i++)
        {
            TMP_CharacterInfo slot = info.characterInfo[info.linkInfo[i].linkTextfirstCharacterIndex];
            float centerY = slot.baseLine + label.fontSize * KeyIconCenterRatio;
            // mspace를 쓰면 origin은 칸의 시작이 아니라 가운데로 밀려 있어, 칸의 끝에서 거꾸로 잽니다.
            Vector3 target = label.transform.TransformPoint(new Vector3(slot.xAdvance - used[i].CenterFromEnd, centerY));
            RectTransform icon = used[i].Icon;
            icon.position += target - icon.TransformPoint(icon.rect.center);
        }
    }

    private static void ApplyPrefabText((TMP_Text Label, string Text) entry, string englishSource)
    {
        if (entry.Label != null)
        {
            GameplayTextLocalization.SetText(entry.Label, entry.Text, englishSource);
        }
    }

    /// <summary>공용 패널을 끄고 프리팹을 이 오브젝트 아래에 띄웁니다. 게이지 채움 링이 있으면 기억해 둡니다.</summary>
    private void SpawnOverride(GameObject prefab)
    {
        SetPanelVisible(false);
        m_overrideInstance = Instantiate(prefab, transform);
        m_overrideGaugeFill = FindChild<Image>(m_overrideInstance.transform, KeyGaugeFillName);
    }

    /// <summary>
    /// 같은 패널을 아래쪽을 잘라낸 압축 크기로 띄웁니다. 2회차부터 튜토리얼 없이 시작할 때 시작 안내(Z 3초)에 씁니다.
    /// </summary>
    /// <remarks>
    /// 패널 위쪽 위치는 그대로 두고 높이만 <see cref="m_compactHeightRatio"/>배로 줄입니다. 배경 RawImage는 늘리지 않고
    /// 위쪽 부분만 보이도록 UV를 잘라, 원래 창의 아래를 잘라낸 모양이 되게 합니다. 하단 안내 문구와 키 게이지는
    /// 줄어든 만큼 위로 올립니다. 다음 <see cref="Show"/>나 <see cref="Hide"/>에서 원래 크기로 돌아갑니다.
    /// </remarks>
    public void ShowCompact(TutorialPage page)
    {
        m_showRequested = true;
        AutoFindReferences();
        ClearOverride();
        FitPanelToBody(false);
        ApplyCompactLayout(true);
        ApplyPage(m_titleText, m_bodyText, m_hintText, m_image, m_keyIcon, page);
        SetPanelVisible(true);
    }

    /// <summary>
    /// 이 창을 대화창으로 빌려 쓸 때 대사를 띄웁니다. 좌측 공지와 넘김 키 게이지는 비웁니다.
    /// </summary>
    /// <remarks>
    /// 제목이 비어 있으면 <see cref="ApplyPage"/>가 템플릿 제목("튜토리얼")을 넣으므로, 화자 이름이 없을 때는 제목을 직접 비웁니다.
    /// </remarks>
    public void ShowDialogue(TutorialPage page)
    {
        Show(page);
        SetNoticeVisible(false);
        SetGaugeProgress(0.0f);

        if (m_titleText != null && string.IsNullOrEmpty(page.Title))
        {
            m_titleText.text = string.Empty;
        }
    }

    /// <summary>압축 표시 중인지 여부입니다.</summary>
    public bool IsCompact => m_isCompact && IsShown;

    /// <summary>안내를 감춥니다. 띄워 둔 프리팹과 좌측 공지도 함께 감춥니다.</summary>
    public void Hide()
    {
        m_showRequested = false;
        ClearOverride();
        SetPanelVisible(false);
        SetNoticeVisible(false);
        ApplyCompactLayout(false);
    }

    /// <summary>패널 크기·배경 UV·하단 안내 위치를 압축 또는 원래 크기로 맞춥니다.</summary>
    private void ApplyCompactLayout(bool compact)
    {
        if (m_panelRoot == null || !(m_panelRoot.transform is RectTransform panel))
        {
            return;
        }

        RawImage background = m_panelRoot.GetComponent<RawImage>();
        RectTransform hint = m_hintText != null ? m_hintText.rectTransform : null;
        RectTransform gauge = m_keyGaugeFill != null ? m_keyGaugeFill.rectTransform.parent as RectTransform : null;

        CaptureFullLayout(panel, background, hint, gauge);

        if (m_isCompact == compact)
        {
            return;
        }

        m_isCompact = compact;
        float ratio = compact ? m_compactHeightRatio : 1.0f;
        float cut = m_fullPanelSize.y * (1.0f - ratio);

        panel.sizeDelta = new Vector2(m_fullPanelSize.x, m_fullPanelSize.y * ratio);

        if (background != null)
        {
            // UV의 y는 아래에서 위로 셉니다. 위쪽 ratio만큼만 보이게 아래쪽을 잘라냅니다.
            background.uvRect = new Rect(
                m_fullPanelUv.x,
                m_fullPanelUv.y + m_fullPanelUv.height * (1.0f - ratio),
                m_fullPanelUv.width,
                m_fullPanelUv.height * ratio);
        }

        // 하단 안내와 게이지는 패널 왼쪽 위 기준이라, 잘라낸 높이만큼 위로 올려야 줄어든 창 바닥에 붙습니다.
        if (hint != null)
        {
            hint.anchoredPosition = m_fullHintPosition + new Vector2(0.0f, cut);
        }

        if (gauge != null)
        {
            gauge.anchoredPosition = m_fullGaugePosition + new Vector2(0.0f, cut);
        }
    }

    /// <summary>씬에 배치된 원래 레이아웃(패널 크기·위치, 배경 UV, 본문 높이, 하단 안내 위치)을 처음 한 번 기억합니다.</summary>
    private void CaptureFullLayout(RectTransform panel, RawImage background, RectTransform hint, RectTransform gauge)
    {
        if (m_hasFullLayout)
        {
            return;
        }

        m_hasFullLayout = true;
        m_fullPanelSize = panel.sizeDelta;
        m_fullPanelPosition = panel.anchoredPosition;
        m_fullPanelUv = background != null ? background.uvRect : new Rect(0.0f, 0.0f, 1.0f, 1.0f);
        m_fullHintPosition = hint != null ? hint.anchoredPosition : Vector2.zero;
        m_fullGaugePosition = gauge != null ? gauge.anchoredPosition : Vector2.zero;
        m_fullBodyHeight = m_bodyText != null ? m_bodyText.rectTransform.sizeDelta.y : 0.0f;
    }

    /// <summary>
    /// 본문이 배치된 높이를 넘으면 넘친 만큼 창을 아래로 늘립니다. 넘지 않으면 원래 크기로 되돌립니다.
    /// </summary>
    /// <param name="grow">false면 늘리지 않고 원래 크기로만 되돌립니다(압축 표시 전).</param>
    /// <remarks>
    /// 창 위쪽은 제자리에 두고 아래로만 늘립니다. 본문 칸은 위쪽 정렬로 늘리고, 하단 안내 문구와 키 게이지는 늘어난 만큼 내립니다.
    /// 배경 RawImage는 늘린 만큼 텍스처 아래쪽을 더 보여 주도록 UV를 넓혀, 그림이 세로로 늘어나 보이지 않게 합니다
    /// (텍스처 아래가 모자라면 그만큼은 늘어납니다).
    /// </remarks>
    private void FitPanelToBody(bool grow)
    {
        if (m_panelRoot == null || !(m_panelRoot.transform is RectTransform panel) || m_bodyText == null)
        {
            return;
        }

        RawImage background = m_panelRoot.GetComponent<RawImage>();
        RectTransform hint = m_hintText != null ? m_hintText.rectTransform : null;
        RectTransform gauge = m_keyGaugeFill != null ? m_keyGaugeFill.rectTransform.parent as RectTransform : null;
        CaptureFullLayout(panel, background, hint, gauge);

        RectTransform body = m_bodyText.rectTransform;
        float extra = 0.0f;
        if (grow)
        {
            m_bodyText.alignment = TextAlignmentOptions.TopLeft;
            float preferred = m_bodyText.GetPreferredValues(m_bodyText.text, body.rect.width, 0.0f).y;
            extra = Mathf.Max(0.0f, Mathf.Ceil(preferred - m_fullBodyHeight));
        }

        body.sizeDelta = new Vector2(body.sizeDelta.x, m_fullBodyHeight + extra);
        panel.sizeDelta = new Vector2(m_fullPanelSize.x, m_fullPanelSize.y + extra);
        panel.anchoredPosition = m_fullPanelPosition - new Vector2(0.0f, (1.0f - panel.pivot.y) * extra);

        if (background != null)
        {
            float extraUv = m_fullPanelSize.y > 0.0f ? m_fullPanelUv.height * extra / m_fullPanelSize.y : 0.0f;
            float uvY = Mathf.Max(0.0f, m_fullPanelUv.y - extraUv);
            background.uvRect = new Rect(m_fullPanelUv.x, uvY, m_fullPanelUv.width, m_fullPanelUv.height + (m_fullPanelUv.y - uvY));
        }

        if (hint != null)
        {
            hint.anchoredPosition = m_fullHintPosition - new Vector2(0.0f, extra);
        }

        if (gauge != null)
        {
            gauge.anchoredPosition = m_fullGaugePosition - new Vector2(0.0f, extra);
        }
    }

    private void ClearOverride()
    {
        if (m_overrideInstance != null)
        {
            Destroy(m_overrideInstance);
            m_overrideInstance = null;
        }

        m_overrideGaugeFill = null;
        m_overridePage = null;
    }

    private void AutoFindReferences()
    {
        if (m_panelRoot == null)
        {
            Transform panel = transform.Find(PanelName);
            if (panel != null)
            {
                m_panelRoot = panel.gameObject;
            }
        }

        if (m_noticeRoot == null)
        {
            Transform notice = transform.Find(NoticeName);
            if (notice != null)
            {
                m_noticeRoot = notice.gameObject;
            }
        }

        Transform searchRoot = m_panelRoot != null ? m_panelRoot.transform : transform;

        if (m_titleText == null)
        {
            m_titleText = FindChild<TMP_Text>(searchRoot, TitleName);
        }

        if (m_templateTitle == null && m_titleText != null)
        {
            m_templateTitle = GameplayTextLocalization.GetOriginalText(m_titleText);
        }

        if (m_bodyText == null)
        {
            m_bodyText = FindChild<TMP_Text>(searchRoot, BodyName);
        }

        if (m_hintText == null)
        {
            m_hintText = FindChild<TMP_Text>(searchRoot, HintName);
        }

        if (m_image == null)
        {
            m_image = FindChild<Image>(searchRoot, ImageName);
        }

        if (m_keyIcon == null)
        {
            m_keyIcon = FindChild<Image>(searchRoot, KeyIconName);
        }

        if (m_keyGaugeFill == null)
        {
            m_keyGaugeFill = FindChild<Image>(searchRoot, KeyGaugeFillName);
        }
    }

    private void FillByName(Transform root, TutorialPage page)
    {
        ApplyPage(
            FindChild<TMP_Text>(root, TitleName),
            FindChild<TMP_Text>(root, BodyName),
            FindChild<TMP_Text>(root, HintName),
            FindChild<Image>(root, ImageName),
            FindChild<Image>(root, KeyIconName),
            page);
    }

    private void ApplyPage(TMP_Text title, TMP_Text body, TMP_Text hint, Image image, Image keyIcon, TutorialPage page)
    {
        // 제목이 비어 있으면 템플릿에 적힌 제목("튜토리얼")을 씁니다. 대화창으로 빌려 쓰며 화자 이름으로 바꿨을 수 있어 되돌립니다.
        if (title != null)
        {
            if (!string.IsNullOrEmpty(page.Title))
            {
                GameplayTextLocalization.SetText(title, page.Title);
            }
            else if (title == m_titleText && m_templateTitle != null)
            {
                GameplayTextLocalization.SetText(title, m_templateTitle);
            }
        }

        if (body != null)
        {
            // Figma 본문 줄 간격(39px)을 폰트와 관계없이 맞추려고 줄 간격 태그를 앞에 붙입니다.
            string prefix = m_bodyLineHeight > 0.0f ? $"<line-height={m_bodyLineHeight:0.##}px>" : string.Empty;
            GameplayTextLocalization.SetText(body, page.Body, fitToBounds: false, prefix: prefix);
        }

        if (hint != null)
        {
            GameplayTextLocalization.SetText(hint, page.Hint);
        }

        if (image != null)
        {
            image.sprite = page.Image;
            image.gameObject.SetActive(page.Image != null);
        }

        ApplyKeyIcon(keyIcon, page);
    }

    /// <summary>
    /// 페이지의 키 아이콘을 지정한 위치와 크기로 놓습니다. 위치는 패널 왼쪽 위 기준이고 y는 아래쪽이 양수입니다.
    /// </summary>
    private static void ApplyKeyIcon(Image keyIcon, TutorialPage page)
    {
        if (keyIcon == null)
        {
            return;
        }

        bool hasIcon = page.KeyIcon != null;
        keyIcon.gameObject.SetActive(hasIcon);
        if (!hasIcon)
        {
            return;
        }

        keyIcon.sprite = page.KeyIcon;

        RectTransform rect = keyIcon.rectTransform;
        rect.anchorMin = new Vector2(0.0f, 1.0f);
        rect.anchorMax = new Vector2(0.0f, 1.0f);
        rect.pivot = new Vector2(0.0f, 1.0f);
        rect.anchoredPosition = new Vector2(page.KeyIconPosition.x, -page.KeyIconPosition.y);
        if (page.KeyIconSize.x > 0.0f && page.KeyIconSize.y > 0.0f)
        {
            rect.sizeDelta = page.KeyIconSize;
        }
    }

    /// <summary>
    /// 넘김 키 게이지를 채웁니다. 0이면 바닥 링만 보이고, 1이면 한 바퀴가 다 찬 상태입니다.
    /// </summary>
    public void SetGaugeProgress(float progress01)
    {
        if (m_keyGaugeFill != null)
        {
            m_keyGaugeFill.fillAmount = Mathf.Clamp01(progress01);
        }

        if (m_overrideGaugeFill != null)
        {
            m_overrideGaugeFill.fillAmount = Mathf.Clamp01(progress01);
        }
    }

    private static T FindDescendant<T>(Transform root, string name) where T : Component
    {
        foreach (T child in root.GetComponentsInChildren<T>(true))
        {
            if (child.name == name)
            {
                return child;
            }
        }

        return null;
    }

    private static T FindChild<T>(Transform root, string name) where T : Component
    {
        Transform child = root.Find(name);
        return child != null ? child.GetComponent<T>() : null;
    }

    private void SetPanelVisible(bool visible)
    {
        if (m_panelRoot != null && m_panelRoot.activeSelf != visible)
        {
            m_panelRoot.SetActive(visible);
        }
    }

    private void SetNoticeVisible(bool visible)
    {
        if (m_noticeRoot != null && m_noticeRoot.activeSelf != visible)
        {
            m_noticeRoot.SetActive(visible);
        }
    }
}
