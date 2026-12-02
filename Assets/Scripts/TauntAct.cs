using System.Collections;
using UnityEngine;

/// <summary>
/// The boss acts out what they say before the fight starts: the suit slams the counter, the messy eater chows down,
/// the thrower hurls cash, the beggar pleads, the drunk staggers with a bottle, the new-bill customer waves a crisp note.
/// Everything is driven through the same FighterRig that the fight uses.
/// </summary>
public static class TauntAct
{
    public const float Seconds = 1.7f;

    // ---- small pose helper -------------------------------------------------------------------------------------
    /// <summary>Moves hands and the whole body toward a pose over <paramref name="dur"/> seconds (ease-out).</summary>
    static IEnumerator Pose(FighterRig r, Vector3 hl, Vector3 hr, float pitch, float roll, float twist, Vector3 offset, float dur)
    {
        Vector3 l0 = r.HandL, r0 = r.HandR, o0 = r.BodyOffset;
        float p0 = r.Pitch, ro0 = r.Roll, t0 = r.Twist;
        float t = 0f;
        while (t < dur)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / Mathf.Max(dur, 0.001f));
            k = 1f - (1f - k) * (1f - k);
            r.HandL = Vector3.Lerp(l0, hl, k);
            r.HandR = Vector3.Lerp(r0, hr, k);
            r.BodyOffset = Vector3.Lerp(o0, offset, k);
            r.Pitch = Mathf.Lerp(p0, pitch, k);
            r.Roll = Mathf.Lerp(ro0, roll, k);
            r.Twist = Mathf.Lerp(t0, twist, k);
            yield return null;
        }
    }

    static IEnumerator Wait(float seconds)
    {
        float t = 0f;
        while (t < seconds) { t += Time.deltaTime; yield return null; }
    }

    static Vector3 Head(FighterRig r) { return r.Body.TransformPoint(new Vector3(0f, 1.7f, 0.25f)); }

    static void Word(string text, Vector3 pos, Color color, float size = 2.6f)
    {
        FloatingWord.Spawn(text, pos + new Vector3(0f, 0.2f, -0.3f), color, 0.8f, size);
    }

    // ---- entry point --------------------------------------------------------------------------------------------
    public static IEnumerator Perform(Customer c, string line)
    {
        if (c == null || c.Body == null) yield break;
        var rig = c.Body.GetComponent<FighterRig>();
        if (rig == null) rig = FighterRig.Attach(c.Body);
        rig.ResetPose();

        switch (c.Kind)
        {
            case CustomerKind.Messy: yield return Messy(rig, line); break;
            case CustomerKind.Thrower: yield return Thrower(rig, line); break;
            case CustomerKind.Beggar: yield return Beggar(rig, line); break;
            case CustomerKind.Drunk: yield return Drunk(rig, line); break;
            case CustomerKind.NewBill: yield return NewBill(rig, line); break;
            case CustomerKind.King: yield return King(rig, line); break;
            default: yield return Gapjil(rig, line); break;
        }
    }

    static readonly Vector3 RestL = FighterRig.RestHandL;
    static readonly Vector3 RestR = FighterRig.RestHandR;

    // ---- 반말 갑질: slams the counter / jabs a finger at the clerk ---------------------------------------------
    static IEnumerator Gapjil(FighterRig r, string line)
    {
        bool slam = line == "빨리빨리 해!" || line == "나부터 계산해!";
        if (slam)
        {
            yield return Pose(r, RestL, new Vector3(0.35f, 2.05f, 0.1f), -12f, 0f, 0f, Vector3.zero, 0.3f);
            yield return Pose(r, RestL, new Vector3(0.3f, 0.95f, 0.95f), 16f, 0f, 0f, new Vector3(0f, -0.05f, 0.1f), 0.07f);
            Vector3 hand = r.Body.TransformPoint(r.HandR);
            Sfx.Play(Sfx.Id.Crash, 1f, 0.9f);
            if (ViewController.Instance != null) ViewController.Instance.Shake(2.4f, 0.3f);
            BurstPiece.Spawn(hand, Palette.Wall, 10, 4f, 1.6f);
            Word("쾅!", hand + Vector3.up * 0.6f, Palette.Props, 3.2f);
            yield return Wait(0.35f);
            yield return Pose(r, RestL, new Vector3(0.35f, 2.05f, 0.1f), -12f, 0f, 0f, Vector3.zero, 0.2f);
            yield return Pose(r, RestL, new Vector3(0.3f, 0.95f, 0.95f), 16f, 0f, 0f, new Vector3(0f, -0.05f, 0.1f), 0.07f);
            Sfx.Play(Sfx.Id.Crash, 0.8f, 1.1f);
            if (ViewController.Instance != null) ViewController.Instance.Shake(2f, 0.2f);
            yield return Wait(0.3f);
        }
        else
        {
            // jabbing a finger at the clerk's face
            yield return Pose(r, RestL, new Vector3(0.1f, 1.5f, 1.0f), 8f, 0f, -6f, new Vector3(0f, 0f, 0.1f), 0.2f);
            for (int i = 0; i < 3; i++)
            {
                yield return Pose(r, RestL, new Vector3(0.1f, 1.5f, 1.3f), 12f, 0f, -6f, new Vector3(0f, 0f, 0.2f), 0.07f);
                Sfx.Play(Sfx.Id.Provoke, 0.5f, 1.3f);
                yield return Pose(r, RestL, new Vector3(0.1f, 1.5f, 1.0f), 8f, 0f, -6f, new Vector3(0f, 0f, 0.1f), 0.12f);
                yield return Wait(0.12f);
            }
            Word("!", Head(r) + Vector3.up * 0.4f, Palette.Props, 3.4f);
            yield return Wait(0.3f);
        }
    }

    // ---- 더럽게 먹는 빌런: stuffs their face, crumbs fly, belches ----------------------------------------------
    static IEnumerator Messy(FighterRig r, string line)
    {
        for (int i = 0; i < 3; i++)
        {
            yield return Pose(r, RestL, new Vector3(0.1f, 1.62f, 0.38f), 12f, 0f, 0f, Vector3.zero, 0.16f);   // burger to the mouth
            Vector3 mouth = Head(r) + r.Body.TransformDirection(new Vector3(0f, -0.1f, 0.1f));
            Sfx.Play(Sfx.Id.Spill, 0.5f, Random.Range(1.2f, 1.6f));
            BurstPiece.Spawn(mouth, i % 2 == 0 ? Palette.Props : Palette.Accent, 7, 3.5f, 0.8f);
            if (i == 0) Word(line.Replace("*", ""), mouth + Vector3.up * 0.5f, Palette.Accent, 2.2f);
            yield return Pose(r, RestL, new Vector3(0.45f, 1.1f, 0.4f), 2f, 0f, 0f, Vector3.zero, 0.14f);
            yield return Wait(0.06f);
        }
        // belch: lean back, pat the belly
        yield return Pose(r, new Vector3(-0.3f, 1.0f, 0.4f), new Vector3(0.3f, 1.0f, 0.4f), -20f, 0f, 0f, new Vector3(0f, 0f, -0.1f), 0.18f);
        Word("꺼억!", Head(r) + Vector3.up * 0.3f, Palette.Props, 3f);
        BurstPiece.Spawn(Head(r) + r.Body.TransformDirection(new Vector3(0f, -0.1f, 0.3f)), Palette.Wall, 8, 3f, 1f);
        Sfx.Play(Sfx.Id.Hum, 0.6f, 0.6f);
        yield return Wait(0.45f);
    }

    // ---- 돈 던지는 빌런: winds up and hurls cash at the clerk --------------------------------------------------
    static IEnumerator Thrower(FighterRig r, string line)
    {
        bool rain = line == "돈비 내린다!" || line == "돈이 말한다!";
        if (rain)
        {
            yield return Pose(r, new Vector3(-0.5f, 2.1f, 0.2f), new Vector3(0.5f, 2.1f, 0.2f), -8f, 0f, 0f, new Vector3(0f, 0.08f, 0f), 0.25f);
            Sfx.Play(Sfx.Id.Bill, 1f, 1f);
            MoneyBill.Fountain(Head(r) + Vector3.up * 0.8f, 16);
            yield return Wait(0.35f);
            yield return Pose(r, new Vector3(-0.2f, 1.6f, 1.0f), new Vector3(0.2f, 1.6f, 1.0f), 14f, 0f, 0f, new Vector3(0f, 0f, 0.2f), 0.09f);
            MoneyBill.Spray(r.Body.TransformPoint(new Vector3(0f, 1.6f, 1.0f)), 8);
            Sfx.Play(Sfx.Id.Bill, 1f, 1.2f);
            yield return Wait(0.5f);
        }
        else
        {
            yield return Pose(r, RestL, new Vector3(0.45f, 1.95f, -0.35f), -14f, 0f, 14f, Vector3.zero, 0.3f);   // wind-up
            yield return Pose(r, RestL, new Vector3(0.1f, 1.45f, 1.15f), 16f, 0f, -14f, new Vector3(0f, 0f, 0.2f), 0.08f);   // throw
            MoneyBill.Spray(r.Body.TransformPoint(r.HandR), 9);
            Sfx.Play(Sfx.Id.Bill, 1f, 1.1f);
            Word("휙!", r.Body.TransformPoint(r.HandR) + Vector3.up * 0.4f, Palette.Accent, 3f);
            yield return Wait(0.6f);
        }
    }

    // ---- 구걸 빌런: clasped hands, bowing, rubbing the belly ---------------------------------------------------
    static IEnumerator Beggar(FighterRig r, string line)
    {
        if (line.Contains("배가"))
        {
            Vector3 hl = new Vector3(-0.16f, 0.95f, 0.4f), hr = new Vector3(0.16f, 0.95f, 0.4f);
            yield return Pose(r, hl, hr, 14f, 0f, 0f, new Vector3(0f, -0.04f, 0f), 0.25f);
            Sfx.Play(Sfx.Id.Hum, 0.5f, 0.5f);
            Word("꼬르륵...", Head(r) + Vector3.up * 0.4f, Palette.Wall, 2.6f);
            for (int i = 0; i < 3; i++)
            {
                yield return Pose(r, hl, hr, 14f, i % 2 == 0 ? 9f : -9f, 0f, new Vector3(0f, -0.04f, 0f), 0.25f);   // swaying, weak
            }
            yield return Wait(0.2f);
        }
        else
        {
            Vector3 hl = new Vector3(-0.12f, 1.25f, 0.55f), hr = new Vector3(0.12f, 1.25f, 0.55f);
            yield return Pose(r, hl, hr, 8f, 0f, 0f, Vector3.zero, 0.2f);
            for (int i = 0; i < 3; i++)
            {
                yield return Pose(r, hl, hr, 26f, 0f, 0f, new Vector3(0f, -0.06f, 0.05f), 0.2f);   // bow
                if (i == 0) Word("제발~", Head(r) + Vector3.up * 0.5f, Palette.Wall, 2.6f);
                yield return Pose(r, hl, hr, 4f, 0f, 0f, Vector3.zero, 0.2f);
            }
            yield return Wait(0.2f);
        }
    }

    // ---- 술 취한 진상: staggers with a bottle, swigs, hiccups -------------------------------------------------
    static IEnumerator Drunk(FighterRig r, string line)
    {
        var bottle = new GameObject("Bottle").transform;
        var body = Prim.Make(PrimitiveType.Cylinder, bottle, "BottleBody", Palette.Staff, new Vector3(0f, 0.15f, 0f), new Vector3(0.12f, 0.17f, 0.12f));
        Prim.Make(PrimitiveType.Cylinder, bottle, "BottleNeck", Palette.Staff, new Vector3(0f, 0.38f, 0f), new Vector3(0.05f, 0.1f, 0.05f));
        Prim.Make(PrimitiveType.Cube, bottle, "Label", Palette.Wall, new Vector3(0f, 0.15f, 0.06f), new Vector3(0.08f, 0.1f, 0.01f));
        bottle.SetParent(r.Body, true);   // belongs to this customer: it leaves (and is destroyed) with them
        r.HeldItem = bottle;
        r.HeldEuler = new Vector3(0f, 0f, 0f);
        r.HeldOffset = new Vector3(0f, -0.05f, 0f);

        if (line.Contains("어디야"))
        {
            // looking around, arms out
            for (int i = 0; i < 3; i++)
            {
                float s = i % 2 == 0 ? 1f : -1f;
                yield return Pose(r, new Vector3(-0.75f, 1.4f, 0.2f), new Vector3(0.75f, 1.4f, 0.2f), 4f, 10f * s, 28f * s, new Vector3(0.08f * s, 0f, 0f), 0.3f);
                if (i == 0) Word("어...?", Head(r) + Vector3.up * 0.4f, Palette.Wall, 2.6f);
            }
        }
        else
        {
            // a long swig of the bottle, then a hiccup
            yield return Pose(r, RestL, new Vector3(0.12f, 1.62f, 0.4f), -14f, 8f, 0f, Vector3.zero, 0.3f);
            r.HeldEuler = new Vector3(-120f, 0f, 0f);
            Sfx.Play(Sfx.Id.Spill, 0.6f, 0.7f);
            yield return Wait(0.25f);
            yield return Pose(r, RestL, new Vector3(0.45f, 1.1f, 0.4f), 6f, -10f, 14f, new Vector3(-0.05f, 0.14f, 0f), 0.14f);
            r.HeldEuler = Vector3.zero;
            Word("딸꾹!", Head(r) + Vector3.up * 0.5f, Palette.Props, 3.2f);
            Sfx.Play(Sfx.Id.Provoke, 0.6f, 1.5f);
            yield return Pose(r, RestL, new Vector3(0.45f, 1.1f, 0.4f), 2f, 10f, -14f, new Vector3(0.06f, 0f, 0f), 0.25f);
            yield return Pose(r, RestL, new Vector3(0.45f, 1.1f, 0.4f), 2f, -10f, 14f, new Vector3(-0.06f, 0f, 0f), 0.25f);
        }
        yield return Wait(0.15f);
    }

    // ---- 진상 대마왕: arms wide, a booming laugh, then both fists crash onto the counter -----------------------
    static IEnumerator King(FighterRig r, string line)
    {
        Vector3 up = new Vector3(0.7f, 2.1f, 0.1f), upL = new Vector3(-0.7f, 2.1f, 0.1f);
        yield return Pose(r, upL, up, -14f, 0f, 0f, new Vector3(0f, 0.05f, 0f), 0.35f);
        Sfx.Play(Sfx.Id.Finisher, 0.9f, 0.6f);
        Word("으하하하!", Head(r) + Vector3.up * 0.7f, Palette.Props, 3.4f);
        yield return Wait(0.35f);
        for (int i = 0; i < 2; i++)
        {
            yield return Pose(r, new Vector3(-0.35f, 0.95f, 0.95f), new Vector3(0.35f, 0.95f, 0.95f), 18f, 0f, 0f, new Vector3(0f, -0.06f, 0.1f), 0.08f);
            Sfx.Play(Sfx.Id.Crash, 1f, 0.7f);
            if (ViewController.Instance != null) ViewController.Instance.Shake(3.2f, 0.35f);
            BurstPiece.Spawn(r.Body.TransformPoint(new Vector3(0f, 0.95f, 0.95f)), Palette.Accent, 14, 5f, 1.8f);
            if (i == 0) Word("쿠웅!", r.Body.TransformPoint(new Vector3(0f, 1.6f, 0.9f)), Palette.Props, 3.4f);
            yield return Wait(0.25f);
            if (i == 0) yield return Pose(r, upL, up, -14f, 0f, 0f, new Vector3(0f, 0.05f, 0f), 0.22f);
        }
        yield return Wait(0.25f);
    }

    // ---- 신권 빌런: flaps a crisp note, shakes a finger at wrinkled ones ---------------------------------------
    static IEnumerator NewBill(FighterRig r, string line)
    {
        var bill = Prim.Make(PrimitiveType.Cube, r.Body, "CrispBill", Palette.Staff, Vector3.zero, new Vector3(0.45f, 0.012f, 0.22f));
        r.HeldItem = bill.transform;
        r.HeldEuler = new Vector3(0f, 0f, 80f);          // held upright beside the head, so it never covers the face
        r.HeldOffset = new Vector3(0.05f, 0.12f, 0.05f);

        if (line.Contains("접힌"))
        {
            // no, no, no: a wagging finger and a shaken head
            for (int i = 0; i < 4; i++)
            {
                float s = i % 2 == 0 ? 1f : -1f;
                yield return Pose(r, RestL, new Vector3(0.35f + 0.25f * s, 1.55f, 0.55f), 4f, 0f, 16f * s, Vector3.zero, 0.16f);
                if (i == 0) Word("싫어요!", Head(r) + Vector3.up * 0.5f, Palette.Props, 2.8f);
            }
        }
        else
        {
            // wave the stiff note, then snap it taut
            yield return Pose(r, RestL, new Vector3(0.65f, 1.85f, 0.4f), -6f, 0f, 0f, Vector3.zero, 0.22f);
            for (int i = 0; i < 3; i++)
            {
                r.HeldEuler = new Vector3(0f, 0f, i % 2 == 0 ? 105f : 55f);
                yield return Wait(0.14f);
            }
            r.HeldEuler = new Vector3(0f, 0f, 80f);
            Sfx.Play(Sfx.Id.Select, 0.9f, 1.4f);
            Word("빳빳!", Head(r) + Vector3.up * 0.6f, Palette.Accent, 3f);
            yield return Pose(r, RestL, new Vector3(0.5f, 1.7f, 0.9f), 8f, 0f, -8f, new Vector3(0f, 0f, 0.1f), 0.1f);
            yield return Wait(0.3f);
        }
        yield return Wait(0.1f);
    }
}
