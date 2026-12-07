using UnityEngine;

public class PlayerInteract : MonoBehaviour
{
    public float interactDistance = 3.0f;
    public LayerMask interactLayer; // Defina como "Default" ou crie uma Layer "Interactable"
    public GameObject puzzle2Canvas; // Arraste o Canvas do Puzzle 2 aqui

    private bool isInsidePuzzle = false;

    void Update()
    {
        // Se já está no puzzle, apertar 'E' ou 'ESC' fecha o puzzle
        if (isInsidePuzzle)
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                ClosePuzzle();
            }
            return;
        }

        // Raycast para detectar a TV à frente do jogador
        Ray ray = new Ray(Camera.main.transform.position, Camera.main.transform.forward);
        RaycastHit hit;

        if (Physics.Raycast(ray, out hit, interactDistance))
        {
            if (hit.collider.CompareTag("Puzzle2_TV"))
            {
                // Dica visual no console ou na tela (opcional)
                // Debug.Log("Pressione 'E' para examinar o osciloscópio");

                if (Input.GetKeyDown(KeyCode.E))
                {
                    OpenPuzzle();
                }
            }
        }
    }

    public void OpenPuzzle()
    {
        isInsidePuzzle = true;
        puzzle2Canvas.SetActive(true);

        // Trava movimento e libera o ponteiro do mouse para clicar no Canvas
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        Time.timeScale = 0f; // Opcional: pausa o jogo ao examinar
    }

    public void ClosePuzzle()
    {
        isInsidePuzzle = false;
        puzzle2Canvas.SetActive(false);

        // Devolve o controle do mouse ao jogador 3D
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        Time.timeScale = 1f;
    }
}