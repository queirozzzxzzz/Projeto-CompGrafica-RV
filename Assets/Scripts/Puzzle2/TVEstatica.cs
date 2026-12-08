using UnityEngine;

// Chiado de TV (chuvisco) em loop, com volume que aumenta conforme o player chega perto.
//
// Como usar: coloque este script no objeto da TV.
// Se deixar 'staticClip' vazio, carrega Resources/SFX/choviscotv.
[DisallowMultipleComponent]
public class TVEstatica : MonoBehaviour
{
    [SerializeField] private AudioClip staticClip;
    [Range(0f, 1f)] [SerializeField] private float maxVolume = 1f;
    [Tooltip("Até essa distância o volume é o máximo.")]
    [SerializeField] private float minDistance = 0.8f;
    [Tooltip("A partir dessa distância não se ouve mais nada.")]
    [SerializeField] private float maxDistance = 8f;

    private AudioSource audioSource;

    private void Awake()
    {
        if (staticClip == null) staticClip = Resources.Load<AudioClip>("SFX/choviscotv");
        if (staticClip == null)
        {
            Debug.LogWarning("[TVEstatica] Áudio não encontrado (Assets/Resources/SFX/choviscotv).");
            return;
        }

        audioSource = GetComponent<AudioSource>();
        if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();

        audioSource.clip = staticClip;
        audioSource.loop = true;
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 1f;                     // som 3D: depende da distância
        audioSource.rolloffMode = AudioRolloffMode.Linear; // sobe de forma gradual ao chegar perto
        audioSource.dopplerLevel = 0f;
        ApplyAudioSettings();
        audioSource.Play();
    }

    private void ApplyAudioSettings()
    {
        if (audioSource == null) return;
        audioSource.volume = maxVolume;
        audioSource.minDistance = minDistance;
        audioSource.maxDistance = Mathf.Max(maxDistance, minDistance + 0.1f);
    }

    private void OnValidate()
    {
        ApplyAudioSettings(); // ajustar no Inspector com o jogo rodando já reflete na hora
    }

    // Mostra no Editor (objeto selecionado) até onde o som alcança.
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, minDistance);
        Gizmos.color = new Color(1f, 0.5f, 0f);
        Gizmos.DrawWireSphere(transform.position, maxDistance);
    }
}
