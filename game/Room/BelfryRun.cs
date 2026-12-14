using Dialoid.Core.Tower;
using Dialoid.Game.Input;
using Dialoid.Game.Ui.Art;
using Godot;

namespace Dialoid.Game.Room;

/// <summary>Single-floor expedition. LiveFight owns HP, skills and damage. World positions
/// determine aggro and whether a committed strike connects at the end of its warning.</summary>
public partial class BelfryRun : PanelContainer
{
    private sealed record Encounter(string Room, string Title, string Model);
    private static readonly Encounter[] Encounters =
    [
        new("Притвор", "Рогач-рубака", "rogach"),
        new("Хоры", "Шаман Рогачей", "shaman"),
        new("Колокольный зал", "Страж Звонницы", "warden"),
    ];

    internal enum Stage { Fighting, Dying, Passage, Altar, Victory, Defeat }
    internal Stage Phase { get; private set; }
    internal int Index { get; private set; }
    internal bool Warning => _warning.Visible;
    private Main _main = null!;
    private RoomView Room => _main.Room!;
    private DummyView Enemy => Room.Dummy;
    private Vector3 Hero => Room.Hero.Position;
    private Encounter Foe => Encounters[Index];
    private float Center => 64 - Index * 18;
    private readonly BelfryHall _hall = new() { Name = "BelfryHall" };
    private readonly Label _title = new(), _hint = new(), _action = new();
    private readonly Node3D _warning = new() { Name = "StrikeRadius", Visible = false };
    private readonly ShaderMaterial _charge = new();
    private Node3D? _outfit;
    private RogachMantle? _furnace;
    private MeshInstance3D _heroShadow = null!, _foeShadow = null!;
    private float _heroLight, _fill;
    private double _fallTime, _recoverUntil;
    private BelfryEncounter _fight = null!;
    private int _revision;
    private (int, Stage, bool, bool, Vector2, float)? _lastHint;
    private bool _paused;

    public void Begin(Main main)
    {
        _main = main;
        main.Combat!.EncounterReach = WithinArena;
        Room.AddChild(_hall);
        _hall.Build(main.Assets!, Room.Quality);
        _heroShadow = _hall.ContactShadow();
        _foeShadow = _hall.ContactShadow();
        _hall.ShaftMist();
        BuildWarning();
        _outfit = BelfryCostumes.Dress(Room.Hero.Model, main.Session!.Build.ClassId == "sorcerer");
        main.Hud!.SetBelfryStyle(true);
        var env = (Godot.Environment)Room.Environment.Duplicate();
        env.BackgroundColor = new("070d10");
        env.GlowIntensity = .55f;
        env.GlowHdrThreshold = .88f;
        env.AdjustmentSaturation = .88f;
        env.SsaoIntensity = 2.45f;
        env.AmbientLightColor = new("738999");
        env.AmbientLightEnergy = .255f;
        Room.CameraRig.Camera.Environment = env;
        _heroLight = Room.HeroLight.LightEnergy;
        _fill = Enemy.Fill.LightEnergy;
        Room.HeroLight.LightEnergy = .86f;
        Enemy.Fill.LightEnergy = .65f;
        Enemy.Ring.Transparency = .8f;
        Enemy.Ring.GetChild<MeshInstance3D>(0).Transparency = .8f;
        MouseFilter = MouseFilterEnum.Ignore;
        AddThemeStyleboxOverride("panel", new StyleBoxEmpty());
        var lines = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        AddChild(lines);
        foreach (var label in new[] { _title, _hint, _action })
        {
            lines.AddChild(label);
            label.HorizontalAlignment = HorizontalAlignment.Right;
            label.AddThemeColorOverride("font_outline_color", new Color(.015f,.012f,.01f,.9f));
            label.AddThemeConstantOverride("outline_size", 5);
            label.MouseFilter = MouseFilterEnum.Ignore;
            label.AddThemeFontSizeOverride("font_size", label == _title ? 18 : 14);
            label.AddThemeColorOverride("font_color", label == _title ? new Color("e6c594") : label == _action ? RoomHudTheme.MutedText : RoomHudTheme.Parchment);
        }
        StartFight(respawn: true);
    }

    private void StartFight(bool respawn)
    {
        Phase = Stage.Fighting;
        _recoverUntil = 0;
        _fight = new BelfryEncounter(Index);
        _warning.Hide();
        Enemy.Position = new(Center, 0, 0);
        _main.Combat!.StartEncounter(_fight.Preset, Foe.Model, Foe.Title, _fight.Life);
        BelfryCostumes.Dress(Enemy.MainModel);
        _furnace = Index == 2 ? new RogachMantle(Enemy.MainModel, _main.Assets!) : null;
        _foeShadow.Scale = Vector3.One * (Index == 2 ? 1.8f : 1.24f);
        _revision = _main.Training!.FightRevision;
        if (respawn) Room.PlaceHero(new(Center + 4, 0, 1.5f));
        Room.Hero.SnapFacing(Enemy.Position);
        FaceHero();
        RefreshHint();
    }

