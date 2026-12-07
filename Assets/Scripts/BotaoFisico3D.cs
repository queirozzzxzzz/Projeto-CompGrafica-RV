using UnityEngine;
using System.Collections;

[RequireComponent(typeof(BoxCollider))]
public class BotaoFisico3D : MonoBehaviour
{
    [Header("Configuração")]
    public string corDoBotao; // Ex: "Verde", "Vermelho", "Azul" - use os mesmos nomes do seu código antigo
    public Puzzle2Manager puzzleManager; // Arraste o objeto que controla o puzzle para aqui

    [Header("Animação (Feedback Tátil)")]
    public float profundidadeClique = 0.001f; // O quanto o botão afunda

    private Vector3 posicaoOriginal;
    private bool pressionado = false;

    void Start()
    {
        // Guarda a posição inicial para o botão saber para onde voltar
        posicaoOriginal = transform.localPosition;
    }

    // O Unity chama esta função automaticamente quando o jogador clica no Box Collider com o rato
    void OnMouseDown()
    {
        if (!pressionado && puzzleManager != null)
        {
            StartCoroutine(AnimacaoPressionar());

            // Envia a cor para o gestor do puzzle (ajuste o nome da função se a sua for diferente)
            puzzleManager.PressColorButton(corDoBotao);
        }
    }

    IEnumerator AnimacaoPressionar()
    {
        pressionado = true;

        // Afunda o botão (ajuste para o eixo correto dependendo de como modelou o botão. Pode ser Z ou Y)
        transform.localPosition = posicaoOriginal - new Vector3(0, 0, profundidadeClique);

        yield return new WaitForSeconds(0.15f);

        // Retorna o botão à posição original
        transform.localPosition = posicaoOriginal;
        pressionado = false;
    }
}