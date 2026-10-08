using UnityEngine;
using UnityEngine.InputSystem;

// Barra fixa (ex.: embaixo da tela) sempre visível, com um slot por posição
// de inventário. O scroll do mouse muda qual item está selecionado.
// Diferente da InventoryUI (painel que abre com Tab), esse objeto NUNCA
// se desliga sozinho — por isso o script pode morar direto nele sem medo
// do problema de "autodesligar e nunca mais atualizar".
public class HotbarUI : MonoBehaviour
{
    // Na ordem da hotbar na tela: slots[0], slots[1], slots[2]...
    [SerializeField] private InventorySlotUI[] slots;

    private void OnEnable()
    {
        if (Inventory.Instance != null)
        {
            Inventory.Instance.OnInventoryChanged += Refresh;
            Inventory.Instance.OnSelectionChanged += Refresh;
        }
    }

    private void OnDisable()
    {
        if (Inventory.Instance != null)
        {
            Inventory.Instance.OnInventoryChanged -= Refresh;
            Inventory.Instance.OnSelectionChanged -= Refresh;
        }
    }

    private void Start()
    {
        Refresh();
    }

    private void Update()
    {
        float scroll = Mouse.current.scroll.ReadValue().y;

        if (scroll > 0f) Inventory.Instance.ScrollSelection(1);
        else if (scroll < 0f) Inventory.Instance.ScrollSelection(-1);
    }

    private void Refresh()
    {
        if (Inventory.Instance == null) return;

        var items = Inventory.Instance.Items;
        int selected = Inventory.Instance.SelectedIndex;

        for (int i = 0; i < slots.Length; i++)
        {
            ItemData item = i < items.Count ? items[i] : null;
            slots[i].Setup(item, i == selected);
        }
    }
}