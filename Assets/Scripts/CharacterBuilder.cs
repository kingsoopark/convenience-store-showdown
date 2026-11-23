using UnityEngine;

/// <summary>Builds a simple outlined cartoon character from primitives. Feet at the parent origin.</summary>
public static class CharacterBuilder
{
    public static Transform Build(Transform parent, Color shirt, Color skin, bool isStaff, int order)
    {
        var root = new GameObject("Body").transform;
        root.SetParent(parent, false);

        var groundShadow = new Color(Palette.Shadow.r, Palette.Shadow.g, Palette.Shadow.b, 0.25f);
        SpriteFactory.Add(root, "GroundShadow", SpriteFactory.Circle, groundShadow, Vector2.zero, new Vector2(1.7f, 0.35f), order - 1);

        SpriteFactory.Add(root, "BodyOutline", SpriteFactory.Circle, Palette.Shadow, new Vector2(0f, 1.0f), new Vector2(1.34f, 1.78f), order);
        SpriteFactory.Add(root, "BodyFill", SpriteFactory.Circle, shirt, new Vector2(0f, 1.0f), new Vector2(1.2f, 1.64f), order + 1);

        SpriteFactory.Add(root, "HeadOutline", SpriteFactory.Circle, Palette.Shadow, new Vector2(0f, 2.25f), new Vector2(1.12f, 1.05f), order + 2);
        SpriteFactory.Add(root, "HeadFill", SpriteFactory.Circle, skin, new Vector2(0f, 2.25f), new Vector2(1.0f, 0.93f), order + 3);

        SpriteFactory.Add(root, "EyeL", SpriteFactory.Circle, Palette.Shadow, new Vector2(-0.2f, 2.3f), new Vector2(0.12f, 0.16f), order + 4);
        SpriteFactory.Add(root, "EyeR", SpriteFactory.Circle, Palette.Shadow, new Vector2(0.2f, 2.3f), new Vector2(0.12f, 0.16f), order + 4);
        SpriteFactory.Add(root, "Mouth", SpriteFactory.Square, Palette.Shadow, new Vector2(0f, 2.02f), new Vector2(0.26f, 0.05f), order + 4);

        if (isStaff)
        {
            SpriteFactory.Add(root, "CapBrim", SpriteFactory.Square, Palette.Staff, new Vector2(0f, 2.62f), new Vector2(1.1f, 0.14f), order + 5);
            SpriteFactory.Add(root, "Cap", SpriteFactory.Circle, Palette.Staff, new Vector2(0f, 2.68f), new Vector2(0.95f, 0.5f), order + 4);
        }

        return root;
    }
}
