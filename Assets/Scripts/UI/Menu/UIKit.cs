using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Cores e tamanhos (referência: Canvas 1920x1080)
public static class UITheme
{
    public static readonly Color Background = new Color32(5, 5, 8, 255);
    public static readonly Color Accent     = new Color32(255, 214, 51, 255);
    public static readonly Color Text       = new Color32(245, 245, 247, 255);
    public static readonly Color Muted      = new Color32(140, 140, 150, 255);
    public static readonly Color Chip       = new Color32(28, 28, 34, 255);

    public const float TitleSize = 112f;
    public const float ItemSize  = 40f;
    public const float BodySize  = 30f;
    public const float SmallSize = 22f;
    public const float LeftMargin = 180f;
}

// Helpers para criar UI por código
public static class UIKit
{
    public static Canvas SetupCanvas(GameObject go, int sortingOrder)
    {
        var canvas = go.GetComponent<Canvas>();
        if (!canvas) canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortingOrder;

        var scaler = go.GetComponent<CanvasScaler>();
        if (!scaler) scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        if (!go.GetComponent<GraphicRaycaster>()) go.AddComponent<GraphicRaycaster>();
        return canvas;
    }

    public static RectTransform Rect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        return rt;
    }

    public static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    public static RectTransform Fullscreen(string name, Transform parent, Color color)
    {
        var rt = Rect(name, parent);
        Stretch(rt);
        var img = rt.gameObject.AddComponent<Image>();
        img.color = color;
        return rt;
    }

    public static Image Box(string name, Transform parent, Color color)
    {
        var rt = Rect(name, parent);
        var img = rt.gameObject.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    public static TextMeshProUGUI Text(string name, Transform parent, string text, float size, Color color,
        FontStyles style = FontStyles.Normal, TextAlignmentOptions align = TextAlignmentOptions.Left, float spacing = 0f)
    {
        var rt = Rect(name, parent);
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.fontStyle = style;
        t.alignment = align;
        t.characterSpacing = spacing;
        t.raycastTarget = false;
        return t;
    }

    public static void Layout(RectTransform rt, float width, float height)
    {
        var le = rt.gameObject.GetComponent<LayoutElement>();
        if (!le) le = rt.gameObject.AddComponent<LayoutElement>();
        if (width >= 0) le.preferredWidth = width;
        if (height >= 0) le.preferredHeight = height;
    }

    public static void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    public static void Spacer(Transform parent, float height) => Layout(Rect("Spacer", parent), -1, height);

    // Barra amarela abaixo do título
    public static void Divider(Transform parent)
    {
        var wrap = Rect("Divider", parent);
        Layout(wrap, -1, 6);
        var r = Box("Bar", wrap, UITheme.Accent).rectTransform;
        r.anchorMin = r.anchorMax = new Vector2(0, 0.5f);
        r.pivot = new Vector2(0, 0.5f);
        r.sizeDelta = new Vector2(96, 5);
        r.anchoredPosition = new Vector2(4, 0);
    }

    // Coluna vertical alinhada à esquerda (título, textos, itens)
    public static RectTransform Column(Transform parent, float width = 1000f, float spacing = 14f)
    {
        var rt = Rect("Column", parent);
        rt.anchorMin = rt.anchorMax = new Vector2(0, 0.5f);
        rt.pivot = new Vector2(0, 0.5f);
        rt.anchoredPosition = new Vector2(UITheme.LeftMargin, 0);
        rt.sizeDelta = new Vector2(width, 0);

        var v = rt.gameObject.AddComponent<VerticalLayoutGroup>();
        v.spacing = spacing;
        v.childAlignment = TextAnchor.UpperLeft;
        v.childControlWidth = v.childControlHeight = true;
        v.childForceExpandWidth = true;
        v.childForceExpandHeight = false;

        rt.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        return rt;
    }

    // Dica no canto inferior (ex.: "Enter  selecionar")
    public static TextMeshProUGUI Corner(Transform parent, string text, bool right)
    {
        var t = Text("Hint", parent, text, UITheme.SmallSize, UITheme.Muted, FontStyles.Normal,
            right ? TextAlignmentOptions.BottomRight : TextAlignmentOptions.BottomLeft);
        var rt = t.rectTransform;
        var a = new Vector2(right ? 1 : 0, 0);
        rt.anchorMin = rt.anchorMax = rt.pivot = a;
        rt.sizeDelta = new Vector2(700, 40);
        rt.anchoredPosition = new Vector2(right ? -170 : 170, 48);
        return t;
    }

    // "Tecla" (W A S D, TAB, E...)
    public static RectTransform Chip(Transform parent, string label, float width)
    {
        var rt = Rect("Chip_" + label, parent);
        var img = rt.gameObject.AddComponent<Image>();
        img.color = UITheme.Chip;
        img.raycastTarget = false;
        Layout(rt, width, 44);
        var t = Text("Label", rt, label, 20, UITheme.Text, FontStyles.Bold, TextAlignmentOptions.Center, 4);
        Stretch(t.rectTransform);
        return rt;
    }
}