using UnityEngine;
using UnityEngine.InputSystem;

// Controla o pulso de sonar do celular usando um efeito de p�s-processamento
// em tela cheia (SonarEdge.shader, via Full Screen Pass Renderer Feature).
// Em vez de trocar material objeto por objeto, esse script s� envia
// propriedades globais de shader (origem, raio, quantidade, borr�o) que o
// efeito de tela cheia l� para desenhar arestas + preenchimento cinza.
public class SonarController : MonoBehaviour
{
    [Header("Configura��o do pulso")]
    [SerializeField] private float pulseRadius = 8f;
    [SerializeField] private float cooldownDuration = 3f;

    [Header("Decaimento do pulso")]
    [Tooltip("Quanto o pulso decai por segundo enquanto o player est� parado.")]
    [SerializeField] private float idleDecayRate = 0.25f;
    [Tooltip("Decaimento extra por unidade de velocidade do player (esvai mais r�pido andando).")]
    [SerializeField] private float movementDecayMultiplier = 0.6f;

    [Header("Refer�ncias")]
    [SerializeField] private Transform pulseOrigin; // normalmente a pr�pria c�mera do player
    [SerializeField] private PlayerController player; // para ler a velocidade atual

    private static readonly int SonarOriginID = Shader.PropertyToID("_SonarOrigin");
    private static readonly int SonarRadiusID = Shader.PropertyToID("_SonarRadius");
    private static readonly int SonarAmountID = Shader.PropertyToID("_SonarAmount");

    private float cooldownTimer;
    private bool isOnCooldown;

    private Vector3 revealOrigin;
    private float revealAmount; // 0 = totalmente escondido, 1 = rec�m revelado

    // Exposto para o sistema de detec��o do invasor consultar
    // (cada pulso conta como "uso do sonar" para a chance cumulativa).
    public int PulseUseCount { get; private set; }

    public bool CanPulse => !isOnCooldown;

    // Input travado (inventário, leitura, etc.): o sonar não dispara.
    private bool InputBlocked => player != null && player.InputLocked;

    private void Awake()
    {
        if (player == null) player = GetComponentInParent<PlayerController>();
        if (player == null) player = FindFirstObjectByType<PlayerController>();

        if (player == null)
            Debug.LogWarning("[SonarController] Nenhum PlayerController encontrado; o sonar não vai respeitar a trava de input.");
    }

    private void Update()
    {
        if (isOnCooldown)
        {
            cooldownTimer -= Time.deltaTime;
            if (cooldownTimer <= 0f)
                isOnCooldown = false;
        }

        // Input tempor�rio: bot�o esquerdo do mouse dispara o pulso.
        // Depois isso deve ser chamado pela roda de a��o, s� quando
        // o celular estiver "equipado" na m�o do player.
        if (!InputBlocked && Mouse.current.leftButton.wasPressedThisFrame && CanPulse)
        {
            Pulse();
        }

        DecayReveal();
        PushShaderGlobals();
    }

    // Chamado quando o player pega/re-equipa o celular � reinicia o cooldown,
    // conforme a regra de design (recarrega ao puxar o celular de novo).
    public void ResetCooldown()
    {
        isOnCooldown = false;
        cooldownTimer = 0f;
    }

    public void Pulse()
    {
        if (!CanPulse) return;

        isOnCooldown = true;
        cooldownTimer = cooldownDuration;
        PulseUseCount++;

        revealOrigin = pulseOrigin != null ? pulseOrigin.position : transform.position;
        revealAmount = 1f; // rec�m revelado � decai a partir daqui
        // SFX.Sonar(revealOrigin);
        RunStats.AddSonarPulse();

        // TODO: aqui � o ponto certo para notificar o sistema de detec��o
        // do invasor sobre mais um "uso do sonar" (chance cumulativa),
        // ex.: DetectionSystem.Instance.RegisterSonarUse();
    }

    private void DecayReveal()
    {
        if (revealAmount <= 0f) return;

        float speed = player != null ? player.CurrentSpeed : 0f;
        float decayRate = idleDecayRate + speed * movementDecayMultiplier;
        revealAmount = Mathf.Max(0f, revealAmount - decayRate * Time.deltaTime);
    }

    private void PushShaderGlobals()
    {
        Shader.SetGlobalVector(SonarOriginID, revealOrigin);
        Shader.SetGlobalFloat(SonarRadiusID, pulseRadius);
        Shader.SetGlobalFloat(SonarAmountID, revealAmount);
    }
}