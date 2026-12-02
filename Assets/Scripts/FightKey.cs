using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>The inputs of the imagined fighting game: four directions and three attack buttons.</summary>
public enum FightKey
{
    Left,
    Right,
    Down,
    Up,
    Punch,   // Z
    Kick,    // X
    Weapon   // C
}

public static class FightInput
{
    /// <summary>Returns true and the key if the player pressed one of the fight keys this frame.</summary>
    public static bool TryGet(out FightKey key)
    {
        key = FightKey.Punch;
        if (MenuScreen.Blocking) return false;   // a menu is open: the fight ignores the keyboard
        var kb = Keyboard.current;
        if (kb == null) return false;

        if (kb.zKey.wasPressedThisFrame) { key = FightKey.Punch; return true; }
        if (kb.xKey.wasPressedThisFrame) { key = FightKey.Kick; return true; }
        if (kb.cKey.wasPressedThisFrame) { key = FightKey.Weapon; return true; }
        if (kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame) { key = FightKey.Left; return true; }
        if (kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame) { key = FightKey.Right; return true; }
        if (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame) { key = FightKey.Down; return true; }
        if (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame) { key = FightKey.Up; return true; }
        return false;
    }

    public static string Caption(FightKey key)
    {
        switch (key)
        {
            case FightKey.Punch: return "펀치";
            case FightKey.Kick: return "킥";
            case FightKey.Weapon: return "무기";
            case FightKey.Up: return "띄우기";
            case FightKey.Down: return "꽂기";
            default: return "";
        }
    }
}
