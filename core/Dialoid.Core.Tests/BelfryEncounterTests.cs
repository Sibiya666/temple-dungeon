using Dialoid.Core.Tests.Fixtures;
using Dialoid.Core.Tower;

namespace Dialoid.Core.Tests;

public class BelfryEncounterTests
{
    [Theory]
    [InlineData(0, "training", 130, 2.2f, 1.55f, false, 2.25f, 1.05, 27, 1.7)]
    [InlineData(1, "elemental", 205, 2.2f, 1.55f, true, 1.95f, 1.45, 30, 1.7)]
    [InlineData(2, "boss", 65, 3.2f, 2.15f, false, 3.05f, 1.05, 32, 1.15)]
    public void Strike_has_one_contact_at_the_end_of_the_warning(int index, string preset, double life,
        float speed, float range, bool cast, float radius, double windup, double hit, double recovery)
    {
        var enemy = new BelfryEncounter(index);
        Assert.Equal(preset, enemy.Preset);
        Assert.Equal(life, enemy.Life);
        Assert.Equal(speed, enemy.Speed);
        Assert.Equal(range, enemy.MeleeRange);
        Assert.Equal(cast, enemy.WantsCast(range));

        enemy.Advance(1.1, false);
        enemy.BeginStrike(cast);
        Assert.False(enemy.WindingUp);
        enemy.Advance(1.15, false);
        Assert.True(enemy.Ready);
        enemy.BeginStrike(cast);
        Assert.Equal(radius, enemy.Radius);
        Assert.Equal(windup, enemy.Windup);
        Assert.True(enemy.WindingUp);
        Assert.False(enemy.Ready);
        Assert.Equal(0, enemy.Progress);
        enemy.Advance(1.15 + windup - .05, false);
        Assert.Equal(0, enemy.ResolveStrike(0));
        Assert.True(enemy.WindingUp);

        double contact = 1.15 + windup;
        enemy.Advance(contact, false);
        Assert.Equal(1, enemy.Progress);
        Assert.Equal(hit, enemy.ResolveStrike(radius));
        Assert.False(enemy.WindingUp);
        Assert.Equal(0, enemy.ResolveStrike(0));
        enemy.Advance(contact + recovery - .05, false);
        Assert.False(enemy.Ready);
        enemy.Advance(contact + recovery, false);
        Assert.True(enemy.Ready);
    }

    [Fact]
    public void Freeze_pauses_both_countdowns_and_repeated_frames_do_not_advance_the_attack()
    {
        var enemy = new BelfryEncounter(0);
        enemy.Advance(3, true);
        enemy.Advance(4.1, false);
        Assert.False(enemy.Ready);
        enemy.Advance(4.15, false);
        enemy.BeginStrike(false);
        enemy.Advance(4.65, false);
        var before = enemy.Progress;
        Assert.InRange(before, .47, .48);
        enemy.Advance(4.65, false);
        enemy.BeginStrike(false);
        enemy.Advance(9, true);
        Assert.Equal(before, enemy.Progress);
        enemy.Advance(9.55, false);
        Assert.Equal(1, enemy.Progress);
    }

    [Fact]
    public void Warden_alternates_even_after_a_miss_and_casts_when_out_of_reach()
    {
        var enemy = new BelfryEncounter(2);
        Assert.False(enemy.WantsCast(4));
        Assert.True(enemy.WantsCast(4.01f));
        enemy.Advance(1.15, false);
        enemy.BeginStrike(false);
        enemy.Advance(2.2, false);
        Assert.Equal(0, enemy.ResolveStrike(enemy.Radius + .01f));
        Assert.False(enemy.WindingUp);
        Assert.True(enemy.WantsCast(1));
        enemy.Advance(3.35, false);
        enemy.BeginStrike(true);
        Assert.Equal(1.95f, enemy.Radius);
        enemy.Advance(4.8, false);
        Assert.Equal(32, enemy.ResolveStrike(0));
        Assert.False(enemy.WantsCast(1));
    }

    [Fact]
    public void Altar_pays_once_after_warden_defeat_and_only_within_reach()
    {
        var wallet = new Wallet(TowerDataLoader.Load(FixturePaths.RealTowerData).Data!);
        var warden = new BelfryEncounter(2);
        Assert.False(new BelfryEncounter(0).TryReward(wallet, true, 0));
        Assert.False(new BelfryEncounter(1).TryReward(wallet, true, 0));
        Assert.False(warden.TryReward(wallet, false, 0));
        Assert.False(warden.TryReward(wallet, true, 1.56f));
        Assert.False(warden.TryReward(wallet, true, float.NaN));
        Assert.Empty(wallet.Levels("imbue"));
        Assert.True(warden.TryReward(wallet, true, 1.55f));
        Assert.False(warden.TryReward(wallet, true, 0));
        Assert.Equal(1, wallet.Levels("imbue")[1]);
    }
}
