using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Efeitos sonoros do jogo. Não precisa colocar em cena nem arrastar clips:
/// o objeto "SFX" é criado sozinho ao iniciar o jogo (inclusive pela cena Bootstrap)
/// e carrega os áudios de Assets/Resources/SFX/ pelo nome do arquivo.
/// Uso: SFX.PortaAbrir(transform.position);
/// </summary>
public class SFX : MonoBehaviour
{
    private static SFX instance;

    /// <summary>Volume geral de todos os efeitos (0 a 1).</summary>
    public static float VolumeGeral = 1f;

    private readonly Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Criar()
    {
        if (instance != null) return;

        var go = new GameObject("SFX");
        instance = go.AddComponent<SFX>();
        DontDestroyOnLoad(go);
    }

    // --- Atalhos (nome do arquivo em Resources/SFX, volume) ---
    public static void PortaAbrir(Vector3 pos)  => Tocar("porta", pos);
    public static void PortaFechar(Vector3 pos) => Tocar("porta", pos);
    public static void Botao(Vector3 pos)       => Tocar("botao", pos);
    public static void Alavanca(Vector3 pos)    => Tocar("alavanca", pos);
    public static void Gaveta(Vector3 pos)      => Tocar("gaveta", pos);
    public static void ColetarItem(Vector3 pos) => Tocar("coletar_item", pos);
    public static void Sonar(Vector3 pos)       => Tocar("ativar_sonar", pos);

    private static void Tocar(string nome, Vector3 pos, float volume = 1f)
    {
        if (instance == null) Criar();

        AudioClip clip = instance.Carregar(nome);
        if (clip == null) return;

        AudioSource.PlayClipAtPoint(clip, pos, volume * VolumeGeral);
    }

    private AudioClip Carregar(string nome)
    {
        if (cache.TryGetValue(nome, out AudioClip clip)) return clip;

        clip = Resources.Load<AudioClip>("SFX/" + nome);
        if (clip == null)
            Debug.LogWarning($"[SFX] Áudio não encontrado: Assets/Resources/SFX/{nome}");

        cache[nome] = clip;
        return clip;
    }
}
