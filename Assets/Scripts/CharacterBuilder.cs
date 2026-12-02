using UnityEngine;

/// <summary>
/// Builds a stylized primitive person. Local +Z is the front, feet at the origin, ~1.9 m tall.
/// Rotate the root 180 degrees on Y to face the first-person camera.
/// Each rude type gets a silhouette-level gimmick so you can tell them apart at a glance.
/// </summary>
public static class CharacterBuilder
{
    public static Transform Build(Transform parent, Color shirt, Color skin, CustomerKind kind = CustomerKind.Normal)
    {
        if (kind == CustomerKind.Drunk) skin = Color.Lerp(skin, Palette.Props, 0.5f); // flushed red face
        switch (kind)
        {
            case CustomerKind.Gapjil: shirt = Palette.Shadow; break;    // dark suit
            case CustomerKind.Messy: shirt = Palette.Accent; break;     // yellow tee
            case CustomerKind.Thrower: shirt = Palette.Staff; break;    // cash green
            case CustomerKind.Beggar: shirt = Palette.Shelf; break;     // worn gray rags
            case CustomerKind.Drunk: shirt = Palette.Counter; break;    // rumpled navy shirt
            case CustomerKind.NewBill: shirt = Palette.ShirtB; break;   // crisp sky-blue dress shirt
            case CustomerKind.King: shirt = Palette.Accent; break;      // a gold suit
        }

        var root = new GameObject("Body").transform;
        root.SetParent(parent, false);

        bool messy = kind == CustomerKind.Messy;

        // Legs (tapered, slightly splayed)
        Prim.Make(PrimitiveType.Capsule, root, "LegL", Palette.Counter, new Vector3(-0.15f, 0.32f, 0f), new Vector3(0.2f, 0.32f, 0.2f));
        Prim.Make(PrimitiveType.Capsule, root, "LegR", Palette.Counter, new Vector3(0.15f, 0.32f, 0f), new Vector3(0.2f, 0.32f, 0.2f));

        // Torso (egg) - the messy eater is rounder
        Prim.Make(PrimitiveType.Capsule, root, "Torso", shirt, new Vector3(0f, 1.0f, 0f),
            new Vector3(messy ? 0.82f : 0.64f, 0.46f, messy ? 0.5f : 0.42f));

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
        Prim.Make(PrimitiveType.Cube, root, "Mouth", Palette.Shadow, new Vector3(0f, 1.62f, 0.245f),
            messy ? new Vector3(0.2f, 0.07f, 0.02f) : new Vector3(0.14f, 0.03f, 0.02f));

        switch (kind)
        {
            case CustomerKind.Gapjil:
                AddGapjil(root);
                break;
            case CustomerKind.Messy:
                AddMessy(root);
                break;
            case CustomerKind.Thrower:
                AddThrower(root);
                break;
            case CustomerKind.Beggar:
                AddBeggar(root);
                break;
            case CustomerKind.Drunk:
                AddDrunk(root, skin);
                break;
            case CustomerKind.NewBill:
                AddNewBill(root);
                break;
            case CustomerKind.King:
                AddKing(root);
                root.localScale = Vector3.one * 1.18f;   // bigger than everyone else
                break;
        }

        return root;
    }

