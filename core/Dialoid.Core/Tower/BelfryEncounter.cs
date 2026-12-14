namespace Dialoid.Core.Tower;

/// <summary>One attempt in a Belfry hall. The scene supplies distances and the live fight's clock.</summary>
public sealed class BelfryEncounter(int index)
{
    private const int Shaman = 1, Warden = 2;
    private readonly int _index = index is >= 0 and <= Warden ? index : throw new ArgumentOutOfRangeException(nameof(index));
    private double _lastTime;
    private double _remaining = 1.15;
    private int _attacks;
    private bool _rewarded;

    public string Preset => _index switch { Shaman => "elemental", Warden => "boss", _ => "training" };
    public double Life => _index switch { Shaman => 205, Warden => 65, _ => 130 };
    private double Hit => _index switch { Shaman => 30, Warden => 32, _ => 27 };
    public float Speed => _index == Warden ? 3.2f : 2.2f;
    public float MeleeRange => _index == Warden ? 2.15f : 1.55f;
    public bool WantsCast(float distance) => _index == Shaman || (_index == Warden && (_attacks % 2 == 1 || distance > 4f));

    public bool Ready => !WindingUp && _remaining == 0;
    public bool WindingUp { get; private set; }
    public float Radius { get; private set; }
    public double Windup { get; private set; }
    public double Progress => WindingUp ? 1 - _remaining / Windup : 0;

    /// <summary>Consume each interval once, including frozen intervals which leave the countdown unchanged.</summary>
    public void Advance(double time, bool frozen)
    {
        if (!double.IsFinite(time) || time <= _lastTime) return;
        var elapsed = time - _lastTime;
        _lastTime = time;
        if (frozen) return;
        _remaining -= elapsed;
        if (_remaining < 1e-9) _remaining = 0;
    }

    public void BeginStrike(bool cast)
    {
        if (!Ready) return;
        Radius = cast ? 1.95f : _index == Warden ? 3.05f : 2.25f;
        _remaining = Windup = cast ? 1.45 : 1.05;
        WindingUp = true;
    }

    /// <summary>Return pre-mitigation physical damage. Missing the hero also consumes the attack.</summary>
    public double ResolveStrike(float distanceFromCenter)
    {
        if (!WindingUp || Progress < 1) return 0;
        WindingUp = false;
        _attacks++;
        _remaining = _index == Warden ? 1.15 : 1.7;
        return distanceFromCenter >= 0 && distanceFromCenter <= Radius ? Hit : 0;
    }

    public bool TryReward(Wallet wallet, bool defeated, float distanceToAltar)
    {
        if (_index != Warden || !defeated || _rewarded || distanceToAltar is not (>= 0 and <= 1.55f)) return false;
        wallet.Add("imbue", 1, 1);
        _rewarded = true;
        return true;
    }
}
