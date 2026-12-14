using Dialoid.Core.Tower;
using Dialoid.Game.Room;
using Godot;
using Phase = Dialoid.Game.Room.BelfryRun.Stage;

namespace Dialoid.Game;

public partial class SelfTest
{
    // Run in a separate process with --fixed-fps 30. Real physics, held slots and enemy
    // damage, including one deliberate loss. No direct writes to HP or gate state.
    private async Task BelfryRoute()
    {
        var session = _main.Session!;
        var saved = session.ExportCode();
        var board = _main.TowerBoard!;
        var wallet = board.Wallet!;
        int initial = wallet.CountUsable("imbue", 1);
        var driver = _main.Combat!;
        var training = _main.Training!;
        var hero = Room.Hero;
        var trainingLight = Room.HeroLight.LightEnergy;
        var trainingSky = Room.CameraRig.Camera.Environment;
        var originalSize = _main.GetTree().Root.Size;
        var frames = System.Environment.GetEnvironmentVariable("DIALOID_BELFRY_FRAMES");
        int recording = 0, number = 0;
        void Record()
        {
            if (frames == null || recording == 0) return;
            using var image = _main.GetViewport().GetTexture().GetImage();
            image.SaveJpg(Path.Combine(frames, $"{recording}-{number++:D4}.jpg"), .94f);
        }
        void Tap(Key key)
        {
            foreach (bool pressed in new[] { true, false })
                _main.GetViewport().PushInput(new InputEventKey { Keycode = key, PhysicalKeycode = key, Pressed = pressed }, true);
        }
        async Task Capture(string name)
        {
            if (_screenshotDir != null) await Shot("belfry-" + name, full: true);
        }
        try
        {
            _main.CloseAllWindows();
            if (!string.IsNullOrEmpty(frames))
            {
                Directory.CreateDirectory(frames);
                RenderingServer.FramePostDraw += Record;
            }
            if (_screenshotDir != null) DisplayServer.WindowSetSize(new(1600, 900));
            // The first viewport resize changes the legal orthographic range. Record
            // the training zoom after CameraRig has followed the hero at this aspect.
            await Settle();
            var trainingZoom = Room.CameraRig.Zoom;
            if (System.Environment.GetEnvironmentVariable("DIALOID_BELFRY_POSES") is { Length: >0 } path)
                WriteWardenPoses(path);
            Tap(Key.F6);
            await Settle();
            Check(_main.IsTowerOpen && board.BelfryButton.IsVisibleInTree() &&
                !board.BelfryButton.Disabled, "в Башне нет доступной кнопки Звонницы");
            board.SelectInventory(board.Inventory!.Groups(1).First(g => g.TypeId == "waves").Id);
            board.SelectFloor(0);
            Check(board.InstallSelectedActivity() == TowerRefusal.None, "не удалось собрать маршрут перед входом");
            var route = board.Assembly!.Spec.Floors.ToArray();
            await Settle();
            await Capture("tower-entry");
            board.BelfryButton.EmitSignal(BaseButton.SignalName.Pressed);
            Check(_main.Belfry != null && !_main.IsTowerOpen, "нет входа в Звонницу");
            var run = _main.Belfry!;
            async Task Until(Func<bool> done, string reason, int limit = 1800)
            {
                for (int i = 0; i < limit && !done(); i++) await NextFrame();
                Check(done(), $"{reason} · зал {run.Index} {run.Phase} {hero.Position} враг {Room.Dummy.Position} " +
                    $"HP {training.State?.Life}/{training.State?.TargetLife[0]}");
            }
            await Settle();
            await Capture("entrance");
            Check(Room.CameraRig.Camera.Environment != trainingSky &&
                Room.CameraRig.FramingOffset != Vector3.Zero, "не применены свет и камера Звонницы");
            Check(training.State != null && session.GetSlot(0)?.SkillId == "cleave", "стартовый навык");
            _main.OpenTowerBoard();
            await Settle();
            Check(board.BelfryButton.Text.Contains("Покинуть"), "нет действия выхода из Звонницы");
            var pauseTime = training.State!.Time;
            await Settle();
            Check(training.State.Time == pauseTime, "бой идёт под экраном Башни");
            _main.CloseTowerBoard();
            _main.Windows.FocusBar();
            await Settle();
            var barTime = training.State.Time;
            await Settle();
            Check(training.State.Time == barTime, "бой идёт при выборе окна с верхней панели");
            _main.Windows.FocusCombat();
            _main.OpenWindow(Ui.WindowIds.Meter);
            await Until(() => training.State.Time > barTime, "измеритель остановил бой", 12);
            _main.CloseAllWindows();
            await Until(() => run.Warning, "рубака не замахнулся");
            training.SetMode(training.Mode, training.Seed + 1);
            await Settle();
            Check(!run.Warning && training.State!.Time < .2, "смена сида не сбросила замах");
            await Until(() => run.Warning, "после смены сида противник не начал новую атаку", 58);
            training.SetMode(training.Mode, training.Seed - 1);
            await Until(() => run.Phase == Phase.Defeat, "рубака не побеждает бездействующего героя", 4500);
            Check(wallet.CountUsable("imbue", 1) == initial, "награда за поражение");
            await Capture("defeat");
            Tap(Key.Enter);
            await Settle();
            Check(run.Phase == Phase.Fighting, "не удалось повторить бой");
            for (int hall = 0; hall < 3; hall++)
            {
                Check(run.Index == hall && run.Phase == Phase.Fighting, "переход в зал");
                Check(!Room.DummyModel.IsStub && Room.DummyModel.ClipLength("zombie_walk") > 0, "нет модели или анимации");
                var actor = Room.DummyModel;
                Check(actor.ClipLength("belfry_fall") > 1 && actor.ClipLength("hero_cast") == 1 &&
                    actor.ClipLength("zombie_attack") == 1, "отсутствует хореография боя");
                if (hall == 2)
                    Check(actor.Meshes.Any(m => m.Mesh?.GetSurfaceCount() == 5), "не загружена броня Стража");
                if (hall == 1 && _screenshotDir != null) DisplayServer.WindowSetSize(new(1280, 720));
                if (hall == 2 && _screenshotDir != null) DisplayServer.WindowSetSize(new(1600, 900));
                driver.ApproachDummy(0);
                number = 0;
                recording = hall + 1;
                await Until(() => driver.HeroDistance() < 1.5, "сближение с монстром");
                if (hall == 0)
                {
                    var hp = training.State!.TargetLife[0];
                    Check(driver.PressSlot(1).Accepted, "отказ на короткое нажатие");
                    driver.ReleaseSlot(1);
                    await Until(() => training.State!.TargetLife[0] < hp, "пропал короткий удар", 30);
                    Check(training.State!.HeldSlot == null, "залипло нажатие");
                }
                bool captured = false;
                for (int frame = 0; frame < 6000 && run.Phase == Phase.Fighting; frame++)
                {
                    if (run.Warning && !captured && actor.Player!.CurrentAnimationPosition >= .20)
                    {
                        await Capture($"hall-{hall + 1}");
                        captured = true;
                    }
                    if (hall == 2 && run.Warning)
                    {
                        driver.ReleaseSlot(1);
                        var away = (hero.Position - Room.Dummy.Position).Normalized();
                        hero.MoveTo(hero.Position + away * 4, true);
                    }
                    else if (driver.HeroDistance() > 1.55) driver.ApproachDummy(0);
                    else if (training.State?.HeldSlot == null) driver.PressSlot(1);
                    await NextFrame();
                }
                driver.ReleaseSlot(1);
                Check(actor.CurrentClip == "belfry_fall", "нет анимации гибели");
                Check(run.Phase == Phase.Dying, $"бой {hall} · {run.Phase}, герой {hero.Position} {training.State?.Life} " +
                    $"цель {Room.Dummy.Position} {training.State?.TargetLife[0]}");
                await Until(() => !Room.Dummy.Visible, "цель после гибели");
                recording = 0;
                GD.Print($"SELFTEST bell hall {hall + 1} recorded {number} frames");
                float x = 64 - hall * 18;
                hero.MoveTo(new(x, 0, 0), true);
                await Until(() => hero.Position.DistanceTo(new(x, 0, 0)) < .25, "центр зала");
                if (hall < 2)
                {
                    hero.MoveTo(new(x - 15, 0, 0), true);
                    await Until(() => hero.Position.X < x - 6, "подход к мосту");
                    if (hall == 0) await Capture("bridge");
                    await Until(() => run.Index == hall + 1, "проход через ворота");
                }
            }
            Check(wallet.CountUsable("imbue", 1) == initial, "награда до алтаря");
            hero.MoveTo(new(23, 0, 0), true);
            await Until(() => run.Phase == Phase.Victory, "алтарь");
            await Settle();
            await Capture("victory");
            Check(wallet.CountUsable("imbue", 1) == initial + 1, "сумма награды");
            Tap(Key.Enter);
            await Settle();
            Check(_main.Belfry == null && _main.IsTowerOpen, "возврат в Башню");
            Check(board.Assembly.Spec.Rank == 1 && board.Assembly.Spec.Floors.Count == route.Length &&
                route.Zip(board.Assembly.Spec.Floors).All(pair => SameFloor(pair.First, pair.Second)),
                "после Звонницы изменился маршрут");
            var reward = board.FindChild("Currency_imbue", true, false)!.GetNode<Label>("Count");
            Check(board.StatusText.Contains("Звонница пройдена") && reward.Text == (initial + 1).ToString(),
                "Башня не отобразила награду за Звонницу");
            Check(Room.Dummy.EncounterName == null && Room.Dummy.Visible, "возврат манекена");
            Check(Room.CameraRig.Camera.Environment == trainingSky && Room.CameraRig.FramingOffset == Vector3.Zero,
                "окружение или смещение Звонницы остались в тренировке");
            Check(Mathf.IsEqualApprox(Room.CameraRig.Zoom, trainingZoom),
                $"масштаб {Room.CameraRig.Zoom} вместо {trainingZoom}, минимум {Room.CameraRig.MinZoom}");
            Check(Mathf.IsEqualApprox(Room.HeroLight.LightEnergy, trainingLight),
                $"свет героя {Room.HeroLight.LightEnergy} вместо {trainingLight}");
            Check(_main.Bar!.Modulate.A == 1 && Room.Dummy.Ring.Transparency == 0,
                $"панель {_main.Bar.Modulate.A}, кольцо {Room.Dummy.Ring.Transparency}");
            await Capture("return");
            _main.CloseTowerBoard();
            session.SetClass("sorcerer");
            session.SetWeapon(null);
            Tap(Key.F7);
            await Settle();
            Check(_main.Belfry != null && session.GetSlot(0)?.SkillId == "spark", "повторный вход чародеем");
            Check(driver.PressSlot(1).Accepted, "первое заклинание чародея");
            Room.PlaceHero(new(71, 0, 0));
            await Settle();
            Check(training.State?.HeldSlot == null && !driver.PressSlot(1).Accepted, "атака за пределами зала");
            Tap(Key.F7);
            await Settle();
            Check(_main.Belfry == null && Room.Dummy.Visible, "выход F7");
        }
        finally
        {
            if (!string.IsNullOrEmpty(frames)) RenderingServer.FramePostDraw -= Record;
            if (_main.Belfry != null) _main.ToggleBelfry();
            _main.CloseTowerBoard();
            if (wallet.CountUsable("imbue", 1) > initial) wallet.TrySpend("imbue", 1, 1);
            session.Import(saved);
            if (_screenshotDir != null) DisplayServer.WindowSetSize(originalSize);
            await Settle();
        }
    }
}
