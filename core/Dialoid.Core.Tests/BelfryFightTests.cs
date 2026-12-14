using Dialoid.Core.Character;
using Dialoid.Core.Combat;
using Dialoid.Core.Effects;
using Dialoid.Core.Simulation;
using Dialoid.Core.Tests.Content;

namespace Dialoid.Core.Tests;

public class BelfryFightTests
{
    [Fact]
    public void Frozen_attacker_misses_and_lethal_contact_updates_same_time_sample()
    {
        var config = new LiveFightConfig("training", SimMode.Roll) { EncounterLife = 90 };
        var fight = LiveFight.Start(ContentHarness.Data, MechanicRegistry.Default,
            new Build { ClassId = "warrior" }, config, out var violations);
        Assert.Empty(violations);
        Assert.NotNull(fight);
        fight.Sim.Targets[0].FreezeRemaining = .2;
        fight.EnemyStrike(10000);
        Assert.Equal(fight.State.LifeMax, fight.State.Life);
        Assert.Empty(fight.DrainEvents());
        for (var i = 0; i < 10; i++) fight.Step();
        fight.EnemyStrike(10000);
        var result = fight.Snapshot();
        Assert.Equal(.5, result.TimeToDeath);
        Assert.Equal(0d, result.ResourceSeries[^1].Life);
        Assert.Equal(1, result.Defense!.AttacksReceived);
        Assert.Equal(10000d, result.Defense.IncomingBeforeMitigation[DamageType.Physical]);
        Assert.True(result.Defense.MitigatedByArmor > 0);
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(0)]
    [InlineData(-1)]
    public void Invalid_life_is_refused(double life)
    {
        var config = new LiveFightConfig("training", SimMode.Roll) { EncounterLife = life };
        Assert.Null(LiveFight.Start(ContentHarness.Data, MechanicRegistry.Default,
            new Build { ClassId = "warrior" }, config, out var violations));
        Assert.Equal("invalid_sim_config", Assert.Single(violations).Code);
    }
}
