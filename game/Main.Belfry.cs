using Dialoid.Game.Room;
using Dialoid.Game.Ui;
using Godot;

namespace Dialoid.Game;

public partial class Main
{
    internal BelfryRun? Belfry { get; private set; }
    private string _trainingPreset = "";
    private Vector3 _returnPoint;
    private float _returnZoom;
    internal bool BelfryInputBlocked => IsTowerOpen || Windows.WindowHasFocus || WindowHost.TextFieldFocused(GetViewport());

    private bool HandleBelfryInput(InputEvent input)
    {
        if (input is InputEventKey { Pressed: true, Echo: false } key &&
            (key.PhysicalKeycode == Key.F7 || key.Keycode == Key.F7) && !WindowHost.TextFieldFocused(GetViewport()))
        {
            ToggleBelfry();
            return true;
        }
        if (Belfry == null || BelfryInputBlocked) return false;
        if (!input.IsActionPressed("ui_accept")) return false;
        return Belfry.Confirm();
    }

    internal void ToggleBelfry()
    {
        if (TowerBoard?.Wallet == null || Room == null || Session == null) return;
        CloseTowerBoard();
        CloseAllWindows();
        Windows.FocusCombat();
        ClearHeldInput();
        GetViewport().GuiReleaseFocus();
        if (Belfry != null)
        {
            Belfry.Leave();
            Belfry = null;
            Room.ProcessMode = ProcessModeEnum.Inherit;
            Room.Dummy.Position = Room.DummySpot;
            Combat!.SetDummy(_trainingPreset);
            Room.CameraRig.Zoom = _returnZoom;
            Room.CameraRig.FramingOffset = Vector3.Zero;
            Room.PlaceHero(_returnPoint);
            Bar!.ShowTrainingOptions(true);
            TowerBoard.BelfryButton.Text = "Звонница  F7";
            return;
        }

        // Empty sandbox sessions have no actions on their bar. Preserve every assigned slot and weapon.
        var build = Session.Build;
        if (build.Slots.Count == 0)
        {
            bool mage = build.ClassId == "sorcerer";
            if (build.WeaponId == null) Session.SetWeapon(mage ? "wand" : "sword");
            Session.SetSlotSkill(0, mage ? "spark" : "cleave");
            Session.SetSkillLevel(0, 1);
        }
        if (!Training!.Running)
        {
            Room.Hero.ShowRefusal("Исправьте ошибки билда перед входом");
            return;
        }
        _trainingPreset = Training.DummyId;
        _returnPoint = Room.Hero.Position;
        _returnZoom = Room.CameraRig.Zoom;
        Room.CameraRig.Zoom = 11.6f;
        Room.CameraRig.FramingOffset = new(-.7f, 0, -.7f);
        Bar!.ShowTrainingOptions(false);
        TowerBoard.BelfryButton.Text = "Покинуть Звонницу  F7";
        Belfry = new BelfryRun { Name = "Belfry" };
        AddChild(Belfry);
        MoveChild(Belfry, Windows.GetIndex());
        Belfry.Begin(this);
    }
}
