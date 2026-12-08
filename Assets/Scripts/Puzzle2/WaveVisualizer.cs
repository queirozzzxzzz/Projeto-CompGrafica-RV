using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(LineRenderer))]
public class WaveVisualizer : MonoBehaviour
{
    [Header("Modo da Onda")]
    public bool isTargetWave = false;
    public float fixedFrequency = 7f; // Frequência correta do puzzle
    public float fixedAmplitude = 4f; // Amplitude correta do puzzle

    [Header("Referências (Apenas para o Jogador)")]
    public BotaoRotativo3D knobFrequencia;
    public BotaoRotativo3D knobAmplitude;

    [Header("Configurações da Onda")]
    public int numberOfPoints = 100;
    public float waveWidth = 5f;
    public float baseAmplitude = 10f;
    public float animationSpeed = 5f;

    private LineRenderer lineRenderer;

    void Start()
    {
        lineRenderer = GetComponent<LineRenderer>();
        lineRenderer.positionCount = numberOfPoints;
    }

    void Update()
    {
        // Se for a onda alvo, usa os valores fixos. Se for o jogador, lê os sliders.
        float freq = isTargetWave ? fixedFrequency : knobFrequencia.valorAtual;
        float amp = isTargetWave ? fixedAmplitude : knobAmplitude.valorAtual;

        // A onda alvo não tem tempo (fica parada)
        float time = isTargetWave ? 0f : Time.time * animationSpeed;

        for (int i = 0; i < numberOfPoints; i++)
        {
            float progress = (float)i / (numberOfPoints - 1);
            float x = (progress - 0.5f) * waveWidth;
            float y = Mathf.Sin((progress * freq * Mathf.PI * 2f) + time) * (amp * baseAmplitude * 0.1f);

            // Z = 0 para a onda alvo (fundo), Z = -0.1f para a do jogador (frente)
            float zIndex = isTargetWave ? 0f : -0.1f;
            lineRenderer.SetPosition(i, new Vector3(x, y, zIndex));
        }
    }
}