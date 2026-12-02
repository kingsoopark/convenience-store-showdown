using System.Collections;
using UnityEngine;

/// <summary>
/// Procedural limb animation for a primitive character built by CharacterBuilder.
/// Arms and legs are single capsules stretched between a shoulder/hip and a target hand/foot, so strikes can
/// really reach out. Everything is in the body's local space (the character faces local +Z).
/// </summary>
public class FighterRig : MonoBehaviour
{
    public static readonly Vector3 RestHandL = new Vector3(-0.46f, 0.7f, 0.05f);
    public static readonly Vector3 RestHandR = new Vector3(0.46f, 0.7f, 0.05f);
    public static readonly Vector3 RestFootL = new Vector3(-0.15f, 0.02f, 0f);
    public static readonly Vector3 RestFootR = new Vector3(0.15f, 0.02f, 0f);

    static readonly Vector3 ShoulderL = new Vector3(-0.42f, 1.38f, 0f);
    static readonly Vector3 ShoulderR = new Vector3(0.42f, 1.38f, 0f);
    static readonly Vector3 HipL = new Vector3(-0.15f, 0.62f, 0f);
    static readonly Vector3 HipR = new Vector3(0.15f, 0.62f, 0f);

    // Targets (animated by the moves below)
    public Vector3 HandL = RestHandL;
    public Vector3 HandR = RestHandR;
    public Vector3 FootL = RestFootL;
    public Vector3 FootR = RestFootR;

    // Whole-body pose
    public Vector3 BodyOffset;
    public float Pitch;
    public float Twist;
    public float Roll;

    /// <summary>An item (a weapon) glued to the right hand.</summary>
    public Transform HeldItem;
    public Vector3 HeldEuler;
    public Vector3 HeldOffset;

    Transform body, armL, armR, handLt, handRt, legL, legR;
    Coroutine coHandL, coHandR, coFootL, coFootR, coBody;
    float bobPhase;

    public Transform Body { get { return body; } }
    public Vector3 HandRWorld { get { return body.TransformPoint(HandR); } }

    public static FighterRig Attach(Transform bodyRoot)
    {
        var rig = bodyRoot.gameObject.AddComponent<FighterRig>();
        rig.body = bodyRoot;
        rig.armL = bodyRoot.Find("ArmL");
        rig.armR = bodyRoot.Find("ArmR");
        rig.handLt = bodyRoot.Find("HandL");
        rig.handRt = bodyRoot.Find("HandR");
        rig.legL = bodyRoot.Find("LegL");
        rig.legR = bodyRoot.Find("LegR");
        rig.bobPhase = Random.value * 6.28f;

        // Every limb becomes two capsules (upper + lower) so elbows and knees can bend.
        rig.armLLow = rig.MakeLower(rig.armL, "ArmLLow");
        rig.armRLow = rig.MakeLower(rig.armR, "ArmRLow");
        rig.legLLow = rig.MakeLower(rig.legL, "LegLLow");
        rig.legRLow = rig.MakeLower(rig.legR, "LegRLow");
        return rig;
    }

    Transform armLLow, armRLow, legLLow, legRLow;

    Transform MakeLower(Transform upper, string name)
    {
        if (upper == null) return null;
        var lower = Instantiate(upper.gameObject, upper.parent).transform;
        lower.name = name;
        return lower;
    }

    /// <summary>Two-bone limb: the middle joint (elbow/knee) bends toward <paramref name="pole"/> when the end is close to the start.</summary>
    static void Limb2(Transform upper, Transform lower, Vector3 from, Vector3 to, float restHalf, Vector3 pole)
    {
        if (upper == null || lower == null) return;
        Vector3 d = to - from;
        float dist = Mathf.Max(d.magnitude, 0.001f);
        Vector3 dir = d / dist;
        float half = Mathf.Max(restHalf, dist * 0.5f);          // stretches instead of breaking when over-extended
        float h = Mathf.Sqrt(Mathf.Max(0f, half * half - dist * dist * 0.25f));
        Vector3 side = pole - dir * Vector3.Dot(pole, dir);
        side = side.sqrMagnitude > 0.0001f ? side.normalized : Vector3.back;
        Vector3 mid = from + dir * (dist * 0.5f) + side * h;
        Limb(upper, from, mid);
        Limb(lower, mid, to);
    }

