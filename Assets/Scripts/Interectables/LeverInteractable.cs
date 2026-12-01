using UnityEngine;
using UnityEngine.Events;

// Alavanca liga/desliga. Opcionalmente gira um 'handle' visual.
// Use onActivated / onDeactivated no Inspector para ligar a ação.
public class LeverInteractable : MonoBehaviour, IInteractable
{
    [SerializeField] private string leverName = "alavanca";
    [SerializeField] private bool startsOn = false;

    [Header("Visual (opcional)")]
    [SerializeField] private Transform handle;
    [SerializeField] private float onAngle = -60f;   // rotação local em X quando ligada
    [SerializeField] private float offAngle = 60f;   // rotação local em X quando desligada
    [SerializeField] private float rotateSpeed = 360f;

    [Header("Eventos")]
    [SerializeField] private UnityEvent onActivated;
    [SerializeField] private UnityEvent onDeactivated;

    private bool isOn;

    private void Awake()
    {
        isOn = startsOn;
        if (handle != null)
            handle.localRotation = Quaternion.Euler(isOn ? onAngle : offAngle, 0f, 0f);
    }

    private void Update()
    {
        if (handle == null) return;

        Quaternion target = Quaternion.Euler(isOn ? onAngle : offAngle, 0f, 0f);
        handle.localRotation = Quaternion.RotateTowards(handle.localRotation, target, rotateSpeed * Time.deltaTime);
    }

    public string GetPrompt() => isOn ? $"Desligar {leverName}" : $"Ligar {leverName}";

    public void Interact()
    {
        isOn = !isOn;
        SFX.Alavanca(transform.position);

        if (isOn) onActivated?.Invoke();
        else onDeactivated?.Invoke();
    }
}
