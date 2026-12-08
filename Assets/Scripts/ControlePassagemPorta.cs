using UnityEngine;
using TMPro;

public class ControlePassagemPorta : MonoBehaviour
{
    [Header("--- FLAGS (GameFlags) ---")]
    [Tooltip("Nome exato da flag configurada no ItemData do fusível")]
    public string flagFusivel = "fusivel_ok";

    [Tooltip("Opcional: preencha apenas se o Puzzle 3 também ativar uma flag no GameFlags ao abrir a porta")]
    public string flagPortaAberta = "";

    [Header("--- REFERÊNCIAS DA PORTA ---")]
    [Tooltip("Arraste o objeto 3D da folha da porta que gira ou se move quando o Puzzle 3 é resolvido")]
    public Transform objetoPortaVisual;

    [Tooltip("Arraste o Box Collider sólido que já está bloqueando o vão da porta")]
    public Collider colisorBloqueio;

    [Header("--- DETECÇÃO E FEEDBACK NA TELA (HUD) ---")]
    public TMP_Text hudFeedbackText;
    [Tooltip("Distância em metros da porta em que o aviso aparece na tela")]
    public float distanciaAviso = 1.8f;

    [Header("--- CONCLUSÃO ---")]
    [Tooltip("Arraste o objeto com CompletionScreen. Se vazio, o script procura na cena.")]
    public CompletionScreen telaConclusao;
    [Tooltip("Metros que o jogador precisa andar além da porta para a tela de conclusão aparecer")]
    public float margemAtravessar = 0.6f;

    private bool portaAberta = false;
    private Vector3 posInicialPorta;
    private Quaternion rotInicialPorta;
    private Transform cameraJogador;

    // Geometria do vão (calculada uma vez, enquanto o colisor ainda está ativo)
    private bool concluido = false;
    private Vector3 centroPorta;
    private Vector3 eixoPassagem = Vector3.forward;
    private float meiaLarguraPorta = 1f;
    private float ladoInicial = 0f; // +1 ou -1: lado em que o jogador começou

    void OnEnable()
    {
        GameFlags.OnFlagSet += AoAtivarFlag;
    }

    void OnDisable()
    {
        GameFlags.OnFlagSet -= AoAtivarFlag;
    }

    void Start()
    {
        if (Camera.main != null)
            cameraJogador = Camera.main.transform;

        if (objetoPortaVisual != null)
        {
            posInicialPorta = objetoPortaVisual.localPosition;
            rotInicialPorta = objetoPortaVisual.localRotation;
        }

        CalcularGeometriaPorta();
        VerificarFlags();
        AtualizarBloqueio();
        AtualizarHud("");
    }

    void Update()
    {
        if (cameraJogador == null && Camera.main != null)
            cameraJogador = Camera.main.transform;

        // Guarda de que lado da porta o jogador começou
        if (ladoInicial == 0f && cameraJogador != null && colisorBloqueio != null)
            ladoInicial = DistanciaAoLongoDaPassagem() >= 0f ? 1f : -1f;

        // 1. Detecta automaticamente se o Puzzle 3 abriu a porta fisicamente
        if (!portaAberta && objetoPortaVisual != null)
        {
            bool girou = Quaternion.Angle(objetoPortaVisual.localRotation, rotInicialPorta) > 15f;
            bool moveu = Vector3.Distance(objetoPortaVisual.localPosition, posInicialPorta) > 0.1f;
            bool desativou = !objetoPortaVisual.gameObject.activeInHierarchy;

            if (girou || moveu || desativou)
            {
                portaAberta = true;
            }
        }

        // 2. Libera ou mantém o bloqueio físico
        bool podePassar = PodeAtravessar();
        if (colisorBloqueio != null)
            colisorBloqueio.enabled = !podePassar;

        // 3. Se já pode passar, esconde qualquer aviso e checa se atravessou
        if (podePassar)
        {
            AtualizarHud("");
            VerificarAtravessou();
            return;
        }

        // 4. Mede a distância real entre o jogador e a superfície do colisor da porta
        if (cameraJogador != null && colisorBloqueio != null)
        {
            Vector3 pontoMaisProximo = colisorBloqueio.ClosestPoint(cameraJogador.position);
            float distancia = Vector3.Distance(pontoMaisProximo, cameraJogador.position);

            if (distancia <= distanciaAviso)
            {
                if (!portaAberta)
                    AtualizarHud("A porta está trancada.");
                else
                    AtualizarHud("Você precisa coletar o fusível antes de atravessar.");
            }
            else
            {
                AtualizarHud("");
            }
        }
    }

