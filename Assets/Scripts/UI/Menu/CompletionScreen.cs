using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Coloque na cena do jogo e chame Show(tempo, pulsos) ao ligar o gerador.
public class CompletionScreen : MonoBehaviour
{
    GameObject overlay;
    TextMeshProUGUI timeValue, pulsesValue;

    void Awake()
    {
        UIKit.SetupCanvas(gameObject, 110);
        var bg = UIKit.Fullscreen("Overlay", transform, UITheme.Background);
        overlay = bg.gameObject;

        FireflyGlow.Create(bg, new Vector2(540, 60));

        var col = UIKit.Column(bg);
        UIKit.Text("Title", col, "A luz voltou.", UITheme.TitleSize, UITheme.Text, FontStyles.Bold);
        UIKit.Divider(col);
        UIKit.Spacer(col, 8);
        UIKit.Text("Subtitle", col, "Você chegou ao gerador e trouxe a energia de volta à mansão do seu avô.",
            UITheme.BodySize, UITheme.Muted);
        UIKit.Spacer(col, 6);

        timeValue   = StatRow(col, "Tempo de jogo");
        pulsesValue = StatRow(col, "Pulsos de sonar");
        UIKit.Spacer(col, 30);

        var menu = col.gameObject.AddComponent<KeyboardMenu>();
        menu.AddItem("Jogar de novo", () =>
        {
            Time.timeScale = 1f;
            RunStats.Reset();
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        });
        menu.AddItem("Sair", UIKit.Quit);

        UIKit.Corner(bg, "Setas ou W S  navegar        Enter  selecionar", true);
        overlay.SetActive(false);
    }

    public void Show(float playTimeSeconds, int sonarPulses)
    {
        int m = (int)(playTimeSeconds / 60f), s = (int)(playTimeSeconds % 60f);
        timeValue.text = $"{m:00}:{s:00}";
        pulsesValue.text = sonarPulses.ToString();

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        Time.timeScale = 0f;
        overlay.SetActive(true);
    }

    static TextMeshProUGUI StatRow(Transform parent, string label)
    {
        var row = UIKit.Rect("Stat_" + label, parent);
        var h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
        h.spacing = 24;
        h.childAlignment = TextAnchor.MiddleLeft;
        h.childControlWidth = h.childControlHeight = true;
        h.childForceExpandWidth = h.childForceExpandHeight = false;
        UIKit.Layout(row, -1, 40);

        var l = UIKit.Text("Label", row, label, 26, UITheme.Muted);
        UIKit.Layout(l.rectTransform, 290, -1);
        return UIKit.Text("Value", row, "--", 26, UITheme.Text, FontStyles.Bold);
    }
}