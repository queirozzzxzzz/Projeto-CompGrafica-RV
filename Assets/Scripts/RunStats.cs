using UnityEngine;

// Estatísticas da partida mostradas na tela de conclusão.
// No seu script do sonar, chame RunStats.AddSonarPulse(); a cada pulso.
public static class RunStats
{
    public static int SonarPulses { get; private set; }

    public static void AddSonarPulse() => SonarPulses++;
    public static void Reset() => SonarPulses = 0;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Init() => SonarPulses = 0;
}