using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Builds the first-person store set (camera, room, counter, lights, POS) and starts the day.</summary>
public class StoreBootstrap : MonoBehaviour
{
    Transform env;

    void Awake()
    {
        SetupCameraAndLight();

        env = new GameObject("Environment").transform;
        env.SetParent(transform, false);

        BuildRoom();
        var pay = BuildCounter();
        BuildBackShelf();

        BuildDecor();

        Sfx.StartAmbient();
        Music.Ensure();
        Music.Set(Music.Track.Store);
        gameObject.AddComponent<ResultsScreen>();
        gameObject.AddComponent<EndingScreen>();
        gameObject.AddComponent<MentalGauge>();
        gameObject.AddComponent<ExplosionController>();
        ViewController.AllowTurn = false; // brawl mode: no chores, so no turning around
        gameObject.AddComponent<ViewController>();
        var store = gameObject.AddComponent<StoreManager>();
        store.Pay = pay;
        gameObject.AddComponent<ClickInput>();
        gameObject.AddComponent<Hud>();
        gameObject.AddComponent<MenuScreen>();   // the title screen and the pause menu (drawn on top of everything)
    }

    void SetupCameraAndLight()
    {
        // First-person: the camera is the clerk's eyes behind the counter.
        var cam = Camera.main;
        if (cam != null)
        {
            cam.transform.position = new Vector3(0f, 1.6f, 0f);
            cam.transform.rotation = Quaternion.Euler(9f, 0f, 0f);
            cam.fieldOfView = 60f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Palette.Sky;
        }

        // Flat fluorescent mood: bright even ambient, one soft key from above.
        RenderSettings.skybox = null;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = Color.Lerp(Palette.Wall, Color.white, 0.2f) * 0.85f;

        var lights = FindObjectsByType<Light>(FindObjectsSortMode.None);
        foreach (var l in lights)
        {
            if (l.type != LightType.Directional) continue;
            l.color = Color.white;
            l.intensity = 0.7f;
            l.shadows = LightShadows.Soft;
            l.transform.rotation = Quaternion.Euler(55f, -25f, 0f);
        }
    }

    GameObject Box(string name, Color color, Vector3 pos, Vector3 scale)
    {
        return Prim.Make(PrimitiveType.Cube, env, name, color, pos, scale);
    }

    void BuildRoom()
    {
        Box("Floor", Palette.Floor, new Vector3(0f, -0.1f, 3f), new Vector3(24f, 0.2f, 14f));
        Box("BackWall", Palette.Wall, new Vector3(0f, 2.5f, 7.2f), new Vector3(24f, 5f, 0.2f));
        Box("Baseboard", Palette.Shadow, new Vector3(0f, 0.08f, 7.05f), new Vector3(24f, 0.16f, 0.1f));

        // Window: the light story (dark night outside, bright store inside)
        Box("WindowFrame", Palette.Shadow, new Vector3(-5.2f, 2.5f, 7.05f), new Vector3(2.7f, 1.8f, 0.08f));
        Box("Window", Palette.Sky, new Vector3(-5.2f, 2.5f, 7.0f), new Vector3(2.5f, 1.6f, 0.06f));
        Box("WindowBar", Palette.Shadow, new Vector3(-5.2f, 2.5f, 6.95f), new Vector3(0.08f, 1.6f, 0.05f));
        Prim.Make(PrimitiveType.Sphere, env, "Moon", Palette.Accent, new Vector3(-4.5f, 2.9f, 6.9f), Vector3.one * 0.35f);

        // Back shelves with products
        Color[] products = { Palette.Props, Palette.ShirtB, Palette.Accent, Palette.ShirtC };
        float[] xs = { -2.2f, 2.2f };
        float[] boards = { 0.8f, 1.5f, 2.2f };
        foreach (float x in xs)
        {
            Box("ShelfBack", Palette.Counter, new Vector3(x, 1.4f, 7.0f), new Vector3(3.2f, 2.8f, 0.1f));
            foreach (float y in boards)
            {
                Box("ShelfBoard", Palette.CounterTop, new Vector3(x, y, 6.85f), new Vector3(3.2f, 0.07f, 0.4f));
                for (int i = 0; i < 7; i++)
                {
                    float h = 0.28f + 0.07f * (i % 3);
                    var product = Box("Product", products[(i + (int)(y * 3f)) % products.Length],
                        new Vector3(x - 1.35f + i * 0.45f, y + 0.035f + h * 0.5f, 6.85f), new Vector3(0.3f, h, 0.28f));
                    product.AddComponent<ShelfProduct>(); // a drunk customer can knock these off
                }
            }
        }

        // Ceiling fluorescent strip and its light
        Box("LightStrip", Color.white, new Vector3(0f, 3.9f, 3f), new Vector3(2.6f, 0.06f, 0.3f));
        var lightGo = new GameObject("CeilingLight");
        lightGo.transform.SetParent(env, false);
        lightGo.transform.position = new Vector3(0f, 3.6f, 3f);
        var light = lightGo.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = Color.white;
        light.intensity = 3f;
        light.range = 10f;
        light.shadows = LightShadows.None;
    }

