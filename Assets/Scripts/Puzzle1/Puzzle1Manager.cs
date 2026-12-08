using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class Puzzle1Manager : MonoBehaviour
{
    [Header("--- 1. CONFIGURAÇÃO DE PROXIMIDADE E CÂMARA ---")]
    public Transform cameraPrincipal; // Arraste a MainCamera para aqui
    public Transform pontoCloseUp;    // O GameObject vazio em frente ao monitor para o zoom
    public float distanciaInteracao = 3.0f;
    public GameObject objetoMesa;     // Arraste (Prb)Desk2 para aqui

    [Header("--- 2. CONTROLO DO JOGADOR ---")]
    public GameObject playerCapsule;  // Arraste o objeto Player / PlayerCapsule inteiro para aqui

    [Header("--- 3. FEEDBACK NA TELA DO JOGADOR (HUD) ---")]
    public TMP_Text hudFeedbackText;  // Arraste o Texto_Feedback_P1 para aqui

    [Header("--- 4. CROSSHAIR NO MONITOR (WASD + E) ---")]
    public Camera cameraUI;
    public RectTransform crosshairUI;
    public Image imagemCrosshair;
    public float velocidadeCrosshair = 450f;
    public Vector2 limitesX = new Vector2(-460f, 460f);
    public Vector2 limitesY = new Vector2(-380f, 380f);
    public Color corCrosshairNormal = Color.white;
    public Color corCrosshairAlvo = new Color(0.2f, 1f, 0.9f, 1f);

    [Header("--- 5. ÁREAS CLICÁVEIS DOS BLOCOS (RECT TRANSFORMS) ---")]
    public RectTransform areaBateria;
    public RectTransform areaMod1;
    public RectTransform areaMod2;
    public RectTransform areaDisjuntor;
    public RectTransform areaEnergizar;

    [Header("--- 6. CORES DO MONITOR ---")]
    public Color corDesligado = new Color(0.8f, 0.16f, 0.16f, 1f);
    public Color corLigado = new Color(0.15f, 0.95f, 0.35f, 1f);

    [Header("--- 7. BLOCOS DO DIAGRAMA (OUTLINES E TEXTOS) ---")]
    public Outline molduraBateria;
    public TMP_Text statusBateriaText;

    public Outline molduraMod1;
    public TMP_Text statusMod1Text;

    public Outline molduraMod2;
    public TMP_Text statusMod2Text;

    public Outline molduraSaida;
    public TMP_Text statusSaidaText;

    [Header("--- 8. DISJUNTOR, ENERGIZAR E DIAGNÓSTICO ---")]
    public Outline molduraDisjuntor;
    public RectTransform chaveDisjuntor;
    public Image imagemChaveDisjuntor;
    public Outline molduraEnergizar;
    public TMP_Text textoEnergizar;
    public TMP_Text textoDiagnostico;

    [Header("--- 9. TRILHAS DE CONEXÃO (SEGMENTOS POR TRECHO) ---")]
    public Image[] trilhasBateria;
    public Image[] trilhasMod1;
    public Image[] trilhasMod2;
    public Image[] trilhasDisjuntor;
    public Image[] trilhasSaida;

    [Header("--- 10. SPOTLIGHTS SOBRE A MESA (VERDE, AZUL, VERMELHO) ---")]
    public Light[] spotlightsSequencia = new Light[3];

    private bool bateriaOn = false;
    private bool mod1On = false;
    private bool mod2On = false;
    private bool disjuntorFechado = false;
    private bool isUnlocked = false;
    private bool emModoPuzzle = false;

    private Transform parentCameraOriginal;
    private Vector3 posicaoCameraOriginal;
    private Quaternion rotacaoCameraOriginal;

    private CharacterController charControllerJogador;
    private Rigidbody rbJogador;
    private bool rbEraKinematic;

    void Start()
    {
        if (cameraUI == null && crosshairUI != null)
        {
            Canvas canvasPai = crosshairUI.GetComponentInParent<Canvas>();
            if (canvasPai != null) cameraUI = canvasPai.worldCamera;
        }

        if (crosshairUI != null)
        {
            crosshairUI.anchoredPosition = Vector2.zero;
            crosshairUI.gameObject.SetActive(false);
        }

        AtualizarHudFeedback("");
        AlternarSpotlights(false);
        AtualizarInterface("SISTEMA EM STANDBY.\nAGUARDANDO OPERADOR.");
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

        // Verifica proximidade e olhar para a mesa/monitor fora do modo puzzle
        if (!emModoPuzzle)
        {
            if (OlhandoParaMesa())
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

        // Controles dentro do modo puzzle
        MoverCrosshair();
        AtualizarCorCrosshairHover();

        if (PressionouE())
        {
            InteragirComBlocoSobCrosshair();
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

    bool OlhandoParaMesa()
    {
        if (cameraPrincipal == null) return false;

        Ray ray = new Ray(cameraPrincipal.position, cameraPrincipal.forward);
        if (Physics.Raycast(ray, out RaycastHit hit, distanciaInteracao, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            bool acertouMesa = (objetoMesa != null && (hit.collider.gameObject == objetoMesa || hit.transform.IsChildOf(objetoMesa.transform)));
            bool acertouPuzzle = hit.transform.IsChildOf(transform);
            return acertouMesa || acertouPuzzle;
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

    Vector2 LerDirecaoWASD()
    {
        float moveX = 0f;
        float moveY = 0f;

#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null)
        {
            if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) moveX -= 1f;
            if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) moveX += 1f;
            if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed) moveY -= 1f;
            if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed) moveY += 1f;
            return new Vector2(moveX, moveY);
        }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) moveX -= 1f;
        if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) moveX += 1f;
        if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) moveY -= 1f;
        if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) moveY += 1f;
