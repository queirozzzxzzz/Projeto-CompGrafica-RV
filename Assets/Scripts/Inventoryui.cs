using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

// Painel detalhado do inventário, aberto com Tab. Mostra os mesmos slots
// fixos da hotbar (reaproveitando InventorySlotUI) e a descrição do item
// que está selecionado no momento.
//
// IMPORTANTE: este script deve morar num objeto que fica SEMPRE ATIVO
// (ex.: um "InventoryController" vazio) — NUNCA no próprio panelRoot que
// ele liga/desliga, senão o Update() para de rodar depois do primeiro fechar.
public class InventoryUI : MonoBehaviour
{
    [SerializeField] private GameObject panelRoot;
    [SerializeField] private InventorySlotUI[] slots;
    [SerializeField] private TextMeshProUGUI nameText;
    [SerializeField] private TextMeshProUGUI descriptionText;

    // TODO (futuro): área/lista para mostrar todos os arquivos de texto
    // já lidos (ReadableInteractable) coletados até agora.
    // TODO (futuro): sistema de combinar itens selecionados.

    private bool isOpen;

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
        panelRoot.SetActive(false);
    }

    private void Update()
    {
        if (Keyboard.current.tabKey.wasPressedThisFrame)
        {
            isOpen = !isOpen;
            panelRoot.SetActive(isOpen);

            if (isOpen) Refresh();
        }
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

        ItemData selectedItem = Inventory.Instance.SelectedItem;

        if (nameText != null)
            nameText.text = selectedItem != null ? selectedItem.displayName : "";

        if (descriptionText != null)
            descriptionText.text = selectedItem != null ? selectedItem.description : "Nenhum item selecionado.";
    }
}