using System;
using System.Collections.Generic;
using UnityEngine;

// Sistema simples de flags do jogo: nomes de texto que ficam "ligados" quando
// algo acontece (ex.: pegar um item importante). Qualquer script pode ligar uma
// flag com GameFlags.Set("nome") e consultar com GameFlags.Has("nome").
//
// É uma classe estática, então as flags sobrevivem às trocas de cena sem
// precisar de nenhum objeto na Bootstrap.
public static class GameFlags
{
    private static readonly HashSet<string> flags = new HashSet<string>();

    public static event Action<string> OnFlagSet;

    public static bool Has(string flag)
    {
        return !string.IsNullOrEmpty(flag) && flags.Contains(flag);
    }

    public static void Set(string flag)
    {
        if (string.IsNullOrEmpty(flag)) return;

        if (flags.Add(flag))
        {
            Debug.Log($"[GameFlags] Flag ativada: {flag}");
            OnFlagSet?.Invoke(flag);
        }
    }

    // Garante que cada Play no Editor comece sem flags ligadas.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetOnPlay()
    {
        flags.Clear();
        OnFlagSet = null;
    }
}