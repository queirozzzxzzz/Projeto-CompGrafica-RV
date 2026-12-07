using System;
using System.Collections.Generic;
using UnityEngine;

// Guarda os itens que o player coletou, com um limite fixo de slots
// e um "item selecionado" (controlado pelo scroll do mouse na hotbar).
public class Inventory : MonoBehaviour
{
    public static Inventory Instance { get; private set; }

    [SerializeField] private int maxSlots = 3;

    private readonly List<ItemData> items = new List<ItemData>();
    private int selectedIndex = -1;

    public event Action OnInventoryChanged;
    public event Action OnSelectionChanged;

    public IReadOnlyList<ItemData> Items => items;
    public int MaxSlots => maxSlots;
    public int SelectedIndex => selectedIndex;

    public ItemData SelectedItem =>
        (selectedIndex >= 0 && selectedIndex < items.Count) ? items[selectedIndex] : null;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    public bool AddItem(ItemData item)
    {
        if (item == null) return false;

        if (items.Count >= maxSlots)
        {
            Debug.LogWarning($"[Inventory] Inventário cheio! Não foi possível pegar: {item.displayName}");
            return false;
        }

        items.Add(item);
        GameFlags.Set(item.flagOnPickup);
        // Se nada estava selecionado ainda, seleciona o item recém-pego.
        if (selectedIndex < 0) selectedIndex = items.Count - 1;

        Debug.Log($"[Inventory] Item adicionado: {item.displayName}");
        OnInventoryChanged?.Invoke();
        return true;
    }

    public bool HasItem(string itemId)
    {
        return items.Exists(i => i.itemId == itemId);
    }

    public void RemoveItem(string itemId)
    {
        int index = items.FindIndex(i => i.itemId == itemId);
        if (index < 0) return;

        Debug.Log($"[Inventory] Item removido: {items[index].displayName}");
        items.RemoveAt(index);

        if (items.Count == 0) selectedIndex = -1;
        else if (selectedIndex >= items.Count) selectedIndex = items.Count - 1;

        OnInventoryChanged?.Invoke();
        OnSelectionChanged?.Invoke();
    }

    // Chamado pela hotbar quando o player rola o scroll do mouse.
    // direction: +1 ou -1.
    public void ScrollSelection(int direction)
    {
        if (items.Count == 0) return;

        if (selectedIndex < 0) selectedIndex = 0;
        else selectedIndex = (selectedIndex + direction + items.Count) % items.Count;

        OnSelectionChanged?.Invoke();
    }
}