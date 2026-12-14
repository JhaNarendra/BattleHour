using UnityEngine;

public enum SpinnerTip
{
    Standard,
    Grip,
    Glide
}

public readonly struct SpinnerLoadout
{
    public int BodyIndex { get; }
    public SpinnerTip Tip { get; }

    public SpinnerLoadout(int bodyIndex, SpinnerTip tip)
    {
        BodyIndex = Mathf.Clamp(bodyIndex, 0, SpinnerBody.Count - 1);
        Tip = tip is SpinnerTip.Grip or SpinnerTip.Glide ? tip : SpinnerTip.Standard;
    }

    public float Steering => SpinnerBody.Get(BodyIndex).Steering + TipTradeoff;
    public float Efficiency => SpinnerBody.Get(BodyIndex).Efficiency - TipTradeoff;
    private float TipTradeoff => Tip == SpinnerTip.Grip ? 0.5f : Tip == SpinnerTip.Glide ? -0.5f : 0f;

    public static string DescribeTip(SpinnerTip tip) => tip switch
    {
        SpinnerTip.Grip => "Tighter turns. Hard steering uses more spin.",
        SpinnerTip.Glide => "Preserves spin. Turns are wider.",
        _ => "Predictable steering and spin loss."
    };
}

public sealed class SpinnerBody
{
    private static readonly SpinnerBody[] Bodies =
    {
        new("Rivet", "Attacker", "Build speed outside, then cut in for a heavy hit.", 5f, 3f, 2f, 2.5f),
        new("Switchback", "Attacker", "Turn quickly and string together lighter hits.", 3f, 4.5f, 2.5f, 3f),
        new("Breakwater", "Defender", "Hold the center and absorb glancing hits.", 3f, 2f, 5f, 3.5f),
        new("Longhaul", "Defender", "Preserve spin and outlast aggressive openings.", 2f, 3f, 3f, 4.5f)
    };

    public static int Count => Bodies.Length;
    public static SpinnerBody Get(int index) => Bodies[Mathf.Clamp(index, 0, Bodies.Length - 1)];

    public string Name { get; }
    public string Role { get; }
    public string Description { get; }
    public float Impact { get; }
    public float Steering { get; }
    public float Stability { get; }
    public float Efficiency { get; }

    private SpinnerBody(string name, string role, string description,
        float impact, float steering, float stability, float efficiency)
    {
        Name = name;
        Role = role;
        Description = description;
        Impact = impact;
        Steering = steering;
        Stability = stability;
        Efficiency = efficiency;
    }
}
