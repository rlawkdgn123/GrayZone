using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Final 제작 화면의 제작 버튼 위에 실제 입고 결과를 표시합니다.
public sealed class ManufacturingCompletionFeedback : MonoBehaviour
{
    [SerializeField] private ManufacturingManager manager;
    [SerializeField] private Button confirmButton;

    private const float HoldSeconds = 1.65f, FadeSeconds = 0.35f;
    private static readonly Color Accent = new Color32(255, 216, 126, 255);
    private TextMeshProUGUI label;
    private CanvasGroup banner;
    private ManufacturingRecipeDefinition lastRecipe;
    private int initialOwned;
    private long accumulated;
    private float shownAt;

    private void OnEnable()
    {
        manager.ImmediateResultStored += Show;
    }

    private void OnDisable()
    {
        if (manager != null) manager.ImmediateResultStored -= Show;
        Hide();
    }

    private void Show(ManufacturingRecipeDefinition recipe, int added, int owned)
    {
        if (label == null) BuildBanner();
        float now = Time.unscaledTime;
        if (recipe != lastRecipe || now - shownAt >= HoldSeconds + FadeSeconds)
        {
            initialOwned = owned - added;
            accumulated = 0;
        }
        accumulated += added;
        lastRecipe = recipe;
        shownAt = now;
        label.text = $"{recipe.DisplayName} {accumulated}개 제작 완료  ·  보유 {initialOwned} → {owned}";
        banner.gameObject.SetActive(true);
        banner.alpha = 1f;
    }

    private void LateUpdate()
    {
        if (lastRecipe == null) return;
        float age = Time.unscaledTime - shownAt;
        if (age >= HoldSeconds + FadeSeconds) Hide();
        else banner.alpha = 1f - Mathf.Clamp01((age - HoldSeconds) / FadeSeconds);
    }

    private void Hide()
    {
        lastRecipe = null;
        if (banner != null) banner.gameObject.SetActive(false);
    }

    private void BuildBanner()
    {
        var root = new GameObject("CraftCompletion", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
        var rect = (RectTransform)root.transform;
        rect.SetParent(confirmButton.transform, false);
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0f);
        rect.anchoredPosition = new Vector2(0, 2);
        rect.sizeDelta = new Vector2(0, 28);
        var background = root.GetComponent<Image>();
        background.color = new Color(0.07f, 0.09f, 0.10f, 0.94f);
        background.raycastTarget = false;
        banner = root.GetComponent<CanvasGroup>();
        banner.interactable = banner.blocksRaycasts = false;

        var textObject = new GameObject("Receipt", typeof(RectTransform), typeof(TextMeshProUGUI));
        label = textObject.GetComponent<TextMeshProUGUI>();
        label.font = confirmButton.GetComponentInChildren<TMP_Text>().font;
        label.rectTransform.SetParent(rect, false);
        label.rectTransform.anchorMin = Vector2.zero;
        label.rectTransform.anchorMax = Vector2.one;
        label.rectTransform.offsetMin = new Vector2(6, 0);
        label.rectTransform.offsetMax = new Vector2(-6, 0);
        label.alignment = TextAlignmentOptions.Center;
        label.enableAutoSizing = true;
        label.fontSizeMin = 14;
        label.fontSizeMax = 22;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.raycastTarget = false;
        label.color = Accent;
    }
}
