using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class Puzzle2Manager : MonoBehaviour
{
    [Header("--- CONFIGURAÇÃO DE PROXIMIDADE E CÂMARA ---")]
    public Transform cameraPrincipal; // Arraste a MainCamera para aqui
    public Transform pontoCloseUp;    // O GameObject vazio em frente à TV para o zoom
    public float distanciaInteracao = 3.0f;
    public GameObject objetoDaTV;     // O objeto 3D da TV para o Raycast

    [Header("--- CONTROLO DO JOGADOR ---")]
    public GameObject playerCapsule;  // Arraste o objeto Player / PlayerCapsule inteiro para aqui

    [Header("--- FEEDBACK NA TELA DO JOGADOR (HUD) ---")]
    public TMP_Text hudFeedbackText;  // Arraste o Texto_Feedback_HUD para aqui

    [Header("--- ETAPA 1: Sequência de Cores ---")]
    public string targetColorSequence = "VAB";
    private string currentColorSequence = "";
    public GameObject colorPanelUI;
    public TMP_Text sequenceDisplayText;

    [Header("--- ETAPA 2: Ajuste de Ondas ---")]
    public GameObject wavePanelUI;
    public BotaoRotativo3D knobFrequencia;
    public BotaoRotativo3D knobAmplitude;

    [Range(0, 10)] public float targetFrequency = 7.0f;
    [Range(0, 10)] public float targetAmplitude = 4.0f;
    public float tolerance = 0.4f;

    [Header("--- ETAPA 3: Recompensa / Conclusão ---")]
    public Transform drawerTransform;
    public Vector3 drawerOpenOffset = new Vector3(0, 0, -0.4f);
    public GameObject fuseItemInDrawer;
    public TMP_Text statusText;

    private bool isUnlocked = false;
    private bool emModoPuzzle = false;

    private Transform parentCameraOriginal;
    private Vector3 posicaoCameraOriginal;
    private Quaternion rotacaoCameraOriginal;

    void Start()
    {
        if (colorPanelUI != null) colorPanelUI.SetActive(true);
        if (wavePanelUI != null) wavePanelUI.SetActive(false);
        if (fuseItemInDrawer != null) fuseItemInDrawer.SetActive(false);

        AtualizarHudFeedback("");

        if (knobFrequencia != null)
        {
            knobFrequencia.controleTeclado = BotaoRotativo3D.TipoTeclado.Teclas_WS;
            knobFrequencia.podeInteragir = false;
        }

        if (knobAmplitude != null)
        {
            knobAmplitude.controleTeclado = BotaoRotativo3D.TipoTeclado.Teclas_AD;
            knobAmplitude.podeInteragir = false;
        }
    }

    void Update()
    {
        if (isUnlocked)
        {
            AtualizarHudFeedback("");
            return;
        }

        // Sair do Puzzle ao apertar 'Esc'
        if (emModoPuzzle && PressionouEsc())
        {
            SairModoPuzzle();
            return;
        }

        // Verifica proximidade e olhar para a TV fora do modo puzzle
        if (!emModoPuzzle)
        {
            if (OlhandoParaTV())
            {
                AtualizarHudFeedback("Pressione [E] para interagir");

                if (PressionouE())
                {
                    EntrarModoPuzzle();
                }
            }
            else
            {
                AtualizarHudFeedback("");
            }
            return;
        }

        // Valida as ondas em tempo real se estiver no puzzle e na etapa 2
        if (wavePanelUI != null && wavePanelUI.activeSelf)
        {
            CheckWaveAlignment();
        }
    }

    // Garante que a câmara fica estritamente estática no ponto de close-up a cada frame
    void LateUpdate()
    {
        if (emModoPuzzle && pontoCloseUp != null && cameraPrincipal != null)
        {
            cameraPrincipal.position = pontoCloseUp.position;
            cameraPrincipal.rotation = pontoCloseUp.rotation;
        }
    }

    bool OlhandoParaTV()
    {
        if (cameraPrincipal == null || objetoDaTV == null) return false;

        Ray ray = new Ray(cameraPrincipal.position, cameraPrincipal.forward);
        if (Physics.Raycast(ray, out RaycastHit hit, distanciaInteracao, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            return hit.collider.gameObject == objetoDaTV || hit.transform.IsChildOf(objetoDaTV.transform);
        }

        return false;
    }

    void AtualizarHudFeedback(string mensagem)
    {
        if (hudFeedbackText == null) return;

        bool mostrar = !string.IsNullOrEmpty(mensagem);
        if (hudFeedbackText.gameObject.activeSelf != mostrar)
            hudFeedbackText.gameObject.SetActive(mostrar);

        if (mostrar && hudFeedbackText.text != mensagem)
            hudFeedbackText.text = mensagem;
    }

    bool PressionouE()
    {
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null)
            return Keyboard.current.eKey.wasPressedThisFrame;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetKeyDown(KeyCode.E);
#else
        return false;
#endif
    }

    bool PressionouEsc()
    {
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null)
            return Keyboard.current.escapeKey.wasPressedThisFrame;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetKeyDown(KeyCode.Escape);
#else
        return false;
#endif
    }

    void EntrarModoPuzzle()
    {
        emModoPuzzle = true;

        if (cameraPrincipal != null)
        {
            parentCameraOriginal = cameraPrincipal.parent;
            posicaoCameraOriginal = cameraPrincipal.localPosition;
            rotacaoCameraOriginal = cameraPrincipal.localRotation;

            // Desacopla temporariamente do Player para evitar conflito de posição
            cameraPrincipal.SetParent(null);
        }

        AlternarControleJogador(false);

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        bool naEtapaOndas = (wavePanelUI != null && wavePanelUI.activeSelf);

        if (knobFrequencia != null) knobFrequencia.podeInteragir = naEtapaOndas;
        if (knobAmplitude != null) knobAmplitude.podeInteragir = naEtapaOndas;

        if (naEtapaOndas)
        {
            AtualizarHudFeedback("[W / S] Frequência   |   [A / D] Amplitude   |   [ESC] Sair");
            if (statusText != null) statusText.text = "SINTONIZE AS ONDAS";
        }
        else
        {
            AtualizarHudFeedback("[Clique] Selecionar Cor   |   [ESC] Sair");
            if (statusText != null) statusText.text = "INSIRA O CÓDIGO DE CORES";
        }
    }

    void SairModoPuzzle()
    {
        emModoPuzzle = false;
        AtualizarHudFeedback("");

        if (cameraPrincipal != null)
        {
            cameraPrincipal.SetParent(parentCameraOriginal);
            cameraPrincipal.localPosition = posicaoCameraOriginal;
            cameraPrincipal.localRotation = rotacaoCameraOriginal;
        }

        AlternarControleJogador(true);

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        if (knobFrequencia != null) knobFrequencia.podeInteragir = false;
        if (knobAmplitude != null) knobAmplitude.podeInteragir = false;
    }

    void AlternarControleJogador(bool ativo)
    {
        if (playerCapsule != null)
        {
            var firstPerson = playerCapsule.GetComponent("FirstPersonController") as Behaviour;
            if (firstPerson != null) firstPerson.enabled = ativo;

            var starterInput = playerCapsule.GetComponent("StarterAssetsInputs") as Behaviour;
            if (starterInput != null) starterInput.enabled = ativo;

            var customPlayer = playerCapsule.GetComponent("PlayerController") as Behaviour;
            if (customPlayer != null) customPlayer.enabled = ativo;
        }

        if (cameraPrincipal != null)
        {
            var interactionCtrl = cameraPrincipal.GetComponent("InteractionController") as Behaviour;
            if (interactionCtrl != null) interactionCtrl.enabled = ativo;
        }
    }

    // --- MÉTODOS DA ETAPA 1 (Cores) ---
    public void PressColorButton(string colorCode)
    {
        if (isUnlocked || !emModoPuzzle) return;

        currentColorSequence += colorCode;
        if (sequenceDisplayText != null) sequenceDisplayText.text = currentColorSequence;

        if (currentColorSequence.Length >= targetColorSequence.Length)
        {
            if (currentColorSequence == targetColorSequence)
            {
                if (statusText != null) statusText.text = "ACESSANDO SINTONIZADOR...";
                Invoke(nameof(StartWaveStage), 1.0f);
            }
            else
            {
                if (statusText != null) statusText.text = "SEQUÊNCIA INCORRETA!";
                currentColorSequence = "";
                Invoke(nameof(ResetSequenceText), 1.0f);
            }
        }
    }

    void StartWaveStage()
    {
        if (colorPanelUI != null) colorPanelUI.SetActive(false);
        if (wavePanelUI != null) wavePanelUI.SetActive(true);

        if (knobFrequencia != null) knobFrequencia.podeInteragir = true;
        if (knobAmplitude != null) knobAmplitude.podeInteragir = true;

        AtualizarHudFeedback("[W / S] Frequência   |   [A / D] Amplitude   |   [ESC] Sair");
        if (statusText != null) statusText.text = "SINTONIZE AS ONDAS";
    }

    void ResetSequenceText()
    {
        if (sequenceDisplayText != null) sequenceDisplayText.text = "";
        if (statusText != null) statusText.text = "INSIRA O CÓDIGO DE CORES";
    }

    // --- MÉTODOS DA ETAPA 2 (Ondas) ---
    void CheckWaveAlignment()
    {
        if (knobFrequencia == null || knobAmplitude == null) return;

        float freqDiff = Mathf.Abs(knobFrequencia.valorAtual - targetFrequency);
        float ampDiff = Mathf.Abs(knobAmplitude.valorAtual - targetAmplitude);

        if (freqDiff <= tolerance && ampDiff <= tolerance)
        {
            SolvePuzzle();
        }
    }

    // --- MÉTODOS DA ETAPA 3 (Recompensa) ---
    void SolvePuzzle()
    {
        isUnlocked = true;
        AtualizarHudFeedback("");

        if (knobFrequencia != null) knobFrequencia.podeInteragir = false;
        if (knobAmplitude != null) knobAmplitude.podeInteragir = false;

        if (statusText != null) statusText.text = "SINAL SINTONIZADO! CIRCUITO LIBERADO.";

        if (fuseItemInDrawer != null) fuseItemInDrawer.SetActive(true);
        if (drawerTransform != null) StartCoroutine(OpenDrawerCoroutine());

        Invoke(nameof(SairModoPuzzle), 2.5f);
    }

    IEnumerator OpenDrawerCoroutine()
    {
        Vector3 startPos = drawerTransform.localPosition;
        Vector3 targetPos = startPos + drawerOpenOffset;
        float elapsed = 0f;

        while (elapsed < 1.0f)
        {
            drawerTransform.localPosition = Vector3.Lerp(startPos, targetPos, elapsed);
            elapsed += Time.unscaledDeltaTime * 2.0f;
            yield return null;
        }

        drawerTransform.localPosition = targetPos;
    }
}