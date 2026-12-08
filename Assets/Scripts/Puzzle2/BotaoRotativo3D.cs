using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class BotaoRotativo3D : MonoBehaviour
{
    public enum TipoTeclado
    {
        Teclas_WS,
        Teclas_AD
    }

    [Header("Controle por Teclado")]
    public TipoTeclado controleTeclado = TipoTeclado.Teclas_WS;
    public float velocidadeRotacao = 90f;

    [Header("Limites de Ângulo")]
    public float anguloMinimo = -120f;
    public float anguloMaximo = 120f;

    [Header("Eixo de Rotação (Ative apenas um)")]
    public bool rodarNoEixoX = false;
    public bool rodarNoEixoY = false;
    public bool rodarNoEixoZ = true;

    [Header("Valores para o Puzzle")]
    public float valorMinimo = 1f;
    public float valorMaximo = 30f;
    public float valorAtual = 15f;

    public bool podeInteragir = false;

    private float anguloAtual = 0f;

    void Start()
    {
        float t = Mathf.InverseLerp(valorMinimo, valorMaximo, valorAtual);
        anguloAtual = Mathf.Lerp(anguloMinimo, anguloMaximo, t);
        AtualizarRotacaoVisual();
    }

    void Update()
    {
        if (!podeInteragir) return;

        float input = LerInputTeclado();
        if (Mathf.Approximately(input, 0f)) return;

        anguloAtual += input * velocidadeRotacao * Time.deltaTime;
        anguloAtual = Mathf.Clamp(anguloAtual, anguloMinimo, anguloMaximo);

        AtualizarRotacaoVisual();

        float t = Mathf.InverseLerp(anguloMinimo, anguloMaximo, anguloAtual);
        valorAtual = Mathf.Lerp(valorMinimo, valorMaximo, t);
    }

    float LerInputTeclado()
    {
        float input = 0f;

#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null)
        {
            if (controleTeclado == TipoTeclado.Teclas_WS)
            {
                if (Keyboard.current.wKey.isPressed) input += 1f;
                if (Keyboard.current.sKey.isPressed) input -= 1f;
            }
            else
            {
                if (Keyboard.current.dKey.isPressed) input += 1f;
                if (Keyboard.current.aKey.isPressed) input -= 1f;
            }
            return Mathf.Clamp(input, -1f, 1f);
        }
#endif

#if ENABLE_LEGACY_INPUT_MANAGER
        if (controleTeclado == TipoTeclado.Teclas_WS)
        {
            if (Input.GetKey(KeyCode.W)) input += 1f;
            if (Input.GetKey(KeyCode.S)) input -= 1f;
        }
        else
        {
            if (Input.GetKey(KeyCode.D)) input += 1f;
            if (Input.GetKey(KeyCode.A)) input -= 1f;
        }
#endif

        return Mathf.Clamp(input, -1f, 1f);
    }

    void AtualizarRotacaoVisual()
    {
        float x = rodarNoEixoX ? -anguloAtual : transform.localEulerAngles.x;
        float y = rodarNoEixoY ? -anguloAtual : transform.localEulerAngles.y;
        float z = rodarNoEixoZ ? -anguloAtual : transform.localEulerAngles.z;

        transform.localRotation = Quaternion.Euler(x, y, z);
    }
}