using UnityEngine;

/// <summary>Builds the store set (backdrop, counter, staff, POS) and starts the day. Week 1 prototype scene.</summary>
public class StoreBootstrap : MonoBehaviour
{
    Transform env;

    void Awake()
    {
        var cam = Camera.main;
        if (cam != null) cam.backgroundColor = Palette.Wall;

        env = new GameObject("Environment").transform;
        env.SetParent(transform, false);

        BuildBackdrop();
        var pay = BuildCounter();
        BuildStaff();

        var store = gameObject.AddComponent<StoreManager>();
        store.Pay = pay;
        gameObject.AddComponent<ClickInput>();
        gameObject.AddComponent<Hud>();
    }

    void Block(string name, float x, float y, float w, float h, Color color, int order)
    {
        SpriteFactory.Add(env, name, SpriteFactory.Square, color, new Vector2(x, y), new Vector2(w, h), order);
    }

    void BuildBackdrop()
    {
        Block("Wall", 0f, 2f, 22f, 7f, Palette.Wall, 0);
        Block("Floor", 0f, -3.25f, 22f, 3.5f, Palette.Floor, 0);
        Block("Baseboard", 0f, -1.5f, 22f, 0.18f, Palette.Shadow, 1);

        // Window: the light story (dark night outside, bright store inside)
        Block("WindowFrame", -3.5f, 2.2f, 5.0f, 2.7f, Palette.Shadow, 2);
        Block("Window", -3.5f, 2.2f, 4.7f, 2.4f, Palette.Sky, 3);
        Block("WindowBar", -3.5f, 2.2f, 0.12f, 2.4f, Palette.Shadow, 4);
        SpriteFactory.Add(env, "Moon", SpriteFactory.Circle, Palette.Accent, new Vector2(-2.2f, 2.9f), new Vector2(0.5f, 0.5f), 4);

        // Back shelf with products
        Color[] products = { Palette.Props, Palette.ShirtB, Palette.Accent, Palette.ShirtC };
        float[] rows = { 1.4f, 2.7f };
        foreach (float row in rows)
        {
            Block("ShelfBoard", 5.6f, row, 5.2f, 0.14f, Palette.Counter, 2);
            for (int i = 0; i < 8; i++)
            {
                float h = 0.5f + 0.15f * (i % 3);
                Block("Product", 3.4f + i * 0.6f, row + 0.07f + h * 0.5f, 0.45f, h, products[i % products.Length], 3);
            }
        }
    }

    PayButton BuildCounter()
    {
        Block("CounterBody", 3f, -1.6f, 7.2f, 1.9f, Palette.Counter, 50);
        Block("CounterTop", 3f, -0.65f, 7.2f, 0.22f, Palette.CounterTop, 51);
        Block("CounterEdge", 3f, -0.78f, 7.2f, 0.05f, Palette.Shadow, 52);
        return PayButton.Create(env, new Vector3(4.2f, -0.2f, 0f));
    }

    void BuildStaff()
    {
        var staff = new GameObject("Staff").transform;
        staff.SetParent(env, false);
        staff.position = new Vector3(5.4f, -2.0f, 0f);
        var body = CharacterBuilder.Build(staff, Palette.Staff, Palette.Skin, true, 20);
        body.gameObject.AddComponent<Wobble>();
    }
}
