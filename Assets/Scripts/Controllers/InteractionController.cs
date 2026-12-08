using UnityEngine;
using UnityEngine.InputSystem;

// Fica na câmera do player. Todo frame, faz um raycast a partir do centro
// da tela (onde a mira/crosshair fica) para achar objetos interagíveis
// dentro de alcance, e mostra/atualiza a dica de interação na UI.
// Quando o input do player está travado (inventário, leitura ou inspeção
// abertos), a mira some e nada pode ser interagido.
//
// Este é o ÚNICO script de interação do jogo: qualquer objeto que implemente
// IInteractable (itens, notas, alavancas, puzzles, objeto final...) funciona
// por aqui. Não deve existir outro script lendo a tecla E para interagir.
public class InteractionController : MonoBehaviour
{
    [Header("Configuração do raycast")]
    [SerializeField] private float interactionRange = 3f;
    [SerializeField] private LayerMask interactableLayer;

    [Header("Referências")]
    [SerializeField] private CrosshairUI crosshairUI;
    [SerializeField] private PlayerController player; // se ficar vazio, procura no objeto pai

    [Header("Debug")]
    [Tooltip("Mostra o raio na Scene view e explica no Console por que uma interação não aconteceu.")]
    [SerializeField] private bool debugLogs = false;

    private Camera cam;
    private IInteractable currentTarget;
    private string currentPrompt;
    private bool wasLocked;
    private int ignoreInteractFrame = -1;

    private void Awake()
    {
        cam = GetComponent<Camera>();
        if (cam == null) cam = Camera.main;

        if (player == null)
            player = GetComponentInParent<PlayerController>();
    }

    private void Update()
    {
        bool locked = player != null && player.InputLocked;

        // Só reage quando o estado de trava muda (esconde ou volta a mostrar a mira).
        if (locked != wasLocked)
        {
            wasLocked = locked;
            crosshairUI?.SetVisible(!locked);

            if (locked)
            {
                currentTarget = null;
                currentPrompt = null;
                crosshairUI?.HidePrompt();
            }
            else
            {
                // O E que fechou um painel (leitura, inspeção) não deve
                // contar como uma nova interação no mesmo frame.
                ignoreInteractFrame = Time.frameCount;
            }
        }

        if (locked) return;

        DetectInteractable();

        bool interactPressed = Keyboard.current.eKey.wasPressedThisFrame
                               && Time.frameCount != ignoreInteractFrame;

        if (!interactPressed) return;

        if (debugLogs) LogInteractAttempt();

        if (currentTarget != null)
            currentTarget.Interact();
    }

    private void DetectInteractable()
    {
        Ray ray = new Ray(cam.transform.position, cam.transform.forward);

        if (debugLogs)
            Debug.DrawRay(ray.origin, ray.direction * interactionRange, Color.yellow);

        if (Physics.Raycast(ray, out RaycastHit hit, interactionRange, interactableLayer))
        {
            // GetComponentInParent cobre o caso de o Collider estar num
            // objeto filho enquanto o script IInteractable está no pai.
            IInteractable interactable = hit.collider.GetComponentInParent<IInteractable>();

            if (interactable != null)
            {
                string prompt = interactable.GetPrompt();

                if (interactable != currentTarget)
                {
                    currentTarget = interactable;
                    currentPrompt = prompt;
                    crosshairUI?.ShowPrompt(prompt);
                }
                else if (prompt != currentPrompt)
                {
                    // O texto mudou com o mesmo alvo na mira
                    // (ex.: alavanca ligada ou travada, objeto final liberado).
                    currentPrompt = prompt;
                    crosshairUI?.ShowPrompt(prompt);
                }
                return;
            }
        }

        // Não achou nada interagível na mira — limpa o alvo atual.
        if (currentTarget != null)
        {
            currentTarget = null;
            currentPrompt = null;
            crosshairUI?.HidePrompt();
        }
    }

    // Só roda com 'Debug Logs' ligado, quando o jogador aperta E.
    private void LogInteractAttempt()
    {
        if (currentTarget != null)
        {
            Debug.Log($"[InteractionController] E pressionado. Alvo: {(currentTarget as MonoBehaviour)?.name}");
            return;
        }

        // Sem alvo: olha o que está na mira ignorando a layer, para explicar o motivo.
        Ray ray = new Ray(cam.transform.position, cam.transform.forward);
        if (Physics.Raycast(ray, out RaycastHit anyHit, interactionRange))
        {
            string layerName = LayerMask.LayerToName(anyHit.collider.gameObject.layer);
            Debug.Log($"[InteractionController] E pressionado, sem alvo. Na mira: '{anyHit.collider.name}' (layer '{layerName}'). " +
                      "Ele precisa estar numa layer do campo 'Interactable Layer' e ter um script IInteractable.");
        }
        else
        {
            Debug.Log("[InteractionController] E pressionado, sem alvo. Nada dentro do alcance.");
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawRay(transform.position, transform.forward * interactionRange);
    }
}