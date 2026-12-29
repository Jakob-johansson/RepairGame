using System.Collections.Generic;
using System.Linq;
using Godot;
using RepairGame.Core.Devices;
using RepairGame.Core.Repairs;

/// <summary>
/// Repair by hand, only for watches: screws so small that they are turned round and round below a magnifying glass,
/// a seal that has to sit right all the way around, and a glass of water that tells if it does. All positions are in mat pixels.
/// </summary>
public partial class BenchView
{
    private static readonly Vector2 WatchCenter = new(132, 150);
    private static readonly Rect2 WatchGlass = new(20, 38, 224, 224);
    private static readonly Rect2 WatchBody = new(64, 82, 136, 136);
    private static readonly Rect2 WatchKnob = new(198, 138, 16, 26);

    private static readonly Rect2 WatchWater = new(268, 116, 84, 124);
    private static readonly Rect2 WatchMirror = new(372, 72, 84, 124);
    private static readonly Rect2 WatchSeals = new(396, 30, 64, 52);

    // The battery comes after the screen, because it lies on top of it.
    private static readonly Dictionary<ComponentType, BigPart> WatchParts = new()
    {
        [ComponentType.Crown] = new(new Rect2(186, 136, 28, 28), new Vector2(276, 262)),
        [ComponentType.Screen] = new(new Rect2(80, 98, 104, 104), new Vector2(356, 174)),
        [ComponentType.Battery] = new(new Rect2(100, 118, 64, 64), new Vector2(262, 178)),
        [ComponentType.Sensor] = new(new Rect2(256, 24, 124, 124))
    };

    private static readonly BigLayout WatchLayout = new("watch", WatchBody, WatchKnob,
        new Rect2(WatchCenter - Vector2.One * 46, Vector2.One * 92), WatchParts, new Vector2(8, 10));

    // --- How it feels ---

    /// <summary>In screen pixels: how far from a tiny screw the mouse still turns it.</summary>
    private const float TinyScrewReach = 40f;

    private const float SealRadius = 58 * PixelScale;
    private const float SealReach = 13f;
    private const int SealSpotCount = 24;

    /// <summary>How far the old seal can be pulled before it lets go.</summary>
    private const float SealStretch = 74f;

    private const float DipSeconds = 2.2f;

    private static readonly Color OldSealColor = new("#3a2f3c");
    private static readonly Color NewSealColor = new("#7ad0c0");

    private readonly bool[] _isSealDown = new bool[SealSpotCount];
    private bool _isPullingSeal;
    private bool _isCarryingSeal;
    private bool _isPressingSeal;
    private bool _isWatchLifted;
    private float _dipped;
    private float _turnedWrong;

    // Kept in fields, or they are freed while they are shown.
    private Texture2D? _smallWatch;
    private Texture2D? _waterPicture;

    private bool IsWatch => Device.Model.IsWatch;

    private static Vector2 WatchMiddle => MatPoint(WatchCenter.X, WatchCenter.Y);

    /// <summary>The Pomelo has eight corners, like its case. See WATCHES in bench.py.</summary>
    private float SealRadiusAt(float turn)
    {
        if (Device.Model != DeviceCatalog.PomeloWink)
            return SealRadius;

        const float part = Mathf.Tau / 8;
        return SealRadius * Mathf.Min(1, 1.03f * Mathf.Cos(part / 2) / Mathf.Cos(Mathf.PosMod(turn + part / 2, part) - part / 2));
    }

    private bool IsOverSeal => Mathf.Abs(_pointer.DistanceTo(WatchMiddle) - SealRadiusAt((_pointer - WatchMiddle).Angle())) < SealReach;

    private bool IsWatchOn => Device.Assembly.IsClosed
        && !Device.GetComponent(ComponentType.Battery).IsFaulty && !Device.GetComponent(ComponentType.Screen).IsFaulty;

    // --- The pictures ---