    // The Grand Master of Rude Customers: a crown, a red cape, a scowl and a gold suit
    static void AddKing(Transform root)
    {
        Prim.Make(PrimitiveType.Cylinder, root, "CrownBase", Palette.Accent, new Vector3(0f, 2.0f, 0f), new Vector3(0.42f, 0.07f, 0.42f));
        for (int i = 0; i < 5; i++)
        {
            float a = i * 72f * Mathf.Deg2Rad;
            Prim.Make(PrimitiveType.Cube, root, "CrownSpike", Palette.Accent,
                new Vector3(Mathf.Sin(a) * 0.19f, 2.14f, Mathf.Cos(a) * 0.19f), new Vector3(0.07f, 0.18f, 0.07f));
        }
        Prim.Make(PrimitiveType.Sphere, root, "CrownJewel", Palette.Props, new Vector3(0f, 2.05f, 0.21f), Vector3.one * 0.07f);
        Prim.Make(PrimitiveType.Cube, root, "Cape", Palette.Props, new Vector3(0f, 0.95f, -0.3f), new Vector3(0.95f, 1.25f, 0.05f));
        Prim.Make(PrimitiveType.Cube, root, "CapeCollar", Palette.Wall, new Vector3(0f, 1.55f, -0.2f), new Vector3(0.7f, 0.12f, 0.12f));
        Prim.Make(PrimitiveType.Cube, root, "Sash", Palette.Props, new Vector3(0f, 1.05f, 0.22f), new Vector3(0.5f, 0.1f, 0.03f));
        var browL = Prim.Make(PrimitiveType.Cube, root, "BrowL", Palette.Shadow, new Vector3(-0.1f, 1.86f, 0.235f), new Vector3(0.18f, 0.045f, 0.03f));
        browL.transform.localRotation = Quaternion.Euler(0f, 0f, -28f);
        var browR = Prim.Make(PrimitiveType.Cube, root, "BrowR", Palette.Shadow, new Vector3(0.1f, 1.86f, 0.235f), new Vector3(0.18f, 0.045f, 0.03f));
        browR.transform.localRotation = Quaternion.Euler(0f, 0f, 28f);
    }

    /// <summary>The clerk as an imagined fighter: green cap with a red headband tail, apron, and a determined glare.</summary>
    public static Transform BuildClerk(Transform parent)
    {
        var root = Build(parent, Palette.Staff, Palette.Skin, CustomerKind.Normal);

        Prim.Make(PrimitiveType.Sphere, root, "Cap", Palette.Staff, new Vector3(0f, 1.93f, -0.02f), new Vector3(0.58f, 0.32f, 0.54f));
        Prim.Make(PrimitiveType.Cube, root, "CapBrim", Palette.Staff, new Vector3(0f, 1.85f, 0.27f), new Vector3(0.48f, 0.04f, 0.26f));
        Prim.Make(PrimitiveType.Cube, root, "Headband", Palette.Props, new Vector3(0f, 1.88f, 0f), new Vector3(0.57f, 0.05f, 0.5f));
        var tailA = Prim.Make(PrimitiveType.Cube, root, "BandTailA", Palette.Props, new Vector3(0.05f, 1.84f, -0.38f), new Vector3(0.05f, 0.04f, 0.3f));
        tailA.transform.localRotation = Quaternion.Euler(20f, 0f, 0f);
        var tailB = Prim.Make(PrimitiveType.Cube, root, "BandTailB", Palette.Props, new Vector3(-0.05f, 1.8f, -0.4f), new Vector3(0.05f, 0.04f, 0.3f));
        tailB.transform.localRotation = Quaternion.Euler(35f, 0f, 0f);

        Prim.Make(PrimitiveType.Cube, root, "Apron", Palette.Wall, new Vector3(0f, 0.95f, 0.21f), new Vector3(0.45f, 0.7f, 0.03f));
        Prim.Make(PrimitiveType.Cube, root, "NameTag", Palette.Accent, new Vector3(-0.17f, 1.2f, 0.23f), new Vector3(0.12f, 0.07f, 0.01f));

        // Fierce brows (inner ends low)
        var browL = Prim.Make(PrimitiveType.Cube, root, "BrowL", Palette.Shadow, new Vector3(-0.1f, 1.86f, 0.235f), new Vector3(0.17f, 0.035f, 0.03f));
        browL.transform.localRotation = Quaternion.Euler(0f, 0f, -22f);
        var browR = Prim.Make(PrimitiveType.Cube, root, "BrowR", Palette.Shadow, new Vector3(0.1f, 1.86f, 0.235f), new Vector3(0.17f, 0.035f, 0.03f));
        browR.transform.localRotation = Quaternion.Euler(0f, 0f, 22f);
        return root;
    }

