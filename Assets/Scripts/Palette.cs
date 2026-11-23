using UnityEngine;

/// <summary>
/// Art bible (single source of every color in the project).
/// Style: flat-shaded cartoon 2D, chunky outlines, round shapes, saturated props in a bright store.
/// Mood: flat fluorescent light inside; dark navy night outside the window.
/// </summary>
public static class Palette
{
    public static readonly Color Floor = Hex("#DCE3E0");
    public static readonly Color Wall = Hex("#F3F1E7");
    public static readonly Color Counter = Hex("#3D5A80");
    public static readonly Color CounterTop = Hex("#5C7FA8");
    public static readonly Color Staff = Hex("#2BB673");
    public static readonly Color Skin = Hex("#FFD9B3");
    public static readonly Color SkinB = Hex("#E8B88A");
    public static readonly Color Props = Hex("#EE6C4D");
    public static readonly Color Shadow = Hex("#2B2D42");
    public static readonly Color Accent = Hex("#FFD23F");
    public static readonly Color Sky = Hex("#1B2A41");
    public static readonly Color Shelf = Hex("#BFC9C5");
    public static readonly Color ShirtB = Hex("#6FA8DC");
    public static readonly Color ShirtC = Hex("#B39DDB");
    public static readonly Color Milk = Hex("#FFF0A6");

    static readonly Color[] Shirts = { Props, ShirtB, ShirtC, Accent };
    static readonly Color[] Skins = { Skin, SkinB };

    public static Color RandomShirt() { return Shirts[Random.Range(0, Shirts.Length)]; }
    public static Color RandomSkin() { return Skins[Random.Range(0, Skins.Length)]; }

    static Color Hex(string hex)
    {
        ColorUtility.TryParseHtmlString(hex, out var c);
        return c;
    }
}
