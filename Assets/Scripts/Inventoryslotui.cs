using UnityEngine;
using UnityEngine.UI;

// Um slot fixo da hotbar/painel de inventário. Mostra o ícone do item
// (ou fica vazio) e pode exibir um destaque quando está selecionado.
public class InventorySlotUI : MonoBehaviour
{
    [SerializeField] private Image iconImage;
    [SerializeField] private GameObject selectedHighlight; // borda/fundo que liga quando selecionado

    [Header("Aparência quando vazio")]
    [SerializeField] private Color emptyColor = new Color(1f, 1f, 1f, 0.15f);
    [SerializeField] private Color filledColor = Color.white;

    public void Setup(ItemData item, bool isSelected)
    {
        if (iconImage == null)
        {
            Debug.LogWarning($"[InventorySlotUI] 'Icon Image' não está atribuído em {name}.", this);
        }
        else
        {
            if (item != null && item.icon == null)
                Debug.LogWarning($"[InventorySlotUI] O item '{item.displayName}' não tem ícone.", this);

            iconImage.sprite = item != null ? item.icon : null;
            iconImage.color = item != null ? filledColor : emptyColor;
        }

        if (selectedHighlight != null)
            selectedHighlight.SetActive(isSelected);
    }
}