    // Yellow tie and angry brows (inner ends low)
    static void AddGapjil(Transform root)
    {
        Prim.Make(PrimitiveType.Cube, root, "Tie", Palette.Accent, new Vector3(0f, 1.2f, 0.2f), new Vector3(0.12f, 0.42f, 0.05f));
        var browL = Prim.Make(PrimitiveType.Cube, root, "BrowL", Palette.Shadow, new Vector3(-0.1f, 1.86f, 0.235f), new Vector3(0.17f, 0.035f, 0.03f));
        browL.transform.localRotation = Quaternion.Euler(0f, 0f, -22f);
        var browR = Prim.Make(PrimitiveType.Cube, root, "BrowR", Palette.Shadow, new Vector3(0.1f, 1.86f, 0.235f), new Vector3(0.17f, 0.035f, 0.03f));
        browR.transform.localRotation = Quaternion.Euler(0f, 0f, 22f);
    }

    // Sauce stains on the shirt, a burger in hand, crumbs on the face
    static void AddMessy(Transform root)
    {
        Prim.Make(PrimitiveType.Sphere, root, "Stain1", Palette.Props, new Vector3(-0.17f, 1.1f, 0.26f), new Vector3(0.1f, 0.1f, 0.03f));
        Prim.Make(PrimitiveType.Sphere, root, "Stain2", Palette.Props, new Vector3(0.12f, 0.88f, 0.27f), new Vector3(0.13f, 0.09f, 0.03f));
        Prim.Make(PrimitiveType.Sphere, root, "Stain3", Palette.Props, new Vector3(0.24f, 1.25f, 0.23f), new Vector3(0.08f, 0.08f, 0.03f));

        // Burger held out front
        Prim.Make(PrimitiveType.Sphere, root, "BunBottom", Palette.SkinB, new Vector3(0.46f, 0.82f, 0.24f), new Vector3(0.22f, 0.07f, 0.22f));
        Prim.Make(PrimitiveType.Cylinder, root, "Patty", Palette.Shadow, new Vector3(0.46f, 0.88f, 0.24f), new Vector3(0.21f, 0.025f, 0.21f));
        Prim.Make(PrimitiveType.Cylinder, root, "Lettuce", Palette.Staff, new Vector3(0.46f, 0.915f, 0.24f), new Vector3(0.23f, 0.012f, 0.23f));
        Prim.Make(PrimitiveType.Sphere, root, "BunTop", Palette.SkinB, new Vector3(0.46f, 0.98f, 0.24f), new Vector3(0.22f, 0.1f, 0.22f));

        Prim.Make(PrimitiveType.Cube, root, "Crumb1", Palette.SkinB, new Vector3(-0.07f, 1.57f, 0.245f), Vector3.one * 0.03f);
        Prim.Make(PrimitiveType.Cube, root, "Crumb2", Palette.SkinB, new Vector3(0.09f, 1.54f, 0.25f), Vector3.one * 0.03f);
        Prim.Make(PrimitiveType.Cube, root, "Crumb3", Palette.Props, new Vector3(0.0f, 1.5f, 0.255f), Vector3.one * 0.035f);
    }

