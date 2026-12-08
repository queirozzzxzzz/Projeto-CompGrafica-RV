using UnityEngine;

// COLOQUE ESTE ARQUIVO EM: Assets/Mansao/PortaAutomatica.cs
// (crie a pasta "Mansao" dentro de Assets; NAO coloque dentro de Assets/Editor)
//
// Porta provisória: desliza para o lado quando o Player chega perto
// e volta a fechar quando ele se afasta.
// Depois pode ser trocada por uma porta que abre com interação.
public class PortaAutomatica : MonoBehaviour
{
    public Vector3 openOffset = new Vector3(1.4f, 0f, 0f); // para onde a porta desliza
    public float openDistance = 2.2f;                      // distancia (m) para abrir
    public float speed = 3f;                               // velocidade (m/s)

    private Transform player;
    private Vector3 closedPos;

    private void Start()
    {
        closedPos = transform.position;
        CharacterController cc = FindFirstObjectByType<CharacterController>();
        if (cc != null) player = cc.transform;
    }

    private void Update()
    {
        if (player == null) return;

        // Distancia so no plano horizontal (ignora a altura)
        Vector3 a = new Vector3(player.position.x, 0f, player.position.z);
        Vector3 b = new Vector3(closedPos.x, 0f, closedPos.z);
        bool near = Vector3.Distance(a, b) < openDistance;

        Vector3 target = near ? closedPos + openOffset : closedPos;
        transform.position = Vector3.MoveTowards(transform.position, target, speed * Time.deltaTime);
    }
}
