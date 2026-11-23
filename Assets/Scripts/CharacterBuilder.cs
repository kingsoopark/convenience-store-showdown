using UnityEngine;

/// <summary>
/// Builds a stylized primitive person. Local +Z is the front, feet at the origin, ~1.9 m tall.
/// Rotate the root 180 degrees on Y to face the first-person camera.
/// </summary>
public static class CharacterBuilder
{
    public static Transform Build(Transform parent, Color shirt, Color skin)
    {
        var root = new GameObject("Body").transform;
        root.SetParent(parent, false);

        // Legs (tapered, slightly splayed)
        Prim.Make(PrimitiveType.Capsule, root, "LegL", Palette.Counter, new Vector3(-0.15f, 0.32f, 0f), new Vector3(0.2f, 0.32f, 0.2f));
        Prim.Make(PrimitiveType.Capsule, root, "LegR", Palette.Counter, new Vector3(0.15f, 0.32f, 0f), new Vector3(0.2f, 0.32f, 0.2f));

        // Torso (egg)
        Prim.Make(PrimitiveType.Capsule, root, "Torso", shirt, new Vector3(0f, 1.0f, 0f), new Vector3(0.64f, 0.46f, 0.42f));

        // Arms and hands
        var armL = Prim.Make(PrimitiveType.Capsule, root, "ArmL", shirt, new Vector3(-0.42f, 1.05f, 0f), new Vector3(0.14f, 0.34f, 0.14f));
        armL.transform.localRotation = Quaternion.Euler(0f, 0f, -8f);
        var armR = Prim.Make(PrimitiveType.Capsule, root, "ArmR", shirt, new Vector3(0.42f, 1.05f, 0f), new Vector3(0.14f, 0.34f, 0.14f));
        armR.transform.localRotation = Quaternion.Euler(0f, 0f, 8f);
        Prim.Make(PrimitiveType.Sphere, root, "HandL", skin, new Vector3(-0.46f, 0.68f, 0f), Vector3.one * 0.13f);
        Prim.Make(PrimitiveType.Sphere, root, "HandR", skin, new Vector3(0.46f, 0.68f, 0f), Vector3.one * 0.13f);

        // Head and face
        Prim.Make(PrimitiveType.Sphere, root, "Head", skin, new Vector3(0f, 1.72f, 0f), new Vector3(0.54f, 0.5f, 0.5f));
        Prim.Make(PrimitiveType.Sphere, root, "EyeL", Palette.Shadow, new Vector3(-0.1f, 1.76f, 0.23f), new Vector3(0.07f, 0.09f, 0.05f));
        Prim.Make(PrimitiveType.Sphere, root, "EyeR", Palette.Shadow, new Vector3(0.1f, 1.76f, 0.23f), new Vector3(0.07f, 0.09f, 0.05f));
        Prim.Make(PrimitiveType.Cube, root, "Mouth", Palette.Shadow, new Vector3(0f, 1.62f, 0.245f), new Vector3(0.14f, 0.03f, 0.02f));

        return root;
    }
}