    private void DrawWatch()
    {
        var assembly = Device.Assembly;
        AddArt(WatchGlass, "watch_glass", (c, w, h) => c.Ellipse(w / 2, h / 2, w / 2, h / 2, new Color("#5a8ab8")));
        if (!_isWatchLifted)
            AddArt(WatchGlass, "watch_strap", (c, w, h) => c.Rect(w * 0.3f, 0, w * 0.4f, h, "#33405e"));

        if (IsCovered)
        {
            if (!_isWatchLifted)
            {
                AddArt(WatchParts[ComponentType.Crown].Slot, "watch_crown", PartArt(ComponentType.Crown));
                AddArt(WatchBody, "watch_closed", DrawWatchBack);
            }
            if (assembly.IsClosed)
                DrawWatchCorner();
        }
        else
        {
            AddArt(WatchBody, "watch_frame", (c, w, h) => c.Ellipse(w / 2, h / 2, w / 2, h / 2, new Color("#4f7fb0")).Ellipse(w / 2, h / 2, w * 0.38f, h * 0.38f, new Color("#1e1a32")));
            foreach (var (type, part) in WatchParts)
                DrawBigPart("watch", type, part);
            AddArt(WatchSeals, "watch_seals", (c, w, h) => c.Box(0, 0, w, h, "#b4b0cc"));
        }

        AddArt(new Rect2(WatchCenter - new Vector2(136, 116), new Vector2(252, 268)), "watch_loupe", (_, _, _) => { });
    }

    /// <summary>What can be done with it when it's shut: see its face in the mirror, and dip it.</summary>
    private void DrawWatchCorner()
    {
        AddArt(WatchWater, "watch_water", (c, w, h) => c.Box(0, 0, w, h, "#4a86c8"));
        AddArt(WatchMirror, "watch_mirror", (c, w, h) => c.Box(0, 0, w, w, "#d9a850").Rect(w / 2 - 4, w, 8, h - w, "#d9a850"));
        if (_isWatchLifted)
            return;

        var place = new Rect2(WatchMirror.Position + new Vector2(14, 14), new Vector2(56, 56));
        var face = AddArt(place, IsWatchOn ? "watch_face_on" : "watch_face", (c, w, h) => c.Ellipse(w / 2, h / 2, w / 2, h / 2, new Color("#17142a")));
        AddCracks(face);

        // Water on the inside turns to fog on the glass.
        if (Device.GetComponent(ComponentType.Sensor).Need != FaultType.Leaking || Device.Assembly.Seal != SealState.Old)
            return;
        var fog = new PixelCanvas { Modulate = new Color(1, 1, 1, 0.5f) };
        face.AddChild(fog);
        fog.Ellipse(face.Size.X / 2, face.Size.Y / 2 + 4, 20, 18, new Color("#b4cce0")).Ellipse(face.Size.X / 2, face.Size.Y / 2 + 10, 14, 10, new Color("#dcecf4"));
        foreach (var x in new[] { -10, 2, 12 }) // it runs down
            fog.Rect(face.Size.X / 2 + x, face.Size.Y / 2 - 6, 2, 16, "#5a7a9c");
    }

    private static void DrawWatchBack(PixelCanvas c, float w, float h) =>
        c.Ellipse(w / 2, h / 2, w / 2, h / 2, new Color("#4f7fb0")).Ellipse(w / 2, h / 2, w * 0.2f, h * 0.2f, new Color("#17142a"));

    // --- The mouse ---

    /// <summary>True when the click belonged to something that only watches have.</summary>
    private bool TryPressWatch()
    {
        if (!IsWatch || Device.Assembly.IsCoverOn)
            return false;

        if (Device.Assembly.IsClosed)
            return _selectedTool is null && TryLiftWatch();

        if (_selectedTool == Tool.PryTool)
        {
            if (!IsOverSeal || Device.Assembly.Seal != SealState.Old)
                return false;
            _isPullingSeal = true;
            Session.Sounds.Play("pry");
            return true;
        }

        if (_selectedTool is not null)
            return false;

        if (FromMat(WatchSeals).HasPoint(_pointer))
        {
            _isCarryingSeal = true;
            Session.Sounds.Play("pick_up");
            return true;
        }

        if (!IsOverSeal || Device.Assembly.Seal != SealState.Loose)
            return false;
        _isPressingSeal = true;
        PressSealAt(_pointer);
        return true;
    }

    private bool TryLiftWatch()
    {
        if (!BodyRect.HasPoint(_pointer))
            return false;

        _isWatchLifted = true;
        _dipped = 0;
        Session.Sounds.Play("pick_up");
        RefreshDevice();
        return true;
    }

    private void ReleaseWatch()
    {
        if (_isCarryingSeal && _pointer.DistanceTo(WatchMiddle) < SealRadius + 20)
        {
            System.Array.Clear(_isSealDown);
            Finish(_repair.LaySeal(), "rubber");
        }

        StopWatchGestures();
    }

