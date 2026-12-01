using UnityEngine;

/// <summary>
/// Som de fundo do ambiente, em loop. Não precisa colocar em cena:
/// é criado sozinho ao iniciar o jogo, persiste entre cenas e carrega
/// Assets/Resources/SFX/som_ambiente.
/// Para mudar o volume por código: SomAmbiente.SetVolume(0.5f);
/// </summary>
public class SomAmbiente : MonoBehaviour
{
    private const float VolumePadrao = 1f; // o áudio original já é baixo

    private static AudioSource source;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Criar()
    {
        if (source != null) return;

        AudioClip clip = Resources.Load<AudioClip>("SFX/som_ambiente");
        if (clip == null)
        {
            Debug.LogWarning("[SomAmbiente] Áudio não encontrado (Assets/Resources/SFX/som_ambiente).");
            return;
        }

        var go = new GameObject("SomAmbiente");
        DontDestroyOnLoad(go);

        source = go.AddComponent<AudioSource>();
        source.clip = clip;
        source.loop = true;
        source.spatialBlend = 0f; // 2D: toca igual em qualquer lugar
        source.volume = VolumePadrao;
        source.Play();
    }

    public static void SetVolume(float volume)
    {
        if (source != null) source.volume = Mathf.Clamp01(volume);
    }
}