    void LateUpdate()
    {
        if (body == null) return;

        float bob = Mathf.Sin(Time.time * 5f + bobPhase) * 0.015f;
        body.localPosition = BodyOffset + new Vector3(0f, bob, 0f);
        body.localRotation = Quaternion.Euler(Pitch, Twist, Roll);

        Limb2(armL, armLLow, ShoulderL, HandL, 0.34f, new Vector3(-0.5f, -0.5f, -0.7f));
        Limb2(armR, armRLow, ShoulderR, HandR, 0.34f, new Vector3(0.5f, -0.5f, -0.7f));
        Limb2(legL, legLLow, HipL, FootL, 0.3f, new Vector3(0f, 0.15f, 1f));
        Limb2(legR, legRLow, HipR, FootR, 0.3f, new Vector3(0f, 0.15f, 1f));
        if (handLt != null) handLt.localPosition = HandL;
        if (handRt != null) handRt.localPosition = HandR;

        if (HeldItem != null)
        {
            HeldItem.position = body.TransformPoint(HandR) + body.TransformDirection(HeldOffset);
            HeldItem.rotation = body.rotation * Quaternion.Euler(HeldEuler);
        }
    }

    static void Limb(Transform limb, Vector3 from, Vector3 to)
    {
        if (limb == null) return;
        Vector3 d = to - from;
        float len = d.magnitude;
        limb.localPosition = (from + to) * 0.5f;
        if (len > 0.001f) limb.localRotation = Quaternion.FromToRotation(Vector3.up, d / len);
        var s = limb.localScale;
        limb.localScale = new Vector3(s.x, len * 0.5f, s.z);
    }

    // ---------------------------------------------------------------- tween helpers
    delegate void Setter(Vector3 v);

