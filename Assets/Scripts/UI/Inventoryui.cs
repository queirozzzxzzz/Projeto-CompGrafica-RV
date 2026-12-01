using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

// Painel detalhado do inventário, aberto com Tab. Mostra os mesmos slots
// fixos da hotbar, a descrição do item selecionado e um preview 3D girável.
// Enquanto está aberto, trava o movimento do player e libera o cursor.
// Só abre se nada mais estiver travando o input (ex.: painel de leitura).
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

    [Header("Preview 3D")]
    [SerializeField] private ItemPreview3D preview3D;
    [SerializeField] private PlayerController player;

    // TODO (futuro): arquivo com todos os textos já lidos (ReadableInteractable).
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

        if (player == null)
            Debug.LogWarning("[InventoryUI] 'Player' não está atribuído: o inventário não vai travar o jogador nem respeitar a leitura aberta.");
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;

        if (isOpen)
        {
            if (keyboard.tabKey.wasPressedThisFrame || keyboard.escapeKey.wasPressedThisFrame)
                SetOpen(false);
            return;
        }

        // Fechado: só abre se nada mais estiver travando o input (ex.: leitura aberta).
        bool lockedByOther = player != null && player.InputLocked;
        if (keyboard.tabKey.wasPressedThisFrame && !lockedByOther)
            SetOpen(true);
    }

    private void SetOpen(bool open)
    {
        isOpen = open;
        panelRoot.SetActive(open);

        if (player != null) player.InputLocked = open;

        Cursor.lockState = open ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = open;

        if (preview3D != null) preview3D.SetActive(open);

        if (open) Refresh();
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

        // O preview só é montado com o painel aberto (a câmera fica desligada fora disso).
        if (isOpen && preview3D != null)
            preview3D.ShowItem(selectedItem);
    }
}