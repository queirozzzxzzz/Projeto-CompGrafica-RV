using UnityEngine;

// Objeto do cenário que pode ser inspecionado em 3D: ao interagir, uma cópia
// dele aparece no visualizador (girável com o mouse) e o original some da
// cena. Ao fechar, o original reaparece no mesmo lugar. Não entra no inventário.
public class InspectableInteractable : MonoBehaviour, IInteractable
{
    [SerializeField] private string displayName = "Objeto";

    [Tooltip("Texto mostrado no painel enquanto o objeto é inspecionado.")]
    [TextArea(2, 6)]
    [SerializeField] private string description;

    [Tooltip("Modelo 3D mostrado no visualizador. Use um prefab só visual (sem scripts) e com os materiais originais.")]
    [SerializeField] private GameObject inspectPrefab;

    private Renderer[] renderers;

    private void Awake()
    {
        renderers = GetComponentsInChildren<Renderer>();
    }

    public string GetPrompt() => $"Inspecionar {displayName}";

    public void Interact()
    {
        if (InspectUI.Instance == null)
        {
            Debug.LogWarning("[InspectableInteractable] Nenhuma InspectUI encontrada na cena.");
            return;
        }

        if (inspectPrefab == null)
        {
            Debug.LogWarning($"[InspectableInteractable] '{name}' está sem Inspect Prefab.");
            return;
        }

        InspectUI.Instance.Show(this, inspectPrefab, displayName, description);
    }

    // Esconde/mostra o objeto original enquanto a cópia está sendo inspecionada.
    // O objeto nunca é movido, então volta exatamente ao mesmo lugar.
    public void SetWorldVisible(bool visible)
    {
        foreach (Renderer r in renderers)
        {
            if (r != null) r.enabled = visible;
        }
    }
}