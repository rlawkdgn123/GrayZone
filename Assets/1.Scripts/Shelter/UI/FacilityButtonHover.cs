using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class FacilityButtonHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    private static readonly Color BackAccent = new Color32(255, 199, 47, 255);
    private Button button;
    private Image cardWash;
    private Graphic[] backGraphics;
    private Color[] originalColors;
    private bool pointerInside;

    public static void BindCard(Button target)
    {
        if (!target) return;
        var hover = GetOrAdd(target);
        if (!hover.cardWash)
        {
            var layer = new GameObject("Card Hover", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            var rect = (RectTransform)layer.transform;
            rect.SetParent(target.transform, false);
            rect.SetAsFirstSibling();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(2f, 2f);
            rect.offsetMax = new Vector2(-2f, -2f);
            layer.GetComponent<LayoutElement>().ignoreLayout = true;
            hover.cardWash = layer.GetComponent<Image>();
            hover.cardWash.color = new Color(1f, 1f, 1f, 0.20f);
            hover.cardWash.raycastTarget = false;
        }
        hover.Refresh();
    }

    public static void BindBack(Button target)
    {
        if (!target) return;
        var hover = GetOrAdd(target);
        if (hover.backGraphics != null) return;
        hover.backGraphics = target.GetComponentsInChildren<Graphic>(true);
        hover.originalColors = new Color[hover.backGraphics.Length];
        for (int i = 0; i < hover.backGraphics.Length; i++)
            hover.originalColors[i] = hover.backGraphics[i].color;
    }

    private static FacilityButtonHover GetOrAdd(Button target)
    {
        if (!target.TryGetComponent(out FacilityButtonHover hover))
            hover = target.gameObject.AddComponent<FacilityButtonHover>();
        hover.button = target;
        return hover;
    }

    public void OnPointerEnter(PointerEventData eventData) => SetHover(true);
    public void OnPointerExit(PointerEventData eventData) => SetHover(false);
    private void OnDisable() => SetHover(false);

    private void SetHover(bool value)
    {
        pointerInside = value;
        Refresh();
    }

    private void Refresh()
    {
        bool visible = pointerInside && button && button.isActiveAndEnabled && button.IsInteractable();
        if (cardWash) cardWash.enabled = visible;
        if (backGraphics == null) return;
        for (int i = 0; i < backGraphics.Length; i++)
        {
            if (!backGraphics[i]) continue;
            Color color = visible ? BackAccent : originalColors[i];
            color.a = originalColors[i].a;
            backGraphics[i].color = color;
        }
    }
}