    // Slicked side-part hair, a pencil mustache, a bow tie, one skeptical brow, and a crisp note held up to the light
    static void AddNewBill(Transform root)
    {
        Prim.Make(PrimitiveType.Sphere, root, "Hair", Palette.Shadow, new Vector3(-0.03f, 1.93f, -0.03f), new Vector3(0.56f, 0.3f, 0.52f));
        Prim.Make(PrimitiveType.Cube, root, "Part", Palette.Wall, new Vector3(0.12f, 2.0f, 0.1f), new Vector3(0.02f, 0.14f, 0.02f));
        Prim.Make(PrimitiveType.Cube, root, "Mustache", Palette.Shadow, new Vector3(0f, 1.655f, 0.25f), new Vector3(0.2f, 0.025f, 0.03f));

        // One brow raised, the other flat (skeptical)
        var browL = Prim.Make(PrimitiveType.Cube, root, "BrowL", Palette.Shadow, new Vector3(-0.1f, 1.875f, 0.235f), new Vector3(0.15f, 0.03f, 0.03f));
        browL.transform.localRotation = Quaternion.Euler(0f, 0f, 16f);
        Prim.Make(PrimitiveType.Cube, root, "BrowR", Palette.Shadow, new Vector3(0.1f, 1.84f, 0.235f), new Vector3(0.15f, 0.03f, 0.03f));

        // Bow tie
        Prim.Make(PrimitiveType.Sphere, root, "BowL", Palette.Props, new Vector3(-0.07f, 1.4f, 0.2f), new Vector3(0.1f, 0.07f, 0.05f));
        Prim.Make(PrimitiveType.Sphere, root, "BowR", Palette.Props, new Vector3(0.07f, 1.4f, 0.2f), new Vector3(0.1f, 0.07f, 0.05f));
        Prim.Make(PrimitiveType.Sphere, root, "BowKnot", Palette.Shadow, new Vector3(0f, 1.4f, 0.215f), Vector3.one * 0.045f);

        // A bright banknote held up in the right hand
        var note = Prim.Make(PrimitiveType.Cube, root, "HeldNote", Palette.Staff, new Vector3(0.46f, 0.95f, 0.22f), new Vector3(0.22f, 0.3f, 0.01f));
        note.transform.localRotation = Quaternion.Euler(0f, 0f, 12f);
        Prim.Make(PrimitiveType.Cube, root, "HeldNoteStrip", Palette.Wall, new Vector3(0.47f, 0.95f, 0.228f), new Vector3(0.03f, 0.28f, 0.006f));
    }

    // Heavy eyelids, a big red nose, a loosened collar and a green bottle
    static void AddDrunk(Transform root, Color faceSkin)
    {
        // Eyelids drooping over the eyes (face-colored)
        Prim.Make(PrimitiveType.Cube, root, "LidL", faceSkin, new Vector3(-0.1f, 1.795f, 0.245f), new Vector3(0.11f, 0.06f, 0.03f));
        Prim.Make(PrimitiveType.Cube, root, "LidR", faceSkin, new Vector3(0.1f, 1.795f, 0.245f), new Vector3(0.11f, 0.06f, 0.03f));
        Prim.Make(PrimitiveType.Sphere, root, "Nose", Palette.Props, new Vector3(0f, 1.7f, 0.27f), Vector3.one * 0.1f);

        // Loosened collar and a crooked tie
        Prim.Make(PrimitiveType.Cube, root, "Collar", Palette.Wall, new Vector3(0f, 1.38f, 0.19f), new Vector3(0.3f, 0.07f, 0.06f));
        var tie = Prim.Make(PrimitiveType.Cube, root, "Tie", Palette.Props, new Vector3(0.05f, 1.2f, 0.215f), new Vector3(0.1f, 0.36f, 0.04f));
        tie.transform.localRotation = Quaternion.Euler(0f, 0f, -14f);

        // Bottle in hand
        Prim.Make(PrimitiveType.Cylinder, root, "Bottle", Palette.Staff, new Vector3(0.46f, 0.9f, 0.2f), new Vector3(0.1f, 0.15f, 0.1f));
        Prim.Make(PrimitiveType.Cylinder, root, "BottleNeck", Palette.Staff, new Vector3(0.46f, 1.1f, 0.2f), new Vector3(0.045f, 0.07f, 0.045f));
        Prim.Make(PrimitiveType.Sphere, root, "BottleCap", Palette.Accent, new Vector3(0.46f, 1.19f, 0.2f), Vector3.one * 0.05f);
        Prim.Make(PrimitiveType.Cube, root, "BottleLabel", Palette.Wall, new Vector3(0.46f, 0.9f, 0.255f), new Vector3(0.09f, 0.1f, 0.012f));
    }