    private void RefreshHint()
    {
        bool pad = InputDevice.Gamepad;
        var key = (Index, Phase, pad, _main.Training!.State == null, GetViewportRect().Size, _main.Bar!.Modulate.A);
        if (_lastHint == key) return;
        _lastHint = key;
        _title.Text = $"Звонница   ·   {Index + 1} / 3   ·   {Foe.Room}";
        _hint.Text = Phase switch
        {
            Stage.Passage => "Ворота открыты. Идите по мосту ↖",
            Stage.Altar => "Встаньте в сияющий круг у алтаря ↖",
            Stage.Victory => "Этаж пройден   ·   «Наложение» I  +1",
            Stage.Defeat => "Вы пали. Повторить бой в этом зале?",
            Stage.Dying => "Зал зачищен",
            _ when _main.Training!.State == null => "Исправьте ошибки билда в меню.",
            _ when Index == 0 => "Сблизьтесь и атакуйте. Уходите из круга.",
            _ when Index == 1 => "Выйдите из круга до удара шамана.",
            _ => "Выйдите из круга до вспышки.",
        };
        _action.Text = Phase switch
        {
            Stage.Defeat => pad ? "A  Повторить     Start → Башня  Выйти" : "Enter  Повторить     F7  Выйти",
            Stage.Victory => pad ? "A  Вернуться в Башню" : "Enter  Вернуться в Башню",
            Stage.Fighting => pad ? "LB  Подойти    X  Удар    Start → Башня" : "F  Сблизиться     1–5  Навыки     F7  Выйти",
            _ => pad ? "Левый стик  Движение     Start → Башня" : "WASD или ЛКМ  Движение     F7  Выйти",
        };
        if (!pad && Index == 0 && Phase == Stage.Fighting)
            _action.Text += "     Меню у верхнего края";
        ResetSize();
        Position = new(GetViewportRect().Size.X - Size.X - 14, _main.Bar!.Size.Y * _main.Bar.Modulate.A + 16);
    }

    public bool Confirm()
    {
        if (Phase == Stage.Defeat) StartFight(respawn: true);
        else if (Phase == Stage.Victory)
        {
            _main.ToggleBelfry();
            _main.OpenTowerBoard();
        }
        else return false;
        return true;
    }

    public void Leave()
    {
        _main.Combat!.EncounterReach = null;
        SetProcess(false);
        _main.Hud!.SetBelfryStyle(false);
        _main.Bar!.Modulate = Colors.White;
        Room.CameraRig.Camera.Environment = null;
        Room.HeroLight.LightEnergy = _heroLight;
        Enemy.Fill.LightEnergy = _fill;
        Enemy.Ring.Transparency = Enemy.Ring.GetChild<MeshInstance3D>(0).Transparency = 0;
        _outfit?.QueueFree();
        _hall.QueueFree();
        QueueFree();
    }

    private bool WithinArena() => Hero.X <= Center + 6.8f && _main.Combat!.TargetOnScreen();

    public override void _Process(double delta)
    {
        var bar = _main.Bar!;
        bool menu = GetViewport().GetMousePosition().Y < bar.Size.Y + 6 || _main.BelfryInputBlocked ||
            (GetViewport().GuiGetFocusOwner() is { } focus && bar.IsAncestorOf(focus));
        bar.Modulate = Colors.White with { A = menu ? 1 : 0 };
        bool pause = _main.BelfryInputBlocked ||
            Phase is Stage.Victory or Stage.Defeat;
        if (pause != _paused)
        {
            _paused = pause;
            _main.Combat!.ReleaseAll();
            Room.ProcessMode = pause ? ProcessModeEnum.Disabled : ProcessModeEnum.Inherit;
        }
        RefreshHint();
        if (!pause) Advance(delta);
        _furnace?.Pulse(Phase == Stage.Dying ? (float)_fallTime * 2.2f :
            1.65f + (_fight.WindingUp ? Mathf.Pow((float)_fight.Progress, 2) * 4.1f : 0));
        _heroShadow.Position = Hero with { Y = .009f };
        _foeShadow.Visible = Enemy.Visible;
        _foeShadow.Position = Enemy.Position with { Y = .009f };
    }

