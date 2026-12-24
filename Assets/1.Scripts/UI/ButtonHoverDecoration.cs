using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 버튼에 마우스를 올리거나 버튼이 선택되어 있는 동안 지정한 장식 오브젝트(예: 좌우 Select_Point)를 표시합니다.
/// </summary>
/// <remarks>
/// 장식은 씬에 미리 배치해 두고 이 컴포넌트는 켜고 끄기만 합니다. 버튼을 누를 수 없는 상태에서는 표시하지 않습니다.
/// </remarks>
[DisallowMultipleComponent]
[RequireComponent(typeof(Selectable))]
public sealed class ButtonHoverDecoration : MonoBehaviour,
    IPointerEnterHandler,
    IPointerExitHandler,
    ISelectHandler,
    IDeselectHandler
{
    [Tooltip("마우스를 올렸을 때 표시할 장식 오브젝트입니다.")]
    [SerializeField] private GameObject[] m_decorations;

    [Tooltip("Place the two side markers outside the rendered English label.")]
    [SerializeField] private bool m_fitLabel;
    private TMP_Text m_label;
    private RectTransform m_left;
    private RectTransform m_right;
    private float m_originalLeft;
    private float m_originalRight;
    private Selectable m_selectable;
    private bool m_isPointerOver;
    private bool m_isSelected;

    private void Awake()
    {
        if (m_fitLabel && m_decorations?.Length == 2)
        {
            m_label = GetComponentInChildren<TMP_Text>(true);
            m_left = m_decorations[0].transform as RectTransform;
            m_right = m_decorations[1].transform as RectTransform;
            m_originalLeft = m_left.localPosition.x;
            m_originalRight = m_right.localPosition.x;
        }
        Apply();
    }

    private void OnEnable()
    {
        if (m_label != null)
            m_label.OnPreRenderText += FitMarkers;
    }

    private void FitMarkers(TMP_TextInfo info)
    {
        float left = m_originalLeft;
        float right = m_originalRight;
        if (GameplayTextLocalization.Language == SettingsLanguage.English && info.characterCount > 0)
        {
            float min = float.PositiveInfinity;
            float max = float.NegativeInfinity;
            for (int i = 0; i < info.characterCount; i++)
            {
                var ch = info.characterInfo[i];
                if (!ch.isVisible) continue;
                min = Mathf.Min(min, ch.bottomLeft.x);
                max = Mathf.Max(max, ch.topRight.x);
            }
            if (min <= max)
            {
                var label = m_label.rectTransform;
                left = transform.InverseTransformPoint(label.TransformPoint(min, 0, 0)).x - m_left.rect.xMax - 8f;
                right = transform.InverseTransformPoint(label.TransformPoint(max, 0, 0)).x - m_right.rect.xMin + 8f;
            }
        }
        m_left.localPosition = new Vector3(left, m_left.localPosition.y, m_left.localPosition.z);
        m_right.localPosition = new Vector3(right, m_right.localPosition.y, m_right.localPosition.z);
    }

    private void OnDisable()
    {
        if (m_label != null)
            m_label.OnPreRenderText -= FitMarkers;
        m_isPointerOver = false;
        m_isSelected = false;
        Apply();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        m_isPointerOver = true;
        Apply();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        m_isPointerOver = false;
        Apply();
    }

    public void OnSelect(BaseEventData eventData)
    {
        m_isSelected = true;
        Apply();
    }

    public void OnDeselect(BaseEventData eventData)
    {
        m_isSelected = false;
        Apply();
    }

    private void Apply()
    {
        if (m_selectable == null)
            m_selectable = GetComponent<Selectable>();

        bool visible = (m_isPointerOver || m_isSelected)
            && m_selectable != null
            && m_selectable.IsInteractable();

        if (m_decorations == null)
            return;

        for (int i = 0; i < m_decorations.Length; i++)
        {
            GameObject decoration = m_decorations[i];
            if (decoration != null && decoration.activeSelf != visible)
                decoration.SetActive(visible);
        }
    }
}
