using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// Funciona com o Input System novo e com o Input antigo.
public static class MenuInput
{
#if ENABLE_INPUT_SYSTEM
    static Keyboard K => Keyboard.current;
    public static bool Up      => K != null && (K.upArrowKey.wasPressedThisFrame || K.wKey.wasPressedThisFrame);
    public static bool Down    => K != null && (K.downArrowKey.wasPressedThisFrame || K.sKey.wasPressedThisFrame);
    public static bool Confirm => K != null && (K.enterKey.wasPressedThisFrame || K.numpadEnterKey.wasPressedThisFrame);
    public static bool Pause   => K != null && K.qKey.wasPressedThisFrame;
#else
    public static bool Up      => Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W);
    public static bool Down    => Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S);
    public static bool Confirm => Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
    public static bool Pause   => Input.GetKeyDown(KeyCode.Q);
#endif
}