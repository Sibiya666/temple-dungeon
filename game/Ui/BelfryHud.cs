using Dialoid.Game.Ui.Art;
using Godot;

namespace Dialoid.Game.Ui.Hud;

// Keep the level's transient presentation separate from common slot and plate data binding.
public partial class SkillSlotView
{
    internal void StyleEmptySlot(bool enabled)
    {
        var empty = enabled && _empty == true;
        _name.SelfModulate = empty ? Colors.Transparent : Colors.White;
        _inner.Modulate = empty && BlinkLeft <= 0 ? new Color(1, 1, 1, .58f) : Colors.White;
    }
}

public partial class TargetPlateView
{
    private StyleBox? _roomPanel;

    internal void SetBelfryStyle(bool enabled)
    {
        foreach (var border in _name.GetChildren().OfType<RoomHudDecoration>())
            if (border.Follow == this) border.SelfModulate = enabled ? Colors.Transparent : Colors.White;

        if (enabled)
        {
            _roomPanel = GetThemeStylebox("panel");
            AddThemeStyleboxOverride("panel", new StyleBoxEmpty
            {
                ContentMarginLeft = 13, ContentMarginRight = 13, ContentMarginBottom = 3,
            });
            _name.AddThemeColorOverride("font_outline_color", new Color("07090bf0"));
            _name.AddThemeConstantOverride("outline_size", 5);
            _life.Draw -= DrawLife;
            _life.Draw += DrawBelfryLife;
        }
        else
        {
            AddThemeStyleboxOverride("panel", _roomPanel!);
            _roomPanel = null;
            _name.RemoveThemeColorOverride("font_outline_color");
            _name.RemoveThemeConstantOverride("outline_size");
            _life.Draw -= DrawBelfryLife;
            _life.Draw += DrawLife;
        }
        _life.QueueRedraw();
    }

    // The label, rank, effects and overflow button stay in their normal containers. Only
    // the enamel strip and its iron end pieces replace the default rectangular gauge.
    private void DrawBelfryLife()
    {
        if (Data is not { } target) return;
        var width = _life.Size.X;
        var mid = _life.Size.Y * .5f;
        var fill = (width - 2) * LifeFraction(target);
        _life.DrawRect(new Rect2(-1, mid - 7, width + 2, 14), new Color("060709"));
        _life.DrawRect(new Rect2(0, mid - 6, width, 12), new Color("23171a"));
        if (fill > 0)
        {
            _life.DrawRect(new Rect2(1, mid - 5, fill, 10), new Color("64131a"));
            _life.DrawRect(new Rect2(1, mid - 4, fill, 6), new Color("a92422"));
            _life.DrawRect(new Rect2(1, mid - 4, fill, 1), new Color("dc7156"));
        }
        _life.DrawLine(new(0, mid - 6), new(width, mid - 6), RoomHudTheme.LitBronze);
        _life.DrawLine(new(0, mid + 6), new(width, mid + 6), RoomHudTheme.Bronze);
        DrawFinial(0, mid, -1);
        DrawFinial(width, mid, 1);
    }

    private void DrawFinial(float x, float y, int side)
    {
        Vector2 At(float dx, float dy) => new(x + side * dx, y + dy);
        Vector2[] rim = [At(-2, -8), At(4, -4), At(12, 0), At(4, 4), At(-2, 8), At(1, 0)];
        _life.DrawColoredPolygon(rim, RoomHudTheme.Stone);
        _life.DrawPolyline([.. rim, rim[0]], RoomHudTheme.Bronze, 1, true);
        _life.DrawPolyline([rim[0], rim[1], rim[2]], RoomHudTheme.MutedText, 1, true);
        _life.DrawColoredPolygon([At(2, 0), At(4, -2), At(8, 0), At(4, 2)], RoomHudTheme.LitBronze);
    }
}
