using UnityEngine;
using UnityEngine.UI;

// Vagalume de UI: ponto amarelo com brilho pulsante e leve deriva.
public class FireflyGlow : MonoBehaviour
{
    RectTransform rt;
    Image glow, core;
    Vector2 basePos;
    float seed;

    static Sprite glowSprite, coreSprite;
    static Sprite GlowSprite => glowSprite ? glowSprite : (glowSprite = MakeSprite(128, d => Mathf.Pow(1f - d, 2.5f)));
    static Sprite CoreSprite => coreSprite ? coreSprite : (coreSprite = MakeSprite(32, d => Mathf.Clamp01((1f - d) * 6f)));

    public static FireflyGlow Create(Transform parent, Vector2 anchoredPos, float scale = 1f)
    {
        var rt = UIKit.Rect("Firefly", parent);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = Vector2.zero;

        var f = rt.gameObject.AddComponent<FireflyGlow>();
        f.rt = rt;
        f.basePos = anchoredPos;
        f.seed = Random.value * 10f;

        f.glow = UIKit.Box("Glow", rt, new Color(UITheme.Accent.r, UITheme.Accent.g, UITheme.Accent.b, 0.5f));
        f.glow.sprite = GlowSprite;
        f.glow.rectTransform.sizeDelta = Vector2.one * 150f * scale;

        f.core = UIKit.Box("Core", rt, new Color(1f, 0.93f, 0.55f, 1f));
        f.core.sprite = CoreSprite;
        f.core.rectTransform.sizeDelta = Vector2.one * 14f * scale;
        return f;
    }

    void Update()
    {
        float t = Time.unscaledTime + seed;
        rt.anchoredPosition = basePos + new Vector2(Mathf.Sin(t * 0.5f) * 24f, Mathf.Sin(t * 0.8f + 1.3f) * 14f);

        float pulse = 0.5f + 0.5f * Mathf.Sin(t * 2.2f);
        SetAlpha(glow, Mathf.Lerp(0.25f, 0.65f, pulse));
        SetAlpha(core, Mathf.Lerp(0.7f, 1f, pulse));
        glow.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.85f, 1.1f, pulse);
    }

    static void SetAlpha(Image img, float a) { var c = img.color; c.a = a; img.color = c; }

    static Sprite MakeSprite(int size, System.Func<float, float> alphaAt)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
        { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        var px = new Color32[size * size];
        float r = size * 0.5f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r)) / r;
                float a = d >= 1f ? 0f : Mathf.Clamp01(alphaAt(d));
                px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
        tex.SetPixels32(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }
}