using Godot;
using RepairGame.Core.Jobs;

// What somebody has left inside a device, and didn't want to talk about at the counter.
public partial class BenchView
{
    /// <summary>Lies on the part that gave up, until that part is taken out.</summary>
    private void DrawTrace()
    {
        var job = _repair.Job;
        if (job is not { IsLieFound: true, Lie: { } lie, FirstFault: { } type } || IsCovered || Device.Assembly.IsShieldOn
            || !Device.Assembly.IsInstalled(type) || IsInHand(type) || Device.GetComponent(type) is { HasFault: false } or { IsChanged: true })
            return;

        var trace = new PixelCanvas { Position = PartRect(type).GetCenter().Snapped(Vector2.One * PixelCanvas.Pixel) };
        _deviceLayer.AddChild(trace);
        switch (lie.Kind)
        {
            case LieKind.Tinkered: // a plaster, with a bear on it
                trace.Rotation = -0.35f;
                trace.Box(-25, -8, 50, 16, "#e8b890").Rect(-10, -6, 20, 12, "#f6dcc0");
                foreach (var x in new[] { -20, -15, 13, 18 })
                    trace.Rect(x, -3, 2, 2, "#b88860").Rect(x, 2, 2, 2, "#b88860");
                trace.Rect(-6, -4, 4, 4, "#8a5a3c").Rect(2, -4, 4, 4, "#8a5a3c").Rect(-4, -2, 8, 6, "#8a5a3c").Rect(-2, 0, 2, 2, "#1a1426").Rect(2, 0, 2, 2, "#1a1426");
                break;

            case LieKind.Water: // the edge of a puddle that has dried
                for (var i = 0; i < 44; i++)
                {
                    var turn = i * Mathf.Tau / 44;
                    var at = Vector2.FromAngle(turn) * (20 + 4 * Mathf.Sin(turn * 3) + 2 * Mathf.Sin(turn * 7)) * new Vector2(1.2f, 0.9f);
                    trace.Rect(Mathf.Snapped(at.X, 2), Mathf.Snapped(at.Y, 2), 2, 2, i % 5 == 0 ? "#f4eef8" : "#a8c0cc");
                }
                break;

            case LieKind.Dropped: // gravel, and a leaf
                for (var i = 0; i < 9; i++)
                {
                    var at = new Vector2(i * 37 % 48 - 24, i * 23 % 40 - 20);
                    var size = 4 + i % 3 * 2;
                    trace.Rect(at.X, at.Y, size, 4, "#6d688c").Rect(at.X, at.Y, size - 2, 2, "#b4b0cc");
                }
                trace.Rect(-6, -2, 10, 6, "#6f9a4c").Rect(-4, -4, 10, 6, "#8fc060").Rect(-6, 2, 12, 2, "#4a6e34").Rect(6, 0, 4, 2, "#4a6e34");
                break;
        }
    }
}
