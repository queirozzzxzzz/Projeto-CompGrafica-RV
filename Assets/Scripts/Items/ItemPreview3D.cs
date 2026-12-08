using UnityEngine;
using UnityEngine.InputSystem;

// Mostra um modelo 3D numa RenderTexture (exibida num RawImage) e deixa o
// jogador girá-lo arrastando com o botão esquerdo do mouse. É usado tanto pelo
// painel de inventário (ShowItem) quanto pela inspeção de objetos do cenário
// (ShowPrefab). No modo de inspeção, o scroll do mouse também dá zoom.
//
// Este script fica no objeto raiz do "mini-estúdio" de preview, que deve estar
// longe do cenário do jogo (ex.: posição 1000,1000,1000), com uma câmera própria
// (Culling Mask = layer "ItemPreview", Target Texture = a RenderTexture) e uma
// luz própria — o mundo do jogo é escuro, então o modelo precisa da sua luz.
public class ItemPreview3D : MonoBehaviour
{
    [SerializeField] private Camera previewCamera;
    [SerializeField] private Transform pivot;            // onde o modelo é instanciado
    [SerializeField] private RectTransform previewArea;  // o RawImage do inventário (só gira com o mouse sobre ele)

    [Header("Rotação e tamanho")]
    [SerializeField] private float rotationSpeed = 0.4f;
    [SerializeField] private float targetSize = 0.9f;    // maior dimensão do modelo no preview

    [Header("Zoom (modo de inspeção)")]
    [SerializeField] private float minZoom = 0.8f;       // 1 = enquadramento inicial
    [SerializeField] private float maxZoom = 3f;
    [Tooltip("Quanto cada 'clique' do scroll aproxima/afasta (0.12 = 12%).")]
    [SerializeField] private float zoomStep = 0.12f;
    [Tooltip("Quanto maior, mais rápido o zoom acompanha o scroll.")]
    [SerializeField] private float zoomSmoothing = 12f;

    private GameObject currentInstance;
    private int previewLayer;
    private bool isActive;
    private bool inspectMode;
    private bool dragging;

    private float defaultFov;
    private float zoom = 1f;
    private float targetZoom = 1f;

    private void Awake()
    {
        previewLayer = LayerMask.NameToLayer("ItemPreview");
        if (previewLayer < 0)
            Debug.LogWarning("[ItemPreview3D] A layer 'ItemPreview' não existe. Crie em Project Settings > Tags and Layers.");

        if (previewCamera != null)
        {
            defaultFov = previewCamera.fieldOfView;
            previewCamera.enabled = false;
        }
    }

    // Liga/desliga a câmera de preview (só renderiza com o painel aberto).
    // inspectMode: se true (inspeção de objetos do cenário), o giro funciona
    // em qualquer lugar da tela e o scroll dá zoom; se false (inventário),
    // só gira sobre o previewArea e o scroll fica livre para trocar de item.
    public void SetActive(bool active, bool inspectMode = false)
    {
        isActive = active;
        this.inspectMode = active && inspectMode;
        dragging = false;
        ResetZoom();

        if (previewCamera != null)
            previewCamera.enabled = active;
    }

    public void ShowItem(ItemData item)
    {
        ShowPrefab(item != null ? item.previewPrefab : null);
    }

    public void ShowPrefab(GameObject prefab)
    {
        if (currentInstance != null)
        {
            Destroy(currentInstance);
            currentInstance = null;
        }

        pivot.rotation = Quaternion.identity;
        ResetZoom();

        if (prefab == null)
            return;

        currentInstance = Instantiate(prefab, pivot);
        currentInstance.transform.localPosition = Vector3.zero;
        currentInstance.transform.localRotation = Quaternion.identity;

        if (previewLayer >= 0)
            SetLayerRecursively(currentInstance, previewLayer);

        FitToView(currentInstance);
    }

    private void Update()
    {
        if (!isActive || pivot == null) return;

        Mouse mouse = Mouse.current;
        if (mouse == null) return;

        HandleZoom(mouse);
        HandleRotation(mouse);
    }

    private void HandleZoom(Mouse mouse)
    {
        if (!inspectMode || previewCamera == null) return;

        float scroll = mouse.scroll.ReadValue().y;
        if (Mathf.Abs(scroll) > 0.01f)
        {
            float factor = scroll > 0f ? 1f + zoomStep : 1f / (1f + zoomStep);
            targetZoom = Mathf.Clamp(targetZoom * factor, minZoom, maxZoom);
        }

        // Suaviza o zoom (usa tempo não escalado para funcionar mesmo com o jogo pausado).
        zoom = Mathf.Lerp(zoom, targetZoom, 1f - Mathf.Exp(-zoomSmoothing * Time.unscaledDeltaTime));
        ApplyZoom();
    }

    private void HandleRotation(Mouse mouse)
    {
        if (mouse.leftButton.wasPressedThisFrame)
        {
            dragging = inspectMode || previewArea == null ||
                       RectTransformUtility.RectangleContainsScreenPoint(
                           previewArea, mouse.position.ReadValue(), null);
        }

        if (mouse.leftButton.wasReleasedThisFrame)
            dragging = false;

        if (!dragging) return;

        Vector2 delta = mouse.delta.ReadValue();
        pivot.Rotate(Vector3.up, -delta.x * rotationSpeed, Space.World);
        pivot.Rotate(Vector3.right, delta.y * rotationSpeed, Space.World);
    }

    // Zoom por campo de visão: aproxima sem a câmera atravessar o modelo.
    private void ApplyZoom()
    {
        if (previewCamera == null) return;

        float halfFovRad = defaultFov * 0.5f * Mathf.Deg2Rad;
        previewCamera.fieldOfView = 2f * Mathf.Atan(Mathf.Tan(halfFovRad) / zoom) * Mathf.Rad2Deg;
    }

    private void ResetZoom()
    {
        zoom = 1f;
        targetZoom = 1f;
        ApplyZoom();
    }

    // Escala o modelo para um tamanho padrão e o centraliza no pivot,
    // já que modelos de fontes diferentes vêm em escalas bem diferentes.
    private void FitToView(GameObject instance)
    {
        Renderer[] renderers = instance.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return;

        Bounds bounds = GetBounds(renderers);
        float maxSize = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
        if (maxSize <= 0.0001f) return;

        instance.transform.localScale *= targetSize / maxSize;

        bounds = GetBounds(renderers);
        instance.transform.position += pivot.position - bounds.center;
    }

    private static Bounds GetBounds(Renderer[] renderers)
    {
        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            bounds.Encapsulate(renderers[i].bounds);
        return bounds;
    }

    private static void SetLayerRecursively(GameObject obj, int layer)
    {
        obj.layer = layer;
        foreach (Transform child in obj.transform)
            SetLayerRecursively(child.gameObject, layer);
    }
}