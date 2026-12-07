using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

// Objeto que termina o jogo, mas só se uma flag estiver ligada (ex.: a flag
// que um item específico liga ao entrar no inventário). Sem a flag, a
// interação não faz nada e a dica avisa que falta algo.
public class EndGameInteractable : MonoBehaviour, IInteractable
{
    [Header("Condição")]
    [Tooltip("Flag que precisa estar ligada. Deve ser igual ao 'Flag On Pickup' do item.")]
    [SerializeField] private string requiredFlag = "tem_item_final";

    [Header("Dicas mostradas na mira")]
    [SerializeField] private string lockedPrompt = "Está faltando algo...";
    [SerializeField] private string unlockedPrompt = "Terminar";

    [Header("Ao terminar")]
    [Tooltip("Opcional: cena carregada ao terminar (precisa estar no Build Settings).")]
    [SerializeField] private string endSceneName;
    [Tooltip("Opcional: ações extras, ex.: mostrar um painel de fim de jogo ou tocar um som.")]
    [SerializeField] private UnityEvent onGameEnded;

    private bool finished;

    public string GetPrompt()
    {
        return GameFlags.Has(requiredFlag) ? unlockedPrompt : lockedPrompt;
    }

    public void Interact()
    {
        if (finished) return;

        if (!GameFlags.Has(requiredFlag))
        {
            Debug.Log($"[EndGameInteractable] Flag '{requiredFlag}' ainda não está ligada.");
            return;
        }

        finished = true;
        onGameEnded?.Invoke();

        if (!string.IsNullOrEmpty(endSceneName))
            SceneManager.LoadScene(endSceneName);
    }
}