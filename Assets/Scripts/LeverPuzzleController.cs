using System.Collections.Generic;
using DoorScript;
using UnityEngine;
using UnityEngine.Events;

public class LeverPuzzleController : MonoBehaviour
{
    [Header("Alavancas do Puzzle")]
    [SerializeField] private List<Lever> levers = new List<Lever>();

    [Header("Combinação Correta por ID (índices 0, 1, 2, 3)")]
    [SerializeField] private List<bool> targetCombination = new List<bool> { true, false, true, false };

    [Header("Porta e Comportamento")]
    [SerializeField] private Door targetDoor;
    [SerializeField] private bool openDoorOnlyOnce = true;
    [SerializeField] private bool lockLeversOnSolved = true;

    [Header("Eventos Opcionais")]
    public UnityEvent onPuzzleSolved;
    public UnityEvent onCombinationChanged;

    private bool isSolved = false;

    private void OnEnable()
    {
        foreach (Lever lever in levers)
        {
            if (lever != null)
            {
                lever.OnLeverChanged += HandleLeverChanged;
            }
        }
    }

    private void OnDisable()
    {
        foreach (Lever lever in levers)
        {
            if (lever != null)
            {
                lever.OnLeverChanged -= HandleLeverChanged;
            }
        }
    }

    private void HandleLeverChanged(Lever changedLever)
    {
        onCombinationChanged?.Invoke();

        if (isSolved && openDoorOnlyOnce) return;

        if (IsCombinationCorrect())
        {
            Debug.Log("Combinação correta! Chamando targetDoor.OpenDoor()...");
            isSolved = true;

            if (lockLeversOnSolved)
            {
                foreach (Lever lever in levers)
                {
                    if (lever != null) lever.SetLocked(true);
                }
            }

            if (targetDoor != null)
            {
                targetDoor.OpenDoor();
            }

            onPuzzleSolved?.Invoke();
        }
    }

    public bool IsCombinationCorrect()
    {
        if (levers.Count == 0 || targetCombination.Count < 4)
        {
            return false;
        }

        // Garante que cada ID de 0 a 3 esteja coberto e batendo com o alvo
        bool[] checkedIds = new bool[targetCombination.Count];

        foreach (Lever lever in levers)
        {
            if (lever == null) return false;

            int id = lever.LeverId;
            if (id < 0 || id >= targetCombination.Count)
            {
                return false;
            }

            if (lever.IsOn != targetCombination[id])
            {
                return false;
            }

            checkedIds[id] = true;
        }

        for (int i = 0; i < checkedIds.Length; i++)
        {
            if (!checkedIds[i]) return false;
        }

        return true;
    }

    [ContextMenu("Resetar Puzzle")]
    public void ResetPuzzle()
    {
        isSolved = false;
        foreach (Lever lever in levers)
        {
            if (lever != null)
            {
                lever.SetState(false, lockAfter: false);
            }
        }
    }
}