using UnityEngine;
using UnityEngine.InputSystem;

// Fica na câmera do player. Todo frame, faz um raycast a partir do centro
// da tela (onde a mira/crosshair fica) para achar objetos interagíveis
// dentro de alcance, e mostra/atualiza a dica de interação na UI.
// Quando o input do player está travado (inventário, leitura ou inspeção
// abertos), a mira some e nada pode ser interagido.
public class InteractionController : MonoBehaviour
{
    [Header("Configuração do raycast")]
    [SerializeField] private float interactionRange = 3f;
    [SerializeField] private LayerMask interactableLayer;

    [Header("Referências")]
    [SerializeField] private CrosshairUI crosshairUI;
    [SerializeField] private PlayerController player; // se ficar vazio, procura no objeto pai

    private Camera cam;
    private IInteractable currentTarget;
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

        if (currentTarget != null
            && Keyboard.current.eKey.wasPressedThisFrame
            && Time.frameCount != ignoreInteractFrame)
        {
            currentTarget.Interact();
        }
    }

    private void DetectInteractable()
    {
        Ray ray = new Ray(cam.transform.position, cam.transform.forward);

        if (Physics.Raycast(ray, out RaycastHit hit, interactionRange, interactableLayer))
        {
            // GetComponentInParent cobre o caso de o Collider estar num
            // objeto filho enquanto o script IInteractable está no pai.
            IInteractable interactable = hit.collider.GetComponentInParent<IInteractable>();

            if (interactable != null)
            {
                if (interactable != currentTarget)
                {
                    currentTarget = interactable;
                    crosshairUI?.ShowPrompt(interactable.GetPrompt());
                }
                return;
            }
        }

        // Não achou nada interagível na mira — limpa o alvo atual.
        if (currentTarget != null)
        {
            currentTarget = null;
            crosshairUI?.HidePrompt();
        }
    }
}