    private void StopWatchGestures()
    {
        _isPullingSeal = _isCarryingSeal = _isPressingSeal = false;
        _dipped = _turnedWrong = 0;
        if (!_isWatchLifted)
            return;

        _isWatchLifted = false;
        RefreshDevice();
    }

    /// <summary>True when moving the mouse did something to a watch.</summary>
    private bool MoveOnWatch(Vector2 before)
    {
        if (!IsWatch)
            return false;

        if (_selectedTool == Tool.Screwdriver && (HasScrewsLeft || AreScrewsGoingIn))
            TurnTinyScrews(before);
        else if (_isPressingSeal)
            PressSealAt(_pointer);
        else if (_isPullingSeal && _pointer.DistanceTo(_pressedAt) > SealStretch)
        {
            StopWatchGestures();
            FinishWithTool(_repair.LiftSeal(), "rubber");
        }
        else
            return false;
        return true;
    }

    /// <summary>The mouse goes around the screw: against the clock to loosen it, and with the clock to fasten it.</summary>
    private void TurnTinyScrews(Vector2 before)
    {
        var nearest = Enumerable.Range(0, ScrewCount).Where(i => _turned[i] < 1).OrderBy(i => ScrewSpot(i).DistanceTo(_pointer)).First();
        var center = ScrewSpot(nearest);
        if (center.DistanceTo(_pointer) > TinyScrewReach || _pointer.DistanceTo(center) < 3 || before.DistanceTo(center) < 3)
            return;

        var angle = (before - center).AngleTo(_pointer - center);
        var forward = AreScrewsGoingIn ? angle : -angle;
        _turned[nearest] = Mathf.Clamp(_turned[nearest] + forward / Mathf.Tau, 0, 1);
        if (forward > 0)
        {
            _turnedWrong = 0;
            PlayWhileWorking("tick", 0.09f);
        }
        else if (_turned[nearest] <= 0 && (_turnedWrong -= forward) > Mathf.Tau * 0.75f)
        {
            _turnedWrong = 0;
            Say(AreScrewsGoingIn ? "That's out. With the clock to fasten it." : "That only makes it tighter. Against the clock!");
        }

        if (_turned[nearest] < 1)
            return;
        Session.Sounds.Play("screw_done");
        FinishScrews();
    }

    private void PressSealAt(Vector2 point)
    {
        if (!IsOverSeal)
            return;

        var spot = Mathf.PosMod(Mathf.RoundToInt((point - WatchMiddle).Angle() / Mathf.Tau * SealSpotCount), SealSpotCount);
        for (var i = -1; i <= 1; i++)
            _isSealDown[Mathf.PosMod(spot + i, SealSpotCount)] = true;
        PlayWhileWorking("rubber", 0.22f);
        if (!_isSealDown.All(isDown => isDown))
            return;

        _isPressingSeal = false;
        Finish(_repair.PressSeal(), "right");
    }

    // --- Every frame ---

    private static Rect2 WaterRect => FromMat(new Rect2(WatchWater.Position + new Vector2(4, 24), WatchWater.Size - new Vector2(8, 30)));

    private bool IsInWater => _isWatchLifted && WaterRect.HasPoint(_pointer);

    private void ProcessWatch(float delta)
    {
        if (!IsWatch || !IsInWater)
            return;

        if (_dipped <= 0)
            Session.Sounds.Play("splash");
        _dipped += delta;
        var isLeaking = Device.GetComponent(ComponentType.Sensor).Need == FaultType.Leaking;
        if (isLeaking && _dipped > 0.4f)
            PlayWhileWorking("bubbles", 0.7f);
        if (_dipped < DipSeconds)
            return;

        _isHolding = false;
        StopWatchGestures();
        Finish(_repair.Dip(), Device.IsWorking ? "right" : "snap");
    }

    // --- Drawing ---

    private void DrawWatchWork(float pulse)
    {
        if (!IsWatch)
            return;

        if (_selectedTool == Tool.Screwdriver && (HasScrewsLeft || AreScrewsGoingIn))
            DrawTurnArrows(pulse);

        if (!IsCovered)
            DrawSealWork(pulse);
        if (_isWatchLifted)
            DrawDipping();
    }