    IEnumerator Tween(Setter set, Vector3 a, Vector3 b, float dur)
    {
        float t = 0f;
        while (t < dur)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / dur);
            k = 1f - (1f - k) * (1f - k); // ease out
            set(Vector3.Lerp(a, b, k));
            yield return null;
        }
        set(b);
    }

    void Run(ref Coroutine slot, IEnumerator routine)
    {
        if (!isActiveAndEnabled) return;   // a hidden/destroyed fighter can't animate (and Unity would log an error)
        if (slot != null) StopCoroutine(slot);
        slot = StartCoroutine(routine);
    }

    // ---------------------------------------------------------------- moves
    /// <summary>A quick straight punch with one hand.</summary>
    public void Jab(bool right)
    {
        if (right) Run(ref coHandR, JabRoutine(true));
        else Run(ref coHandL, JabRoutine(false));
        Run(ref coBody, TwistRoutine(right ? -18f : 18f, 0.16f));
    }

    IEnumerator JabRoutine(bool right)
    {
        float s = right ? 1f : -1f;
        Vector3 rest = right ? RestHandR : RestHandL;
        Vector3 chamber = new Vector3(0.3f * s, 1.15f, 0.25f);       // fist pulled back to the ribs: the elbow folds
        Vector3 peak = new Vector3(0.1f * s, 1.34f, 1.25f);
        yield return Tween(v => { if (right) HandR = v; else HandL = v; }, right ? HandR : HandL, chamber, 0.05f);
        yield return TweenSnap(v => { if (right) HandR = v; else HandL = v; }, chamber, peak, 0.045f);
        yield return new WaitForSeconds(0.05f);
        yield return Tween(v => { if (right) HandR = v; else HandL = v; }, peak, rest, 0.14f);
    }

    /// <summary>Ease-in tween: slow start, fast arrival. Gives strikes a whip-crack instead of a float.</summary>
    IEnumerator TweenSnap(Setter set, Vector3 a, Vector3 b, float dur)
    {
        float t = 0f;
        while (t < dur)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / dur);
            set(Vector3.Lerp(a, b, k * k));
            yield return null;
        }
        set(b);
    }

    /// <summary>A high kick with the right leg.</summary>
    public bool Kicking;

    /// <param name="air">A flying kick: body tilts back, the trailing leg stays tucked, the kick goes out lower and further.</param>
    public void Kick(bool air = false)
    {
        Run(ref coFootR, KickRoutine(air));
        Run(ref coBody, LeanRoutine(air ? -28f : -14f, 0.26f));
    }

    IEnumerator KickRoutine(bool air)
    {
        Kicking = true;
        Vector3 chamber = new Vector3(0.14f, air ? 0.75f : 1.0f, 0.3f);           // knee up
        Vector3 peak = air ? new Vector3(0.1f, 0.85f, 1.4f) : new Vector3(0.1f, 1.05f, 1.3f);
        yield return Tween(v => FootR = v, FootR, chamber, 0.08f);
        yield return TweenSnap(v => FootR = v, chamber, peak, 0.05f);
        yield return new WaitForSeconds(0.06f);
        Kicking = false;
        yield return Tween(v => FootR = v, peak, air ? new Vector3(0.15f, 0.38f, 0.45f) : RestFootR, 0.16f);
    }

    /// <summary>Right hand raised high (for a wind-up) then driven forward-down (for a smash).</summary>
    public IEnumerator Smash(float windup, float strike, System.Action impact)
    {
        yield return TwoAxis(new Vector3(0.12f, 2.05f, -0.15f), new Vector3(-80f, 0f, 0f), windup);
        yield return TwoAxis(new Vector3(0f, 1.2f, 1.2f), new Vector3(22f, 0f, 0f), strike);
        if (impact != null) impact();
        yield return new WaitForSeconds(0.1f);
        yield return TwoAxis(RestHandR, new Vector3(0f, 0f, 0f), 0.16f);
    }

    IEnumerator TwoAxis(Vector3 hand, Vector3 itemEuler, float dur)
    {
        Vector3 h0 = HandR, e0 = HeldEuler;
        float t = 0f;
        while (t < dur)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / Mathf.Max(dur, 0.001f));
            k = 1f - (1f - k) * (1f - k);
            HandR = Vector3.Lerp(h0, hand, k);
            HeldEuler = Vector3.Lerp(e0, itemEuler, k);
            yield return null;
        }
        HandR = hand;
        HeldEuler = itemEuler;
    }

    /// <summary>A visible wind-up before a heavy attack: the fist goes back over the shoulder, the guard hand comes up, the body leans away.</summary>
    public void Telegraph()
    {
        Run(ref coHandR, Tween(v => HandR = v, HandR, new Vector3(0.35f, 1.8f, -0.25f), 0.2f));
        Run(ref coHandL, Tween(v => HandL = v, HandL, new Vector3(-0.3f, 1.35f, 0.35f), 0.2f));
        Run(ref coBody, Tween(v => Pitch = v.x, new Vector3(Pitch, 0f, 0f), new Vector3(-16f, 0f, 0f), 0.2f));
    }

    /// <summary>The target flinches: arms fly up, body snaps back.</summary>
    public void Flinch()
    {
        Run(ref coHandL, FlinchHand(false));
        Run(ref coHandR, FlinchHand(true));
        Run(ref coBody, LeanRoutine(-12f, 0.22f));
    }

    IEnumerator FlinchHand(bool right)
    {
        Vector3 up = new Vector3(right ? 0.55f : -0.55f, 1.15f, 0.25f);
        yield return Tween(v => { if (right) HandR = v; else HandL = v; }, right ? HandR : HandL, up, 0.05f);
        yield return Tween(v => { if (right) HandR = v; else HandL = v; }, up, right ? RestHandR : RestHandL, 0.2f);
    }

    /// <summary>Crouch (down), hop (up), or a forward/backward step bob. Purely visual flair for the arrow keys.</summary>
    public void Move(FightKey key)
    {
        switch (key)
        {
            case FightKey.Down: Run(ref coBody, BodyOffsetRoutine(new Vector3(0f, -0.28f, 0f), 0.22f)); break;
            case FightKey.Up: Run(ref coBody, BodyOffsetRoutine(new Vector3(0f, 0.55f, 0f), 0.26f)); break;
            case FightKey.Right: Run(ref coBody, LeanRoutine(14f, 0.18f)); break;
            default: Run(ref coBody, LeanRoutine(-10f, 0.18f)); break;
        }
    }

    IEnumerator BodyOffsetRoutine(Vector3 peak, float dur)
    {
        yield return Tween(v => BodyOffset = v, BodyOffset, peak, dur * 0.4f);
        yield return Tween(v => BodyOffset = v, peak, Vector3.zero, dur * 0.6f);
    }

    IEnumerator LeanRoutine(float pitch, float dur)
    {
        yield return Tween(v => Pitch = v.x, new Vector3(Pitch, 0f, 0f), new Vector3(pitch, 0f, 0f), dur * 0.35f);
        yield return Tween(v => Pitch = v.x, new Vector3(pitch, 0f, 0f), Vector3.zero, dur * 0.65f);
    }

    IEnumerator TwistRoutine(float twist, float dur)
    {
        yield return Tween(v => Twist = v.x, new Vector3(Twist, 0f, 0f), new Vector3(twist, 0f, 0f), dur * 0.3f);
        yield return Tween(v => Twist = v.x, new Vector3(twist, 0f, 0f), Vector3.zero, dur * 0.7f);
    }

    public void ResetPose()
    {
        StopAllCoroutines();
        HandL = RestHandL; HandR = RestHandR; FootL = RestFootL; FootR = RestFootR;
        BodyOffset = Vector3.zero; Pitch = 0f; Twist = 0f; Roll = 0f;
        HeldItem = null;
        coHandL = coHandR = coFootL = coFootR = coBody = null;
    }
}
