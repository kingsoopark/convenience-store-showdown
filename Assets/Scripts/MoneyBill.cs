using UnityEngine;

/// <summary>
/// A flying banknote. Spray(): thrown at the clerk's face, flutters down in view (visual obstruction).
/// Fountain(): celebratory shower of cash used for the umbrella matchup.
/// </summary>
public class MoneyBill : MonoBehaviour
{
    enum Mode { Thrown, Fountain }

    Mode mode;
    Vector3 velocity;
    Vector3 spin;
    float age;
    float life;
    float phase;
    Vector3 baseScale;

    public static void Spray(Vector3 origin, int count)
    {
        var cam = Camera.main;
        if (cam == null) return;
        for (int i = 0; i < count; i++)
        {
            var bill = Make(origin, i % 3 == 0);
            bill.mode = Mode.Thrown;
            // Aim at the clerk's eyes with some spread; arrive in about 0.6 s.
            // Fluttering in front of the lens at arm's length: reads as banknotes, not green walls.
            Vector3 target = cam.transform.position + cam.transform.forward * 1.35f
                             + cam.transform.right * Random.Range(-0.8f, 0.8f)
                             + cam.transform.up * Random.Range(-0.35f, 0.35f);
            bill.velocity = (target - origin) / 0.6f;
            bill.life = Random.Range(2.0f, 2.8f);
        }
    }

    public static void Fountain(Vector3 origin, int count)
    {
        for (int i = 0; i < count; i++)
        {
            var bill = Make(origin, i % 2 == 0);
            bill.mode = Mode.Fountain;
            bill.velocity = new Vector3(Random.Range(-3.5f, 3.5f), Random.Range(4f, 8f), Random.Range(-4f, 0.5f));
            bill.life = Random.Range(1.4f, 2.0f);
        }
    }

    static MoneyBill Make(Vector3 origin, bool gold)
    {
        var go = Prim.Make(PrimitiveType.Cube, null, "Bill", gold ? Palette.Accent : Palette.Staff, origin,
            new Vector3(0.16f, 0.008f, 0.08f));
        var bill = go.AddComponent<MoneyBill>();
        bill.spin = Random.insideUnitSphere * 540f;
        bill.phase = Random.value * 6.28f;
        bill.baseScale = go.transform.localScale;
        go.transform.rotation = Random.rotation;
        return bill;
    }

    void Update()
    {
        age += Time.deltaTime;
        if (age >= life)
        {
            Destroy(gameObject);
            return;
        }

        if (mode == Mode.Fountain)
        {
            velocity.y -= 9f * Time.deltaTime;
        }
        else if (age > 0.6f)
        {
            // Settle into a slow flutter downward, still in front of the lens.
            Vector3 flutter = new Vector3(Mathf.Sin(age * 3f + phase) * 0.35f, -0.55f, Mathf.Cos(age * 2.4f + phase) * 0.1f);
            velocity = Vector3.Lerp(velocity, flutter, 1f - Mathf.Exp(-6f * Time.deltaTime));
        }

        transform.position += velocity * Time.deltaTime;
        transform.Rotate(spin * Time.deltaTime);

        float fade = Mathf.Clamp01((life - age) / 0.3f);
        transform.localScale = baseScale * fade;
    }
}