    /// <summary>An arrow around the screw that is closest, in the direction it has to be turned.</summary>
    private void DrawTurnArrows(float pulse)
    {
        var left = Enumerable.Range(0, ScrewCount).Where(i => _turned[i] < 1).ToList();
        if (left.Count == 0)
            return;

        var center = ScrewSpot(left.MinBy(i => ScrewSpot(i).DistanceTo(_pointer)));
        var way = AreScrewsGoingIn ? 1 : -1;
        var start = Seconds * 1.6f * way;
        const float radius = 20;
        for (var i = 0; i < 24; i++)
            DrawDot(center + Vector2.FromAngle(start - way * i * 0.17f) * radius, HintColor with { A = (0.55f + 0.45f * pulse) * (1 - i / 26f) });

        var tip = center + Vector2.FromAngle(start) * radius;
        var along = Vector2.FromAngle(start + way * Mathf.Pi / 2);
        for (var i = 0; i < 4; i++)
            foreach (var side in new[] { -1, 1 })
                DrawDot(tip + along * (4 - i * 2) + along.Orthogonal() * side * i * 2, HintColor);
    }

    private void DrawSealWork(float pulse)
    {
        var seal = Device.Assembly.Seal;
        if (seal == SealState.Old)
        {
            var pull = _isPullingSeal ? _pointer - _pressedAt : Vector2.Zero;
            DrawSeal(OldSealColor, pull, (_pressedAt - WatchMiddle).Angle(), isLoose: false);
        }
        else if (seal is SealState.Loose or SealState.Pressed)
        {
            DrawSeal(NewSealColor, Vector2.Zero, 0, isLoose: seal == SealState.Loose);
        }

        if (_selectedTool == Tool.PryTool && seal == SealState.Old && !_isPullingSeal
            || _isCarryingSeal || (seal == SealState.Gone && _selectedTool is null) || (seal == SealState.Loose && _selectedTool is null && !_isPressingSeal))
            DrawSealGuide(pulse);

        if (_isCarryingSeal)
        {
            // Below the magnifying glass everything is bigger.
            var isBelowGlass = _pointer.DistanceTo(WatchMiddle) < WatchGlass.Size.X / 2 * PixelScale;
            DrawSealRing(_pointer, isBelowGlass ? 1 : 0.32f, NewSealColor);
        }
        else if (seal == SealState.Gone && _selectedTool is null)
        {
            DrawFrame(FromMat(WatchSeals), HintColor with { A = 0.4f + 0.6f * pulse });
        }
    }

    private void DrawSealGuide(float pulse)
    {
        for (var step = 0; step < 150; step++)
        {
            var turn = step * Mathf.Tau / 150;
            if (IsOnDash(turn * SealRadius) && !(Device.Assembly.Seal == SealState.Loose && _isSealDown[SealSpotOf(turn)]))
                DrawDot(WatchMiddle + Vector2.FromAngle(turn) * (SealRadiusAt(turn) + 8), HintColor with { A = 0.4f + 0.5f * pulse });
        }
    }

    private static int SealSpotOf(float turn) => Mathf.PosMod(Mathf.RoundToInt(turn / Mathf.Tau * SealSpotCount), SealSpotCount);

    private void DrawSealRing(Vector2 center, float size, Color color)
    {
        var steps = Mathf.CeilToInt(240 * size) + 40;
        for (var pass = 0; pass < 2; pass++) // the shadow first
            for (var i = 0; i < steps; i++)
            {
                var turn = i * Mathf.Tau / steps;
                var at = center + Vector2.FromAngle(turn) * SealRadiusAt(turn) * size;
                DrawDot(pass == 0 ? at + new Vector2(2, 4) : at, pass == 0 ? GuideShadow with { A = 0.4f } : color, Dot * 2);
            }
    }

    /// <summary>The seal in its groove. The part that is pulled comes along, and a new one bulges where nobody has pressed it down.</summary>
    private void DrawSeal(Color color, Vector2 pull, float pulledAt, bool isLoose)
    {
        const int steps = 260;
        for (var pass = 0; pass < 3; pass++)
            for (var i = 0; i < steps; i++)
            {
                var turn = i * Mathf.Tau / steps;
                var bulge = isLoose && !_isSealDown[SealSpotOf(turn)] ? 3 + 3 * Mathf.Sin(turn * 9) : 0;
                var near = Mathf.Max(0, 1 - Mathf.Abs(Mathf.AngleDifference(turn, pulledAt)) / 1.1f);
                var at = WatchMiddle + Vector2.FromAngle(turn) * (SealRadiusAt(turn) + bulge) + pull * near * near;
                var isRaised = bulge > 0 || pull.Length() * near > 3;
                if (pass == 0)
                    DrawDot(at + (isRaised ? new Vector2(3, 5) : new Vector2(0, 2)), GuideShadow with { A = 0.45f }, Dot * 2);
                else if (pass == 1)
                    DrawDot(at, color, Dot * 2);
                else if (at.X + at.Y < WatchMiddle.X + WatchMiddle.Y + 30)
                    DrawDot(at, color.Lightened(0.4f));
            }
    }

