using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The source art contains a Korean caption. Cover just that caption in English,
// keeping the original key, map icon, building footprint and upgrade-level sprite.
[DisallowMultipleComponent, RequireComponent(typeof(Image))]
public sealed class ShelterImageCaption : MonoBehaviour
{
    [SerializeField] private TMP_FontAsset m_font;
    [SerializeField] private string m_english;
    [Tooltip("Caption center relative to the sprite center, in source pixels (Y up).")]
    [SerializeField] private Vector2 m_center;
    [SerializeField] private Vector2 m_size;
    [SerializeField] private Color m_background = new Color32(50, 50, 50, 255);

    [SerializeField] private float m_fontSize = 12f;

    private Image m_source;
    private TextMeshProUGUI m_label;
    private RectTransform m_plate;

    private void OnEnable()
    {
        m_source = GetComponent<Image>();
        GameplayTextLocalization.LanguageChanged += OnLanguageChanged;
        RefreshCaption();
    }

    private void OnDisable()
    {
        GameplayTextLocalization.LanguageChanged -= OnLanguageChanged;
    }

    private void OnLanguageChanged(SettingsLanguage language) => RefreshCaption();

    private void OnRectTransformDimensionsChange()
    {
        if (m_plate != null && m_plate.gameObject.activeSelf)
            UpdateCaptionRect();
    }

    public void RefreshCaption()
    {
        if (!isActiveAndEnabled || m_source == null)
            return;

        bool show = GameplayTextLocalization.Language == SettingsLanguage.English && m_source.enabled && m_source.sprite;
        if (show)
        {
            if (m_plate == null)
                CreateCaption();

            UpdateCaptionRect();
        }
        if (m_plate != null)
            m_plate.gameObject.SetActive(show);
    }

    private void UpdateCaptionRect()
    {
        if (m_label == null || m_source.sprite == null) return;
        Vector2 pixels = m_source.sprite.rect.size;
        Vector2 sourceSize = m_source.rectTransform.rect.size;
        m_plate.anchorMin = m_plate.anchorMax = Vector2.one * 0.5f + m_center / pixels;
        m_plate.anchoredPosition = Vector2.zero;
        // At minimap scale a translated place name can be wider than the baked caption.
        m_plate.sizeDelta = Vector2.Max(m_size / pixels * sourceSize,
            m_label.GetPreferredValues(m_english) + new Vector2(4f, 2f));
    }

    private void CreateCaption()
    {
        var plate = new GameObject("English Caption", typeof(RectTransform), typeof(Image));
        m_plate = (RectTransform)plate.transform;
        m_plate.SetParent(transform, false);
        var background = plate.GetComponent<Image>();
        background.color = m_background;
        background.raycastTarget = false;

        var text = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
        text.rectTransform.SetParent(m_plate, false);
        text.rectTransform.anchorMin = Vector2.zero;
        text.rectTransform.anchorMax = Vector2.one;
        text.rectTransform.offsetMin = text.rectTransform.offsetMax = Vector2.zero;
        text.font = m_font;
        text.raycastTarget = false;
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.fontSize = m_fontSize;
        m_label = text;
        text.text = m_english;
    }
}