    // The clerk's own back shelf: turn around (Space) to restock it.
    void BuildBackShelf()
    {
        Box("RearWall", Palette.Wall, new Vector3(0f, 2.5f, -3.1f), new Vector3(24f, 5f, 0.2f));
        Box("RearBaseboard", Palette.Shadow, new Vector3(0f, 0.08f, -2.95f), new Vector3(24f, 0.16f, 0.1f));
        Box("RearShelfBack", Palette.Counter, new Vector3(-0.2f, 1.4f, -2.6f), new Vector3(3.0f, 2.4f, 0.1f));

        Color[] products = { Palette.Props, Palette.ShirtB, Palette.Accent, Palette.ShirtC };
        float[] boards = { 0.85f, 1.3f, 1.75f };
        for (int b = 0; b < boards.Length; b++)
        {
            float y = boards[b];
            Box("RearBoard", Palette.CounterTop, new Vector3(-0.2f, y, -2.4f), new Vector3(3.0f, 0.07f, 0.45f));
            if (b == 1) continue; // the middle board is the one the clerk restocks

            for (int i = 0; i < 6; i++)
            {
                float h = 0.28f + 0.07f * (i % 3);
                Box("RearProduct", products[(i + b) % products.Length],
                    new Vector3(-1.4f + i * 0.5f, y + 0.035f + h * 0.5f, -2.4f), new Vector3(0.3f, h, 0.28f));
            }
        }

        float[] slotX = { -0.8f, -0.2f, 0.4f };
        foreach (float x in slotX)
        {
            ShelfSlot.Create(env, new Vector3(x, 1.335f, -2.4f));
        }

        Box("Crate", Palette.Shelf, new Vector3(0.85f, 0.5f, -1.5f), new Vector3(1.1f, 1.0f, 0.6f));
        Box("CrateBand", Palette.Shadow, new Vector3(0.85f, 0.62f, -1.5f), new Vector3(1.12f, 0.08f, 0.62f));

        var lightGo = new GameObject("RearLight");
        lightGo.transform.SetParent(env, false);
        lightGo.transform.position = new Vector3(0f, 3.4f, -1.5f);
        var light = lightGo.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = Color.white;
        light.intensity = 2.5f;
        light.range = 8f;
        light.shadows = LightShadows.None;
    }

