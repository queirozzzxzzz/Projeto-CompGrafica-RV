using System;

public static class TutorialEvents
{
    public static event Action SonarUnlocked;
    public static event Action SonarUsed;
    public static event Action ItemCollected;
    public static event Action InventoryOpened;

    public static void RaiseSonarUnlocked()   => SonarUnlocked?.Invoke();
    public static void RaiseSonarUsed()       => SonarUsed?.Invoke();
    public static void RaiseItemCollected()   => ItemCollected?.Invoke();
    public static void RaiseInventoryOpened() => InventoryOpened?.Invoke();
}