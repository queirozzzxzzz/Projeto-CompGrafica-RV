using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Lista de opções navegável por teclado (W/S, setas, Enter).
// Funciona com Time.timeScale = 0 (não usa tempo escalado).
public class KeyboardMenu : MonoBehaviour
{
    class Item { public Image bar; public TextMeshProUGUI label; public Action onSelect; }

    readonly List<Item> items = new List<Item>();
    int index;

    public void AddItem(string text, Action onSelect)
    {
        var row = UIKit.Rect("Item_" + text, transform);
        UIKit.Layout(row, -1, 64);

        var bar = UIKit.Box("Indicator", row, UITheme.Accent);
        var br = bar.rectTransform;
        br.anchorMin = br.anchorMax = new Vector2(0, 0.5f);
        br.pivot = new Vector2(0, 0.5f);
        br.sizeDelta = new Vector2(5, 44);
        br.anchoredPosition = Vector2.zero;

        var label = UIKit.Text("Label", row, text, UITheme.ItemSize, UITheme.Muted);
        UIKit.Stretch(label.rectTransform);

        items.Add(new Item { bar = bar, label = label, onSelect = onSelect });
        Refresh();
    }

    void OnEnable() { index = 0; Refresh(); }

    void Update()
    {
        if (items.Count == 0) return;

        if (MenuInput.Up) Move(-1);
        else if (MenuInput.Down) Move(1);

        if (MenuInput.Confirm) items[index].onSelect?.Invoke();
    }

    void Move(int dir)
    {
        index = (index + dir + items.Count) % items.Count;
        Refresh();
    }

    void Refresh()
    {
        for (int i = 0; i < items.Count; i++)
        {
            bool sel = i == index;
            items[i].bar.enabled = sel;
            items[i].label.color = sel ? UITheme.Text : UITheme.Muted;
            items[i].label.rectTransform.offsetMin = new Vector2(sel ? 38 : 24, 0);
        }
    }
}