    void AoAtivarFlag(string flag)
    {
        VerificarFlags();
        AtualizarBloqueio();
    }

    void VerificarFlags()
    {
        if (!string.IsNullOrEmpty(flagPortaAberta) && GameFlags.Has(flagPortaAberta))
            portaAberta = true;
    }

    public void AbrirPorta()
    {
        portaAberta = true;
        AtualizarBloqueio();
    }

    bool PodeAtravessar()
    {
        bool temFusivel = string.IsNullOrEmpty(flagFusivel) || GameFlags.Has(flagFusivel);
        return portaAberta && temFusivel;
    }

    void AtualizarBloqueio()
    {
        if (colisorBloqueio != null)
            colisorBloqueio.enabled = !PodeAtravessar();
    }

    void AtualizarHud(string mensagem)
    {
        if (hudFeedbackText == null) return;

        bool mostrar = !string.IsNullOrEmpty(mensagem);
        if (hudFeedbackText.gameObject.activeSelf != mostrar)
            hudFeedbackText.gameObject.SetActive(mostrar);

        if (mostrar && hudFeedbackText.text != mensagem)
            hudFeedbackText.text = mensagem;
    }

    // ---------------- CONCLUSÃO ----------------

    // Descobre o centro do vão e a direção "de passagem" (o eixo mais fino do colisor).
    void CalcularGeometriaPorta()
    {
        if (colisorBloqueio == null) return;

        var box = colisorBloqueio as BoxCollider;
        if (box != null)
        {
            Transform t = box.transform;
            Vector3 s = Vector3.Scale(box.size, t.lossyScale);
            bool finoEmX = Mathf.Abs(s.x) < Mathf.Abs(s.z);

            centroPorta = t.TransformPoint(box.center);
            eixoPassagem = finoEmX ? t.right : t.forward;
            meiaLarguraPorta = (finoEmX ? Mathf.Abs(s.z) : Mathf.Abs(s.x)) * 0.5f;
        }
        else
        {
            Bounds b = colisorBloqueio.bounds;
            bool finoEmX = b.size.x < b.size.z;

            centroPorta = b.center;
            eixoPassagem = finoEmX ? Vector3.right : Vector3.forward;
            meiaLarguraPorta = (finoEmX ? b.extents.z : b.extents.x);
        }

        eixoPassagem.y = 0f;
        eixoPassagem.Normalize();
    }

    // Positivo de um lado da porta, negativo do outro.
    float DistanciaAoLongoDaPassagem()
    {
        Vector3 d = cameraJogador.position - centroPorta;
        d.y = 0f;
        return Vector3.Dot(d, eixoPassagem);
    }

    void VerificarAtravessou()
    {
        if (concluido || ladoInicial == 0f || cameraJogador == null) return;

        Vector3 d = cameraJogador.position - centroPorta;
        d.y = 0f;
        float ao_longo = Vector3.Dot(d, eixoPassagem);
        float lateral = (d - eixoPassagem * ao_longo).magnitude;

        bool passouParaOutroLado = ao_longo * ladoInicial < -margemAtravessar;
        bool dentroDoVao = lateral <= meiaLarguraPorta + 1f;

        if (passouParaOutroLado && dentroDoVao)
            Concluir();
    }

    void Concluir()
    {
        concluido = true;
        AtualizarHud("");

        if (telaConclusao == null)
            telaConclusao = FindFirstObjectByType<CompletionScreen>();

        if (telaConclusao != null)
            telaConclusao.Show(Time.timeSinceLevelLoad, RunStats.SonarPulses);
        else
            Debug.LogWarning("[ControlePassagemPorta] Nenhum CompletionScreen encontrado na cena.");
    }
}