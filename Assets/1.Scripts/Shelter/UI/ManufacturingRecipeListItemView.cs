using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 아이콘 목록에서 제조 레시피 하나의 선택과 잠금 표시를 표현합니다.
/// </summary>
[DisallowMultipleComponent]
public sealed class ManufacturingRecipeListItemView : MonoBehaviour
{
    [SerializeField] private Button m_button;
    [SerializeField] private Image m_iconImage;
    [SerializeField] private Sprite m_fallbackIcon;
    [SerializeField] private TMP_Text m_nameText;
    [SerializeField] private TMP_Text m_requiredFacilityLevelText;
    [SerializeField] private TMP_Text m_lockedMessageText;
    [SerializeField] private GameObject m_lockImage;

    [Header("Material")]
    [SerializeField] private GameObject m_materialIcon;
    [SerializeField] private GameObject m_multiplyMark;
    [SerializeField] private TMP_Text m_needCountText;

    [Header("Selection")]
    [SerializeField] private GameObject m_selectedRoot;

    private string m_recipeId;
    private bool m_isSelectable;
    private Action<string> m_clicked;

    public string RecipeId => m_recipeId;
    public bool IsSelectable => m_isSelectable;

    /// <summary>현재 CreateView에서 선택된 레시피인지 표시합니다.</summary>
    public void SetSelected(bool selected)
    {
        if (m_selectedRoot != null && m_selectedRoot.activeSelf != selected)
            m_selectedRoot.SetActive(selected);
    }

    public void Bind(
        ManufacturingRecipeDefinition recipe,
        bool isSelectable,
        Action<string> onClicked)
    {
        CacheReferences();

        if (recipe == null || string.IsNullOrWhiteSpace(recipe.RecipeId))
        {
            Clear();
            return;
        }

        gameObject.SetActive(true);
        m_recipeId = recipe.RecipeId;
        m_isSelectable = isSelectable;
        m_clicked = onClicked;

        if (m_iconImage != null)
        {
            m_iconImage.sprite = recipe.Icon != null
                ? recipe.Icon
                : m_fallbackIcon;

            // 버튼의 TargetGraphic을 겸할 수 있으므로 아이콘이 없어도 Graphic은 유지합니다.
            m_iconImage.enabled = true;
            Color color = m_iconImage.color;
            color.a = isSelectable ? 1.0f : 0.45f;
            m_iconImage.color = color;
        }

        if (m_nameText != null)
        {
            // 별도 레벨 텍스트가 있으면 이름에 레벨을 덧붙이지 않습니다.
            m_nameText.text = isSelectable || m_requiredFacilityLevelText != null
                ? recipe.DisplayName
                : $"{recipe.DisplayName}\nLv.{recipe.RequiredFacilityLevel}";
        }

        int? unitCost = ManufacturingManager.GetFirstMaterialUnitCost(recipe);
        if (m_needCountText != null)
            m_needCountText.text = unitCost?.ToString() ?? string.Empty;

        bool isLocked = !isSelectable;
        if (m_requiredFacilityLevelText != null)
        {
            m_requiredFacilityLevelText.text =
                recipe.RequiredFacilityLevel.ToString();
            m_requiredFacilityLevelText.gameObject.SetActive(isLocked);
        }

        if (m_lockedMessageText != null)
            m_lockedMessageText.gameObject.SetActive(isLocked);

        // 비잠금: Icon / Material / x / NeedCount, 잠금: Level / Text (TMP) / lockImage. ItemName은 항상 표시합니다.
        SetIconVisible(!isLocked);
        SetMaterialVisible(!isLocked && unitCost.HasValue);

        if (m_lockImage != null)
            m_lockImage.SetActive(isLocked);

        if (m_nameText != null)
            m_nameText.gameObject.SetActive(true);

        if (m_button != null)
        {
            m_button.onClick.RemoveListener(HandleClick);
            m_button.onClick.AddListener(HandleClick);
            m_button.interactable = isSelectable;
            FacilityButtonHover.BindCard(m_button);
        }
    }

    public void Clear()
    {
        CacheReferences();

        m_recipeId = null;
        m_isSelectable = false;
        m_clicked = null;

        if (m_button != null)
        {
            m_button.onClick.RemoveListener(HandleClick);
            m_button.interactable = false;
        }

        if (m_iconImage != null)
        {
            m_iconImage.sprite = m_fallbackIcon;
            Color color = m_iconImage.color;
            color.a = 1.0f;
            m_iconImage.color = color;
        }

        if (m_nameText != null)
            m_nameText.text = string.Empty;

        if (m_requiredFacilityLevelText != null)
        {
            m_requiredFacilityLevelText.text = string.Empty;
            m_requiredFacilityLevelText.gameObject.SetActive(false);
        }

        if (m_lockedMessageText != null)
            m_lockedMessageText.gameObject.SetActive(false);

        SetIconVisible(true);
        SetMaterialVisible(true);

        if (m_lockImage != null)
            m_lockImage.SetActive(false);

        ClearMaterial();
        SetSelected(false);
        gameObject.SetActive(false);
    }

    private void ClearMaterial()
    {
        if (m_needCountText != null)
            m_needCountText.text = string.Empty;
    }

    /// <summary>재료 아이콘, x 표시, 필요 개수를 함께 켜거나 끕니다.</summary>
    private void SetMaterialVisible(bool visible)
    {
        if (m_materialIcon != null)
            m_materialIcon.SetActive(visible);

        if (m_multiplyMark != null)
            m_multiplyMark.SetActive(visible);

        if (m_needCountText != null)
            m_needCountText.gameObject.SetActive(visible);
    }

    /// <summary>
    /// 잠금 상태에 따라 레시피 아이콘을 숨기거나 표시합니다.
    /// 아이콘이 이 항목이나 버튼과 같은 오브젝트에 붙어 있으면 버튼까지 꺼지지 않도록 Image만 끕니다.
    /// </summary>
    private void SetIconVisible(bool visible)
    {
        if (m_iconImage == null)
            return;

        GameObject iconObject = m_iconImage.gameObject;
        bool sharesObject = iconObject == gameObject
            || (m_button != null && iconObject == m_button.gameObject);

        if (sharesObject)
            m_iconImage.enabled = visible;
        else if (iconObject.activeSelf != visible)
            iconObject.SetActive(visible);
    }

    private void HandleClick()
    {
        if (m_isSelectable && !string.IsNullOrWhiteSpace(m_recipeId))
            m_clicked?.Invoke(m_recipeId);
    }

    private void CacheReferences()
    {
        if (m_selectedRoot == null)
            m_selectedRoot = transform.Find("Selected")?.gameObject;

        if (m_button == null)
            m_button = GetComponentInChildren<Button>(true);

        if (m_iconImage == null && m_button != null)
            m_iconImage = m_button.targetGraphic as Image;

        if (m_iconImage == null)
            m_iconImage = GetComponentInChildren<Image>(true);
    }
}
