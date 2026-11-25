using UnityEngine;

/// <summary>A tiny cartoon spark that flies out, falls, shrinks and disappears. Used for hit impacts.</summary>
public class BurstPiece : MonoBehaviour
{
    Vector3 velocity;
    Vector3 spin;
    float life;
    float lifeStart;
    Vector3 startScale;

    public static void Spawn(Vector3 position, Color color, int count, float speed = 4f, float scale = 1f)
    {
        for (int i = 0; i < count; i++)
        {
            float size = Random.Range(0.05f, 0.13f) * scale;
            var go = Prim.Make(PrimitiveType.Cube, null, "Spark", color, position, Vector3.one * size);
            var piece = go.AddComponent<BurstPiece>();
            Vector3 dir = Random.onUnitSphere;
            dir.z = -Mathf.Abs(dir.z) * 0.6f; // mostly toward the clerk so it reads on screen
            piece.velocity = dir * Random.Range(speed * 0.5f, speed);
            piece.spin = Random.insideUnitSphere * 720f;
            piece.life = piece.lifeStart = Random.Range(0.35f, 0.6f);
            piece.startScale = go.transform.localScale;
        }
    }

    void Update()
    {
        life -= Time.deltaTime;
        if (life <= 0f)
        {
            Destroy(gameObject);
            return;
        }
        velocity.y -= 12f * Time.deltaTime;
        transform.position += velocity * Time.deltaTime;
        transform.Rotate(spin * Time.deltaTime);
        transform.localScale = startScale * (life / lifeStart);
    }
}