#endif
        return new Vector2(moveX, moveY);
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

        if (crosshairUI != null)
        {
            crosshairUI.anchoredPosition = Vector2.zero;
            crosshairUI.gameObject.SetActive(true);
        }

        AtualizarHudFeedback("[W / A / S / D] Mover Mira   |   [E] Ativar   |   [ESC] Sair");
        AtualizarInterface("SELECIONE OS MÓDULOS NA SEQUÊNCIA.");
    }

    void SairModoPuzzle()
    {
        emModoPuzzle = false;
        AtualizarHudFeedback("");

        if (crosshairUI != null)
            crosshairUI.gameObject.SetActive(false);

        if (cameraPrincipal != null)
        {
            cameraPrincipal.SetParent(parentCameraOriginal);
            cameraPrincipal.localPosition = posicaoCameraOriginal;
            cameraPrincipal.localRotation = rotacaoCameraOriginal;
        }

        AlternarControleJogador(true);
    }

    void AlternarControleJogador(bool ativo)
    {
        if (playerCapsule != null)
        {
            Transform raizJogador = playerCapsule.transform;
            CharacterController cc = playerCapsule.GetComponentInParent<CharacterController>();
            Rigidbody rb = playerCapsule.GetComponentInParent<Rigidbody>();

            if (cc != null) raizJogador = cc.transform;
            else if (rb != null) raizJogador = rb.transform;

            if (cc != null)
            {
                charControllerJogador = cc;
                charControllerJogador.enabled = ativo;
            }
            if (rb != null)
            {
                rbJogador = rb;
                if (!ativo)
                {
                    rbEraKinematic = rbJogador.isKinematic;
                    rbJogador.isKinematic = true;
                }
                else
                {
                    rbJogador.isKinematic = rbEraKinematic;
                }
            }

            string[] scriptsMovimento = {
                "FirstPersonController",
                "StarterAssetsInputs",
                "PlayerController",
                "PlayerMovement",
                "FPSController",
                "PlayerInput"
            };

            MonoBehaviour[] componentes = raizJogador.GetComponentsInChildren<MonoBehaviour>(true);
            foreach (MonoBehaviour comp in componentes)
            {
                if (comp == null || comp == this) continue;
                string nomeTipo = comp.GetType().Name;
                for (int i = 0; i < scriptsMovimento.Length; i++)
                {
                    if (nomeTipo == scriptsMovimento[i])
                    {
                        comp.enabled = ativo;
                        break;
                    }
                }
            }
        }

        if (cameraPrincipal != null)
        {
            var interactionCtrl = cameraPrincipal.GetComponent("InteractionController") as Behaviour;
            if (interactionCtrl != null) interactionCtrl.enabled = ativo;
        }
    }

    // =========================================================================
    // MOVIMENTAÇÃO E DETECÇÃO DO CROSSHAIR NO CANVAS
    // =========================================================================

    void MoverCrosshair()
    {
        if (crosshairUI == null) return;

        Vector2 direcao = LerDirecaoWASD();
        if (direcao.sqrMagnitude > 1f) direcao.Normalize();

        Vector2 novaPos = crosshairUI.anchoredPosition + (direcao * velocidadeCrosshair * Time.deltaTime);
        novaPos.x = Mathf.Clamp(novaPos.x, limitesX.x, limitesX.y);
        novaPos.y = Mathf.Clamp(novaPos.y, limitesY.x, limitesY.y);

        crosshairUI.anchoredPosition = novaPos;
    }

    bool CrosshairSobreArea(RectTransform areaAlvo)
    {
        if (crosshairUI == null || areaAlvo == null || cameraUI == null) return false;

        Vector2 pontoTela = RectTransformUtility.WorldToScreenPoint(cameraUI, crosshairUI.position);
        return RectTransformUtility.RectangleContainsScreenPoint(areaAlvo, pontoTela, cameraUI);
    }

    void AtualizarCorCrosshairHover()
    {
        if (imagemCrosshair == null) return;

        bool sobreAlgumBloco =
            CrosshairSobreArea(areaBateria) ||
            CrosshairSobreArea(areaMod1) ||
            CrosshairSobreArea(areaMod2) ||
            CrosshairSobreArea(areaDisjuntor) ||
            CrosshairSobreArea(areaEnergizar);

        imagemCrosshair.color = sobreAlgumBloco ? corCrosshairAlvo : corCrosshairNormal;
    }

    void InteragirComBlocoSobCrosshair()
    {
        if (CrosshairSobreArea(areaBateria))
            ProcessarAcao(0);
        else if (CrosshairSobreArea(areaMod1))
            ProcessarAcao(1);
        else if (CrosshairSobreArea(areaMod2))
            ProcessarAcao(2);
        else if (CrosshairSobreArea(areaDisjuntor))
            ProcessarAcao(3);
        else if (CrosshairSobreArea(areaEnergizar))
            ProcessarAcao(4);
    }

    // =========================================================================
    // LÓGICA DO CIRCUITO ELÉTRICO
    // =========================================================================

    void ProcessarAcao(int indiceAcao)
    {
        string msgDiagnostico = "";

        switch (indiceAcao)
        {
            case 0: // Bateria
                bateriaOn = !bateriaOn;
                if (!bateriaOn)
                {
                    mod1On = false;
                    mod2On = false;
                    disjuntorFechado = false;
                    msgDiagnostico = "FONTE DESLIGADA.\nMÓDULOS SEM ENERGIA.";
                }
                else
                {
                    msgDiagnostico = "BATERIA ATIVA.\nALIMENTAÇÃO LIBERADA.";
                }
                break;

            case 1: // Módulo 01
                if (!bateriaOn)
                {
                    msgDiagnostico = "FALHA: LIGUE A BATERIA PRIMEIRO.";
                    break;
                }
                mod1On = !mod1On;
                if (!mod1On) disjuntorFechado = false;
                msgDiagnostico = mod1On ? "MÓDULO 01 ESTABILIZADO." : "MÓDULO 01 DESATIVADO.";
                break;

            case 2: // Módulo 02
                if (!bateriaOn)
                {
                    msgDiagnostico = "FALHA: LIGUE A BATERIA PRIMEIRO.";
                    break;
                }
                mod2On = !mod2On;
                if (!mod2On) disjuntorFechado = false;
                msgDiagnostico = mod2On ? "MÓDULO 02 ESTABILIZADO." : "MÓDULO 02 DESATIVADO.";
                break;

            case 3: // Disjuntor Central
                if (!bateriaOn || !mod1On || !mod2On)
                {
                    msgDiagnostico = "BLOQUEADO: ATIVE BATERIA,\nMOD-01 E MOD-02 ANTES.";
                    break;
                }
                disjuntorFechado = !disjuntorFechado;
                msgDiagnostico = disjuntorFechado
                    ? "DISJUNTOR FECHADO!\nPRONTO PARA ENERGIZAR."
                    : "DISJUNTOR CENTRAL ABERTO.";
                break;

            case 4: // Energizar Sistema
                if (!disjuntorFechado)
                {
                    msgDiagnostico = "ERRO: FECHE O DISJUNTOR\nCENTRAL PRIMEIRO.";
                    break;
                }
                SolvePuzzle();
                return;
        }

        AtualizarInterface(msgDiagnostico);
    }

    void SolvePuzzle()
    {
        isUnlocked = true;
        AtualizarHudFeedback("");
        AlternarSpotlights(true);
        AtualizarInterface("CIRCUITO ENERGIZADO!\nPROJEÇÃO ÓPTICA ATIVA.");

        Invoke(nameof(SairModoPuzzle), 2.5f);
    }

    void AtualizarInterface(string mensagem)
    {
        if (textoDiagnostico != null) textoDiagnostico.text = mensagem;

        // 1. Bateria
        if (molduraBateria != null) molduraBateria.effectColor = bateriaOn ? corLigado : corDesligado;
        if (statusBateriaText != null) statusBateriaText.text = bateriaOn ? "BATERIA: ON" : "BATERIA: OFF";
        PintarTrilhas(trilhasBateria, bateriaOn);

        // 2. Módulo 01
        if (molduraMod1 != null) molduraMod1.effectColor = mod1On ? corLigado : corDesligado;
        if (statusMod1Text != null) statusMod1Text.text = mod1On ? "MOD-1: ON" : "MOD-1: OFF";
        PintarTrilhas(trilhasMod1, mod1On);

        // 3. Módulo 02
        if (molduraMod2 != null) molduraMod2.effectColor = mod2On ? corLigado : corDesligado;
        if (statusMod2Text != null) statusMod2Text.text = mod2On ? "MOD-2: ON" : "MOD-2: OFF";
        PintarTrilhas(trilhasMod2, mod2On);

        // 4. Disjuntor Central
        if (molduraDisjuntor != null) molduraDisjuntor.effectColor = disjuntorFechado ? corLigado : corDesligado;
        if (imagemChaveDisjuntor != null) imagemChaveDisjuntor.color = disjuntorFechado ? corLigado : corDesligado;
        if (chaveDisjuntor != null)
            chaveDisjuntor.localRotation = Quaternion.Euler(0f, 0f, disjuntorFechado ? 0f : 25f);
        PintarTrilhas(trilhasDisjuntor, disjuntorFechado);

        // 5. Indicador Energizar Sistema
        if (molduraEnergizar != null) molduraEnergizar.effectColor = disjuntorFechado ? corLigado : corDesligado;
        if (textoEnergizar != null) textoEnergizar.color = disjuntorFechado ? corLigado : corDesligado;

        // 6. Bloco de Saída
        if (molduraSaida != null) molduraSaida.effectColor = isUnlocked ? corLigado : corDesligado;
        if (statusSaidaText != null) statusSaidaText.text = isUnlocked ? "SAÍDA: ON" : "SAÍDA: OFF";
        PintarTrilhas(trilhasSaida, isUnlocked);
    }

    void PintarTrilhas(Image[] trilhas, bool ativo)
    {
        if (trilhas == null) return;
        Color cor = ativo ? corLigado : corDesligado;
        foreach (var img in trilhas)
        {
            if (img != null) img.color = cor;
        }
    }

    void AlternarSpotlights(bool ligado)
    {
        if (spotlightsSequencia == null) return;
        foreach (var spot in spotlightsSequencia)
        {
            if (spot != null) spot.enabled = ligado;
        }
    }
}