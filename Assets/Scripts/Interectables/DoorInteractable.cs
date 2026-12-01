using System.Collections;
using UnityEngine;

// Porta que abre/fecha girando em torno de um pivô (dobradiça).
// Coloque este script no pivô da porta (ou no objeto que gira) e deixe
// o Collider da porta num filho ou no próprio objeto, na layer "interactable".
public class DoorInteractable : MonoBehaviour, IInteractable
{
    [Header("Movimento")]
    [SerializeField] private float openAngle = 90f;   // use valor negativo para abrir pro outro lado
    [SerializeField] private float duration = 0.8f;

    [Header("Trava (opcional)")]
    [Tooltip("Se preenchido, a porta só abre se o player tiver esse item (ItemData.itemId).")]
    [SerializeField] private string requiredItemId = "";
    [SerializeField] private bool consumeItemOnUnlock = false;

    private bool isOpen;
    private bool isMoving;
    private bool unlocked;
    private Quaternion closedRot;
    private Quaternion openRot;

    private void Awake()
    {
        closedRot = transform.localRotation;
        openRot = closedRot * Quaternion.Euler(0f, openAngle, 0f);
        unlocked = string.IsNullOrEmpty(requiredItemId);
    }

    public string GetPrompt()
    {
        if (!unlocked) return "Porta trancada";
        return isOpen ? "Fechar porta" : "Abrir porta";
    }

    public void Interact()
    {
        if (isMoving) return;

        if (!unlocked)
        {
            if (Inventory.Instance != null && Inventory.Instance.HasItem(requiredItemId))
            {
                unlocked = true;
                if (consumeItemOnUnlock) Inventory.Instance.RemoveItem(requiredItemId);
            }
            else
            {
                Debug.Log($"[DoorInteractable] {name} está trancada (precisa de '{requiredItemId}').");
                return;
            }
        }

        StartCoroutine(Move(!isOpen));
    }

    private IEnumerator Move(bool open)
    {
        isMoving = true;

        if (open) SFX.PortaAbrir(transform.position);
        else SFX.PortaFechar(transform.position);

        Quaternion from = transform.localRotation;
        Quaternion to = open ? openRot : closedRot;

        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            transform.localRotation = Quaternion.Slerp(from, to, Mathf.SmoothStep(0f, 1f, t / duration));
            yield return null;
        }

        transform.localRotation = to;
        isOpen = open;
        isMoving = false;
    }
}