    // Beanie, patched rags, droopy brows, and a tin cup held out front
    static void AddBeggar(Transform root)
    {
        Prim.Make(PrimitiveType.Sphere, root, "Beanie", Palette.Counter, new Vector3(0f, 1.92f, -0.02f), new Vector3(0.58f, 0.34f, 0.54f));
        Prim.Make(PrimitiveType.Sphere, root, "BeaniePom", Palette.Props, new Vector3(0f, 2.1f, -0.02f), Vector3.one * 0.1f);

        // Sad brows: inner ends HIGH (opposite of the angry boss)
        var browL = Prim.Make(PrimitiveType.Cube, root, "BrowL", Palette.Shadow, new Vector3(-0.1f, 1.86f, 0.235f), new Vector3(0.15f, 0.03f, 0.03f));
        browL.transform.localRotation = Quaternion.Euler(0f, 0f, 20f);
        var browR = Prim.Make(PrimitiveType.Cube, root, "BrowR", Palette.Shadow, new Vector3(0.1f, 1.86f, 0.235f), new Vector3(0.15f, 0.03f, 0.03f));
        browR.transform.localRotation = Quaternion.Euler(0f, 0f, -20f);

        // Patches on the rags
        Prim.Make(PrimitiveType.Cube, root, "Patch1", Palette.Props, new Vector3(-0.15f, 1.05f, 0.21f), new Vector3(0.16f, 0.16f, 0.03f));
        Prim.Make(PrimitiveType.Cube, root, "Patch2", Palette.ShirtB, new Vector3(0.14f, 0.85f, 0.21f), new Vector3(0.14f, 0.14f, 0.03f));

        // Tin cup held out, with a couple of coins
        Prim.Make(PrimitiveType.Cylinder, root, "Cup", Palette.Shelf, new Vector3(0.46f, 0.84f, 0.3f), new Vector3(0.2f, 0.09f, 0.2f));
        Prim.Make(PrimitiveType.Cylinder, root, "CupRim", Palette.Shadow, new Vector3(0.46f, 0.935f, 0.3f), new Vector3(0.22f, 0.01f, 0.22f));
        Prim.Make(PrimitiveType.Cylinder, root, "Coin", Palette.Accent, new Vector3(0.44f, 0.94f, 0.3f), new Vector3(0.07f, 0.008f, 0.07f));
    }

    // Shades, a gold chain, and a fat wad of cash
    static void AddThrower(Transform root)
    {
        Prim.Make(PrimitiveType.Cube, root, "Shades", Palette.Shadow, new Vector3(0f, 1.765f, 0.27f), new Vector3(0.38f, 0.09f, 0.06f));
        Vector3[] chain =
        {
            new Vector3(-0.16f, 1.28f, 0.25f), new Vector3(-0.08f, 1.2f, 0.27f), new Vector3(0f, 1.17f, 0.28f),
            new Vector3(0.08f, 1.2f, 0.27f), new Vector3(0.16f, 1.28f, 0.25f)
        };
        for (int i = 0; i < chain.Length; i++)
        {
            Prim.Make(PrimitiveType.Sphere, root, "Chain" + i, Palette.Accent, chain[i], Vector3.one * 0.045f);
        }
        Prim.Make(PrimitiveType.Cylinder, root, "CashRoll", Palette.Staff, new Vector3(-0.46f, 0.82f, 0.2f), new Vector3(0.13f, 0.07f, 0.13f));
        Prim.Make(PrimitiveType.Cylinder, root, "CashBand", Palette.Accent, new Vector3(-0.46f, 0.82f, 0.2f), new Vector3(0.135f, 0.02f, 0.135f));
    }
}