    // Things bought in the coin shop: a neon sign, a plant and a lucky cat.
    void BuildDecor()
    {
        Progress.EnsureLoaded();

        if (Progress.Owns(Progress.Item.Neon))
        {
            Box("NeonFrame", Palette.Shadow, new Vector3(0f, 3.55f, 7.08f), new Vector3(3.6f, 0.85f, 0.06f));
            Box("NeonGlow", Palette.Props, new Vector3(0f, 3.55f, 7.03f), new Vector3(3.45f, 0.7f, 0.04f));
            var textGo = new GameObject("NeonText");
            textGo.transform.SetParent(env, false);
            textGo.transform.position = new Vector3(0f, 3.55f, 6.97f);
            var tmp = textGo.AddComponent<TMPro.TextMeshPro>();
            tmp.text = "24시 참교육";
            tmp.fontSize = 4.2f;
            tmp.fontStyle = TMPro.FontStyles.Bold;
            tmp.alignment = TMPro.TextAlignmentOptions.Center;
            tmp.color = Palette.Wall;
            tmp.rectTransform.sizeDelta = new Vector2(3.4f, 0.7f);
            var glow = new GameObject("NeonLight");
            glow.transform.SetParent(env, false);
            glow.transform.position = new Vector3(0f, 3.3f, 6.2f);
            var l = glow.AddComponent<Light>();
            l.type = LightType.Point; l.color = Palette.Props; l.intensity = 1.6f; l.range = 5f; l.shadows = LightShadows.None;
        }

        if (Progress.Owns(Progress.Item.Plant))
        {
            Prim.Make(PrimitiveType.Cylinder, env, "PlantPot", Palette.Props, new Vector3(3.05f, 1.17f, 1.7f), new Vector3(0.32f, 0.1f, 0.32f));
            Prim.Make(PrimitiveType.Sphere, env, "PlantLeaf", Palette.Staff, new Vector3(3.05f, 1.45f, 1.7f), new Vector3(0.5f, 0.42f, 0.5f));
            Prim.Make(PrimitiveType.Sphere, env, "PlantLeaf", Palette.Staff, new Vector3(2.9f, 1.62f, 1.66f), new Vector3(0.3f, 0.3f, 0.3f));
            Prim.Make(PrimitiveType.Sphere, env, "PlantLeaf", Palette.Staff, new Vector3(3.2f, 1.58f, 1.74f), new Vector3(0.28f, 0.28f, 0.28f));
        }

        if (Progress.Owns(Progress.Item.Cat))
        {
            Vector3 p = new Vector3(-0.9f, 1.07f, 1.7f);
            Prim.Make(PrimitiveType.Sphere, env, "CatBody", Palette.Wall, p + new Vector3(0f, 0.16f, 0f), new Vector3(0.3f, 0.32f, 0.26f));
            Prim.Make(PrimitiveType.Sphere, env, "CatHead", Palette.Wall, p + new Vector3(0f, 0.4f, -0.02f), new Vector3(0.26f, 0.22f, 0.22f));
            var earL = Box("CatEarL", Palette.Wall, p + new Vector3(-0.09f, 0.54f, -0.02f), new Vector3(0.07f, 0.1f, 0.05f));
            earL.transform.localRotation = Quaternion.Euler(0f, 0f, 12f);
            var earR = Box("CatEarR", Palette.Wall, p + new Vector3(0.09f, 0.54f, -0.02f), new Vector3(0.07f, 0.1f, 0.05f));
            earR.transform.localRotation = Quaternion.Euler(0f, 0f, -12f);
            Prim.Make(PrimitiveType.Sphere, env, "CatEyeL", Palette.Shadow, p + new Vector3(-0.055f, 0.42f, -0.12f), new Vector3(0.035f, 0.035f, 0.02f));
            Prim.Make(PrimitiveType.Sphere, env, "CatEyeR", Palette.Shadow, p + new Vector3(0.055f, 0.42f, -0.12f), new Vector3(0.035f, 0.035f, 0.02f));
            Prim.Make(PrimitiveType.Sphere, env, "CatBell", Palette.Accent, p + new Vector3(0f, 0.27f, -0.12f), Vector3.one * 0.07f);
            Prim.Make(PrimitiveType.Sphere, env, "CatNose", Palette.Props, p + new Vector3(0f, 0.38f, -0.125f), Vector3.one * 0.03f);

            // the waving paw
            var pivot = new GameObject("CatPaw").transform;
            pivot.SetParent(env, false);
            pivot.position = p + new Vector3(0.16f, 0.24f, -0.05f);
            Prim.Make(PrimitiveType.Capsule, pivot, "Paw", Palette.Wall, new Vector3(0.03f, 0.1f, 0f), new Vector3(0.09f, 0.11f, 0.09f));
            pivot.gameObject.AddComponent<CatWave>();
        }
    }

    PayButton BuildCounter()
    {
        Box("CounterBody", Palette.Counter, new Vector3(0f, 0.5f, 1.45f), new Vector3(8f, 1.0f, 1.3f));
        Box("CounterTop", Palette.CounterTop, new Vector3(0f, 1.03f, 1.45f), new Vector3(8.2f, 0.07f, 1.4f));
        Box("CounterEdge", Palette.Shadow, new Vector3(0f, 1.0f, 0.78f), new Vector3(8.2f, 0.04f, 0.04f));

        // Counter dressing so the foreground isn't a blank slab: gum rack, pen cup, receipt roll, tip jar.
        Box("GumRack", Palette.Accent, new Vector3(-1.75f, 1.17f, 1.85f), new Vector3(0.5f, 0.2f, 0.3f));
        Box("GumRackBase", Palette.Shadow, new Vector3(-1.75f, 1.08f, 1.85f), new Vector3(0.55f, 0.03f, 0.34f));
        Prim.Make(PrimitiveType.Cylinder, env, "PenCup", Palette.Props, new Vector3(-1.45f, 1.16f, 1.9f), new Vector3(0.14f, 0.09f, 0.14f));
        Prim.Make(PrimitiveType.Cylinder, env, "ReceiptRoll", Palette.Wall, new Vector3(1.55f, 1.13f, 1.85f), new Vector3(0.16f, 0.06f, 0.16f));
        Prim.Make(PrimitiveType.Cylinder, env, "TipJar", Palette.ShirtB, new Vector3(1.95f, 1.2f, 1.8f), new Vector3(0.26f, 0.13f, 0.26f));
        Prim.Make(PrimitiveType.Cylinder, env, "TipJarLid", Palette.Shadow, new Vector3(1.95f, 1.34f, 1.8f), new Vector3(0.28f, 0.015f, 0.28f));
        return PayButton.Create(env, new Vector3(1.0f, 1.07f, 1.3f));
    }
}