    internal void Advance(double dt)
    {
        switch (Phase)
        {
            case Stage.Passage:
                if (Hero.X <= Center - 12) { Index++; StartFight(respawn: false); }
                return;
            case Stage.Altar:
                if (_fight.TryReward(_main.TowerBoard!.Wallet!, true, Hero.DistanceTo(new(23, 0, 0))))
                {
                    Phase = Stage.Victory;
                    _main.TowerBoard.ShowBelfryReward();
                    _main.Combat!.ReleaseAll();
                }
                return;
            case Stage.Dying:
                _fallTime -= dt;
                if (_fallTime <= 0)
                {
                    Enemy.WindingUp = false;
                    Enemy.Hide();
                    Enemy.Figures[0].Body.CollisionLayer = 0;
                    _hall.OpenGate(Index);
                    Phase = Index == 2 ? Stage.Altar : Stage.Passage;
                }
                return;
            case Stage.Fighting: break;
            default: return;
        }

        if (_main.Training!.State is not { } state) return;
        if (_main.Training.FightRevision != _revision) { StartFight(respawn: true); return; }
        if (state.Life <= 0 || state.TargetLife[0] <= 0)
        {
            _warning.Hide();
            Enemy.WindingUp = false;
            _main.Combat!.ReleaseAll();
            Phase = state.Life <= 0 ? Stage.Defeat : Stage.Dying;
            if (Phase == Stage.Dying)
            {
                Enemy.WindingUp = true; // Late hit reactions must not interrupt the collapse.
                _fallTime = Enemy.MainModel.IsStub ? 1.15 : Enemy.MainModel.ClipLength("belfry_fall") ?? 1.15;
                if (!Enemy.MainModel.IsStub)
                    Enemy.MainModel.Play("belfry_fall", blend: .09, restart: true);
            }
            return;
        }
        bool frozen = state.TargetAilments.Contains("freeze");
        _fight.Advance(state.Time, frozen);
        if (frozen) return;
        if (state.Time < _recoverUntil) return;
        if (!_fight.WindingUp) Enemy.WindingUp = false;
        if (_fight.WindingUp)
        {
            _charge.SetShaderParameter("progress", (float)_fight.Progress);
            if (_fight.Progress >= 1) ResolveStrike();
            return;
        }
        FaceHero();
        var distance = Hero.DistanceTo(Enemy.Position);
        bool cast = _fight.WantsCast(distance);
        if (!WithinArena()) { Play(DummyView.IdleClip); return; }
        if (!cast && distance > _fight.MeleeRange + .005f)
        {
            Enemy.Position = Enemy.Position.MoveToward(Hero, Mathf.Min(distance - _fight.MeleeRange, (float)dt * _fight.Speed));
            Play("zombie_walk");
        }
        else if (_fight.Ready)
        {
            _fight.BeginStrike(cast);
            _warning.Position = (cast ? Hero : Enemy.Position) + Vector3.Up * .065f;
            _warning.Scale = new(_fight.Radius, 1, _fight.Radius);
            _charge.SetShaderParameter("progress", 0f);
            _warning.Show();
            Enemy.WindingUp = true;
            var clip = cast ? "hero_cast" : "zombie_attack";
            var length = Enemy.MainModel.ClipLength(clip) ?? 1;
            Enemy.MainModel.Play(clip, speed: (float)(length * .7 / _fight.Windup), blend: .12, restart: true);
        }
        else Play(DummyView.IdleClip);
    }

    private void FaceHero()
    {
        var delta = Hero - Enemy.Position;
        if (delta.LengthSquared() > .001f) Enemy.Figures[0].Root.Basis = Basis.LookingAt(delta, Vector3.Up, true);
    }

    private void Play(string clip)
    {
        var model = Enemy.MainModel;
        if (model.CurrentClip != clip && model.CurrentClip != DummyView.ReactClip)
            model.Play(clip, blend: .16);
    }

    private void ResolveStrike()
    {
        // The impact pose is at 70% of the clip. Finish its recoil before locomotion.
        _recoverUntil = _main.Training!.State!.Time + _fight.Windup * .3 / .7;
        _warning.Hide();
        var spot = _warning.Position with { Y = 0 };
        Room.Effects.Impact(EffectKind.Physical, spot + Vector3.Up * .18f, false, false);
        var hit = _fight.ResolveStrike(Hero.DistanceTo(spot));
        if (hit <= 0) return;
        var training = _main.Training!;
        var life = training.State!.Life;
        training.EnemyStrike(hit);
        double damage = life - training.State!.Life;
        if (damage > 0)
        {
            Room.Numbers.Show(Hero + Vector3.Up * 2.1f, damage, EffectKind.Physical, false, false);
            _main.Combat!.HitStop();
        }
    }

    private void BuildWarning()
    {
        _hall.AddChild(_warning);
        _charge.Shader = new Shader { Code = """
            shader_type spatial;
            render_mode unshaded,blend_add,depth_draw_never;
            uniform float progress;
            void fragment() {
                vec2 p = (UV-.5)*2.24;
                float r = length(p);
                float a = atan(p.y,p.x);
                float curl = sin(17.*a+TIME*4.+sin(26.*a-r*9.));
                float ash = .5+.5*sin(a*79.+curl*1.7+sin(28.*a+TIME*5.)*2.);
                float edge = abs(r-.99);
                float rush = abs(r-progress);
                float flame = max(.0,1.-abs(r-.95)/(.081+.065*ash+.03*curl));
                float core = 1.-smoothstep(.0,.015,edge);
                float trail = exp(-rush*75.) * (.55+.45*ash);
                float sector = smoothstep(.87,.99,cos(12.*a))*exp(-abs(r-.899)*19.);
                ALBEDO = vec3(.92,.094,.018) * (.108*(1.-smoothstep(.93,1.,r))+flame*(.41+.34*ash))
                    + vec3(2.,.51,.1)*(core+trail+sector)*(.7+progress*.48);
                ALPHA = 1.;
            }
            """ };
        _warning.AddChild(new MeshInstance3D
        {
            Mesh = new PlaneMesh { Size = new(2.24f,2.24f) },
            MaterialOverride = _charge, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        });
    }
}
