using System;
using UnityEngine;
using UnityEngine.Events;

[RequireComponent(typeof(Collider))]
public class Lever : MonoBehaviour, IInteractable
{
    [Header("Identificação do Puzzle")]
    [SerializeField] [Range(0, 3)] private int leverId = 0;

    [Header("Estado da Alavanca")]
    [SerializeField] private bool isLocked = false;
    [SerializeField] private bool isOn = false;
    [SerializeField] private string promptOn = "[E] Desativar alavanca";
    [SerializeField] private string promptOff = "[E] Acionar alavanca";
    [SerializeField] private string promptLocked = "Alavanca travada";

    [Header("Animator do Asset")]
    [SerializeField] private Animator animator;
    [Tooltip("Nome do parâmetro Bool no Animator (ex: LeverUp). Deixe vazio se não usar Bool.")]
    [SerializeField] private string boolParameterName = "LeverUp";
    [Tooltip("Opcional: nome do estado/animação ao ligar (usado se Bool Parameter Name estiver vazio).")]
    [SerializeField] private string onStateName = "";
    [Tooltip("Opcional: nome do estado/animação ao desligar (usado se Bool Parameter Name estiver vazio).")]
    [SerializeField] private string offStateName = "";

    [Header("Eventos ao acionar")]
    public UnityEvent onLeverActivated;
    public UnityEvent onLeverDeactivated;

    public int LeverId => leverId;
    public bool IsOn => isOn;
    public bool IsLocked => isLocked;

    public event Action<Lever> OnLeverChanged;

    private void Awake()
    {
        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>();
        }

        ApplyVisualState(instant: true);
    }

    // Compatibilidade com a interface do seu amigo (GetPrompt) e com o seu código (GetPromptText)
    public string GetPrompt()
    {
        if (isLocked) return promptLocked;
        return isOn ? promptOn : promptOff;
    }

    public string GetPromptText()
    {
        return GetPrompt();
    }

    // Compatibilidade com IInteractable.Interact() sem parâmetros
    public void Interact()
    {
        Interact(null);
    }

    // Mantém a assinatura com interactor caso algum script seu passe o GameObject
    public void Interact(GameObject interactor)
    {
        if (isLocked) return;

        isOn = !isOn;
        ApplyVisualState(instant: false);

        if (isOn)
            onLeverActivated?.Invoke();
        else
            onLeverDeactivated?.Invoke();

        OnLeverChanged?.Invoke(this);
        Debug.Log($"Lever {leverId} -> isOn = {isOn}");
    }

    public void SetState(bool newState, bool lockAfter = false)
    {
        isOn = newState;
        isLocked = lockAfter;
        ApplyVisualState(instant: false);
        OnLeverChanged?.Invoke(this);
    }

    public void SetLocked(bool locked)
    {
        isLocked = locked;
    }

    private void ApplyVisualState(bool instant)
    {
        if (animator == null) return;

        // Caso 1: Animator usa parâmetro Bool (ex: "LeverUp")
        if (!string.IsNullOrEmpty(boolParameterName) && HasParameter(animator, boolParameterName, AnimatorControllerParameterType.Bool))
        {
            animator.SetBool(boolParameterName, isOn);
            return;
        }

        // Caso 2: Toca diretamente o nome do estado/clip se informado
        string targetState = isOn ? onStateName : offStateName;
        if (!string.IsNullOrEmpty(targetState))
        {
            if (instant)
                animator.Play(targetState, 0, 1f);
            else
                animator.CrossFade(targetState, 0.1f);
        }
    }

    private static bool HasParameter(Animator anim, string paramName, AnimatorControllerParameterType type)
    {
        foreach (AnimatorControllerParameter param in anim.parameters)
        {
            if (param.name == paramName && param.type == type)
            {
                return true;
            }
        }
        return false;
    }
}