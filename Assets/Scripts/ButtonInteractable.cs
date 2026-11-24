using UnityEngine;
using UnityEngine.Events;

// Botão apertável. Use o evento onPressed no Inspector para ligar a ação
// (acender uma luz, liberar uma porta, etc.).
public class ButtonInteractable : MonoBehaviour, IInteractable
{
    [SerializeField] private string buttonName = "botão";
    [SerializeField] private bool singleUse = false;
    [SerializeField] private float cooldown = 0.5f;
    [SerializeField] private UnityEvent onPressed;

    private bool used;
    private float nextAllowedTime;

    public string GetPrompt() => $"Apertar {buttonName}";

    public void Interact()
    {
        if (singleUse && used) return;
        if (Time.time < nextAllowedTime) return;

        used = true;
        nextAllowedTime = Time.time + cooldown;

        SFX.Botao(transform.position);
        onPressed?.Invoke();
    }
}
