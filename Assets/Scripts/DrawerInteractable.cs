using System.Collections;
using UnityEngine;

// Gaveta que desliza para fora/dentro. Coloque no objeto da gaveta
// (a parte que se move). 'openOffset' é o deslocamento LOCAL ao abrir.
public class DrawerInteractable : MonoBehaviour, IInteractable
{
    [SerializeField] private Vector3 openOffset = new Vector3(0f, 0f, 0.4f);
    [SerializeField] private float duration = 0.5f;

    private bool isOpen;
    private bool isMoving;
    private Vector3 closedPos;

    private void Awake()
    {
        closedPos = transform.localPosition;
    }

    public string GetPrompt() => isOpen ? "Fechar gaveta" : "Abrir gaveta";

    public void Interact()
    {
        if (isMoving) return;
        StartCoroutine(Move(!isOpen));
    }

    private IEnumerator Move(bool open)
    {
        isMoving = true;
        SFX.Gaveta(transform.position);

        Vector3 from = transform.localPosition;
        Vector3 to = open ? closedPos + openOffset : closedPos;

        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            transform.localPosition = Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / duration));
            yield return null;
        }

        transform.localPosition = to;
        isOpen = open;
        isMoving = false;
    }
}