    private void DrawDipping()
    {
        _smallWatch ??= FindDevicePicture(Device.Model, "watch_small") is { } path ? Files.Load<Texture2D>(path) : null;
        var size = new Vector2(44, 100) * 1.1f;
        var sway = IsInWater ? Mathf.Sin(Seconds * 5) * 2 : 0;
        if (_smallWatch is not null)
            _hands.DrawTextureRect(_smallWatch, new Rect2(_pointer - size / 2 + new Vector2(sway, 0), size), false);
        if (_pointer.X < FromMat(WatchWater).Position.X - 30)
            return;

        // The water is in front of everything that is in it.
        _waterPicture ??= FindDevicePicture(Device.Model, "watch_water") is { } water ? Files.Load<Texture2D>(water) : null;
        if (_waterPicture is not null)
            _hands.DrawTextureRect(_waterPicture, FromMat(WatchWater), false, new Color(1, 1, 1, 0.8f));
        if (!IsInWater || Device.GetComponent(ComponentType.Sensor).Need != FaultType.Leaking)
            return;

        for (var i = 0; i < 14; i++)
        {
            var age = Mathf.PosMod(Seconds * (0.7f + i % 3 * 0.2f) + i * 0.23f, 1);
            var at = new Vector2(_pointer.X + (i * 11 % 34 - 17) + Mathf.Sin(age * 9 + i) * 3, Mathf.Lerp(_pointer.Y, WaterRect.Position.Y, age));
            DrawDot(at, new Color("#e8f8ff", 0.9f), i % 3 == 0 ? Dot * 3 : Dot * 2);
            DrawDot(at + new Vector2(Dot, Dot), new Color("#9fd4f4"));
        }
    }

    // --- Hints ---

    /// <summary>What to do next, when it's something that only watches have. Null means that the usual hints will do.</summary>
    private string? BuildWatchHint()
    {
        if (!IsWatch)
            return null;

        var assembly = Device.Assembly;
        var seal = Device.GetComponent(ComponentType.Sensor).Need;
        if (_selectedTool == Tool.Screwdriver && AreScrewsGoingIn)
            return "Hold the button and circle around each screw, with the clock.";
        if (assembly.IsClosed)
        {
            if (seal == FaultType.NotDipped)
                return _selectedTool is null ? "Is it tight? Drag the watch into the glass of water, and look for bubbles." : "Put the tool down, and dip the watch in the glass of water.";
            if (_selectedTool == Tool.Screwdriver)
                return "Hold the button and circle around each screw, against the clock.";
            return _repair.Job.IsQuickFix ? null
                : seal == FaultType.Leaking ? "Water gets into it. Open it ({tool_3}), and give it a new seal."
                : "The screws are tiny. Take the screwdriver ({tool_3}), and look through the glass.";
        }

        if (assembly.IsCoverOn || !_repair.HasEveryPart || Device.Components.Any(c => c.IsCorroded))
            return null;

        var isDone = Device.Components.Any(c => c.IsChanged) || Device.Components.All(c => c is { IsBroken: false } && (c.IsMeasured || c.IsTested));
        return assembly.Seal switch
        {
            SealState.Old when isDone && Device.Components.All(c => !c.IsFaulty) => _selectedTool == Tool.PryTool
                ? "Hold the button on the dark ring around the edge, and pull it out."
                : "An old seal never gets tight again. Lift it out with the pick ({tool_2}).",
            SealState.Gone => _selectedTool is null ? "Drag a new seal from the tin to the watch." : "Put the tool down, and drag a new seal from the tin.",
            SealState.Loose => _selectedTool is null ? "Hold the button and press the seal down, all the way around." : "Put the tool down, and press the seal with a finger.",
            SealState.Pressed => "Drag the back onto it. Then the screws.",
            _ => null
        };
    }
}
