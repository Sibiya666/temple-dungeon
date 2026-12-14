using Dialoid.Core.Simulation;

namespace Dialoid.Sandbox.Tests;

public class BelfryFightTests
{
    private static SandboxSession Warrior()
    {
        var session = SandboxSession.Create(TestData.Data, "warrior");
        Assert.True(session.SetWeapon("sword").Ok);
        Assert.True(session.SetSlotSkill(0, "cleave").Ok);
        Assert.True(session.SetSkillLevel(0, 1).Ok);
        return session;
    }

    [Theory]
    [InlineData("training")]
    [InlineData("elemental")]
    [InlineData("boss")]
    [InlineData("swarm")]
    public void Defeated_enemy_stays_dead_and_cannot_attack(string preset)
    {
        var room = new TrainingRoom(Warrior());
        room.StartEncounter(preset, 1);
        Assert.Equal(1d, Assert.Single(room.State!.TargetLife));
        Assert.True(room.StartChannel(1, 1, true).Accepted);
        room.Advance(.1);
        Assert.Equal(0d, Assert.Single(room.State.TargetLife));
        Assert.Null(room.State.HeldSlot);
        Assert.Null(room.Current);
        Assert.Contains(room.LogLines, line => line.Contains("убийство"));
        Assert.Contains(room.Feed.DrainVisual(), e => e.Kind == VisualKind.Hit);
        room.EnemyStrike(10000);
        room.Advance(1);
        Assert.Equal(room.State.LifeMax, room.State.Life);
        Assert.Equal(PressRefusal.FightOver, room.Press(1, 1, true).Refusal);
    }

    [Fact]
    public void Lethal_damage_ends_fight_then_next_encounter_and_training_reset_it()
    {
        var room = new TrainingRoom(Warrior());
        room.StartEncounter("elemental", 100);
        var before = room.State!;
        room.EnemyStrike(30);
        Assert.InRange(before.Life - room.State!.Life, .01, 30);
        room.EnemyStrike(10000);
        Assert.Equal(0d, room.State.Life);
        Assert.Contains(room.LogLines, line => line.Contains("смерть"));
        Assert.Equal(PressRefusal.FightOver, room.StartChannel(1, 1, true).Refusal);
        room.Advance(.5);
        Assert.Equal(0d, room.State.Life);

        room.StartEncounter("boss", 320);
        Assert.Equal(before.LifeMax, room.State.Life);
        Assert.Equal(320d, Assert.Single(room.State.TargetLifeMax));
        Assert.True(room.Press(1, 1, true).Accepted);
        room.SetDummy("training");
        room.EnemyStrike(10000);
        Assert.Equal(before.LifeMax, room.State.Life);
        Assert.Equal(36600d, Assert.Single(room.State.TargetLife));
    }

    [Fact]
    public void Editing_build_restarts_same_encounter_with_absolute_target_life()
    {
        var session = Warrior();
        var room = new TrainingRoom(session);
        room.Attach();
        room.StartEncounter("boss", 321);
        room.EnemyStrike(30);
        Assert.True(room.StartChannel(1, 1, true).Accepted);
        room.Advance(.1);
        Assert.True(session.SetLevel(20).Ok);
        Assert.Equal(321d, Assert.Single(room.State!.TargetLife));
        Assert.Equal(room.State.LifeMax, room.State.Life);
        Assert.Null(room.State.HeldSlot);
        Assert.Equal(0, room.Feed.Count);
        room.EnemyStrike(30);
        Assert.InRange(room.State.LifeMax - room.State.Life, .01, 30);
    }

    [Theory]
    [InlineData("training", 130, 6)]
    [InlineData("elemental", 205, 10)]
    [InlineData("boss", 65, 18)]
    public void Starter_warrior_can_clear_each_hall_in_the_expected_time(string preset, double hp, double seconds)
    {
        var room = new TrainingRoom(Warrior());
        room.StartEncounter(preset, hp);
        Assert.True(room.StartChannel(1, 1, true).Accepted);
        Rooms.Steps(room, (int)((seconds + 1) / LiveFight.StepSec));
        Assert.Equal(0d, Assert.Single(room.State!.TargetLife));
        Assert.InRange(room.State.Time, seconds - 2, seconds + 1);
    }

    [Fact]
    public void Five_timed_hits_defeat_a_stationary_starter_warrior()
    {
        var room = new TrainingRoom(Warrior());
        room.StartEncounter("boss", 65);
        for (var hit = 0; hit < 5; hit++)
        {
            Rooms.Steps(room, 60);
            Assert.True(room.State!.Life > 0);
            room.EnemyStrike(32);
        }
        Assert.Equal(0, room.State!.Life);
    }
}
