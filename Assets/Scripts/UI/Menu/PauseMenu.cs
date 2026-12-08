using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

// Coloque em um GameObject na cena do jogo. Q pausa/continua.
public class PauseMenu : MonoBehaviour
{
    GameObject overlay;
    bool paused;
    CursorLockMode prevLock;
    bool prevVisible;

    void Awake()
    {
        UIKit.SetupCanvas(gameObject, 100);

        var c = UITheme.Background;
        var bg = UIKit.Fullscreen("Overlay", transform, new Color(c.r, c.g, c.b, 0.94f));
        overlay = bg.gameObject;

        var col = UIKit.Column(bg);
        UIKit.Text("Title", col, "Pausado", UITheme.TitleSize, UITheme.Text, FontStyles.Bold, TextAlignmentOptions.Left, 6);
        UIKit.Divider(col);
        UIKit.Spacer(col, 28);

        var menu = col.gameObject.AddComponent<KeyboardMenu>();
        menu.AddItem("Continuar", Resume);
        menu.AddItem("Sair", Quit);

        UIKit.Corner(bg, "Q  continuar", true);

        overlay.SetActive(false);
    }

    void Update()
    {
        if (!MenuInput.Pause) return;
        if (!paused && Time.timeScale == 0f) return; // ex.: tela de conclusão aberta
        if (paused) Resume(); else Pause();
    }

    void Pause()
    {
        paused = true;
        prevLock = Cursor.lockState;
        prevVisible = Cursor.visible;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        Time.timeScale = 0f;
        AudioListener.pause = true;
        overlay.SetActive(true);
    }

    void Resume()
    {
        paused = false;
        overlay.SetActive(false);
        Time.timeScale = 1f;
        AudioListener.pause = false;
        Cursor.lockState = prevLock;
        Cursor.visible = prevVisible;
    }

    void Quit()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        UIKit.Quit();
    }
}