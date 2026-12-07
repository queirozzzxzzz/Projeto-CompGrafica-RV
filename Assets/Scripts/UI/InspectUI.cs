using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

// Visualizador de inspeção de objetos do cenário. Mostra o modelo 3D no
// mesmo mini-estúdio usado pelo inventário (ItemPreview3D), trava o jogador
// enquanto está aberto e fecha com E ou Esc.
//
// IMPORTANTE: este script deve morar num objeto que fica SEMPRE ATIVO
// (ex.: um "InspectController" vazio) — NUNCA no próprio panelRoot.
public class InspectUI : MonoBehaviour
{
    public static InspectUI Instance { get; private set; }

    [SerializeField] private GameObject panelRoot;
    [SerializeField] private TextMeshProUGUI titleText;        // opcional
    [SerializeField] private TextMeshProUGUI descriptionText;  // opcional
    [SerializeField] private ItemPreview3D preview3D;
    [SerializeField] private PlayerController player;

    private bool isOpen;
    private int openedFrame;
    private InspectableInteractable current;

    private void Awake()
    {
        Instance = this;
        panelRoot.SetActive(false);
    }

    private void Update()
    {
        if (!isOpen) return;

        // Ignora o E do mesmo frame em que a inspeção abriu (era o E da interação).
        if (Time.frameCount == openedFrame) return;

        if (Keyboard.current.eKey.wasPressedThisFrame || Keyboard.current.escapeKey.wasPressedThisFrame)
            Close();
    }

    public void Show(InspectableInteractable source, GameObject prefab, string title, string description)
    {
        if (isOpen) return;

        isOpen = true;
        openedFrame = Time.frameCount;
        current = source;

        panelRoot.SetActive(true);
        if (titleText != null) titleText.text = title;
        if (descriptionText != null) descriptionText.text = description;

        if (player != null) player.InputLocked = true;

        if (preview3D != null)
        {
            preview3D.SetActive(true, true); // gira arrastando em qualquer lugar da tela
            preview3D.ShowPrefab(prefab);
        }

        source.SetWorldVisible(false);
    }

    public void Close()
    {
        if (!isOpen) return;

        isOpen = false;
        panelRoot.SetActive(false);

        if (preview3D != null)
        {
            preview3D.SetActive(false);
            preview3D.ShowPrefab(null); // remove a cópia do visualizador
        }

        if (current != null) current.SetWorldVisible(true);
        current = null;

        if (player != null) player.InputLocked = false;
    }
}