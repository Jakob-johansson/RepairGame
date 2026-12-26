using System.Collections.Generic;
using System.Linq;
using Godot;
using RepairGame.Core.Days;
using RepairGame.Core.Devices;
using RepairGame.Core.Jobs;
using RepairGame.Core.Shop;
using RepairGame.Core.Stock;

/// <summary>
/// The shelves to the left of the bench: every device in the shop, and all the spare parts. It's the same scene, built just outside
/// the screen, so the view only slides there.
/// </summary>
public partial class BenchView
{
    private const float ScreenWidth = 1152f;
    private const float SlideSeconds = 0.45f;
    private const float FlySeconds = 0.22f;
    private const int DevicesPerPage = 9;

    private Label _sparePartsTitle = null!;
    private static readonly Vector2 PartIconSize = new(56, 46);

    private enum PartMark { None, Fine, Broken, Green, New }

    private Node2D _shelfContent = null!;
    private Node2D _badges = null!;
    private Label _shelfHint = null!;
    private Tween? _slide;
    private enum Place { Shelf, Bench, Station }

    private Place _place = Place.Bench;
    private int _shelfPage;

    /// <summary>The spare parts that are shown, or null for the same kind as the open device.</summary>
    private DeviceCategory? _partsPage;

    private bool IsSliding => _slide?.IsRunning() == true;

    // --- Building ---

    private void BuildShelf()
    {
        var shelf = new Node2D { Position = new Vector2(-ScreenWidth, 0) };
        AddChild(shelf);

        var wall = new PixelCanvas();
        shelf.AddChild(wall);
        wall.Planks(0, 0, ScreenWidth, 648, 54, "#4d3340");
        var wood = "#7d5148";
        wall.Box(20, 142, 456, 420, wood).Box(490, 142, 644, 420, wood);

        // The post hides where the wall of shelves ends and the desk begins.
        wall.Box(ScreenWidth - 10, -4, 20, 656, wood);

        _shelfContent = new Node2D();
        shelf.AddChild(_shelfContent);

        AddText(shelf, "DEVICES", new Vector2(28, 108));
        _sparePartsTitle = AddText(shelf, "SPARE PARTS", new Vector2(858, 108));

        var back = new Button { Text = "Bench (D) >", Position = new Vector2(1006, 100), FocusMode = Control.FocusModeEnum.None };
        back.Pressed += () => SlideTo(Place.Bench);
        shelf.AddChild(back);

        _shelfHint = AddText(shelf, "", new Vector2(40, 564));
    }

    private static Label AddText(Node parent, string text, Vector2 position, string color = "#f0e6d8")
    {
        var label = UiFactory.CreateLabel(text);
        label.Position = position;
        label.MouseFilter = Control.MouseFilterEnum.Ignore;
        label.AddThemeColorOverride("font_color", new Color(color));
        parent.AddChild(label);
        return label;
    }

    private static ColorRect AddArea(Node parent, Rect2 rect, string tooltip, System.Action onClick)
    {
        var area = new ColorRect
        {
            Position = rect.Position,
            Size = rect.Size,
            Color = Colors.Transparent,
            TooltipText = tooltip,
            MouseDefaultCursorShape = Control.CursorShape.PointingHand
        };
        area.GuiInput += @event =>
        {
            if (@event is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left })
                onClick();
        };
        area.MouseEntered += () => area.Color = new Color(1, 1, 1, 0.08f);
        area.MouseExited += () => area.Color = Colors.Transparent;
        parent.AddChild(area);
        return area;
    }

    // --- Moving between the bench and the shelves ---

    private void SlideTo(Place place)
    {
        if (_isBenchEmpty)
        {
            GoBack();
            return;
        }

        if (_place == place || IsSliding || (place == Place.Station && !TryOpenStation()))
            return;

        LetGo();
        LetGoAtStation();
        _place = place;
        Session.Sounds.Play("pick_up");
        RefreshAll();

        _slide = CreateTween();
        _slide.TweenMethod(Callable.From<float>(SetSlide), Position.X, place switch { Place.Shelf => ScreenWidth, Place.Station => -ScreenWidth, _ => 0f }, SlideSeconds)
            .SetTrans(Tween.TransitionType.Cubic)
            .SetEase(Tween.EaseType.InOut);
    }

    private void SetSlide(float x) => Position = new Vector2(Mathf.Round(x), 0);

    // --- The shelf with devices ---

    private void RefreshShelf()
    {
        UiFactory.Clear(_shelfContent);
        DrawDevices();
        DrawSpareParts();
    }

    private static List<RepairJob> JobsByUrgency()
    {
        var shelf = Session.Workshop.RepairShelf.ToDictionary(d => d.Job, d => (Day: d.PickupDay, Minute: d.PickupMinute));
        return Session.Day.BenchJobs
            .OrderByDescending(job => job == Session.Day.QuickFixJob)
            .ThenBy(job => shelf.TryGetValue(job, out var time) ? time
                : IsOrder(job) ? (Day: Session.Workshop.ActiveOrder!.DueDay, Minute: 23 * 60) : (Day: int.MaxValue, Minute: 0))
            .ToList();
    }

    private void DrawDevices()
    {
        var jobs = JobsByUrgency();
        var pages = (jobs.Count + DevicesPerPage - 1) / DevicesPerPage;
        _shelfPage = Mathf.Clamp(_shelfPage, 0, Mathf.Max(0, pages - 1));

        var canvas = new PixelCanvas();
        _shelfContent.AddChild(canvas);
        for (var row = 0; row < 3; row++)
            canvas.Inset(30, 152 + row * 136, 436, 126, "#33233a");

        var shown = jobs.Skip(_shelfPage * DevicesPerPage).Take(DevicesPerPage).ToList();
        for (var i = 0; i < shown.Count; i++)
            DrawDevice(canvas, shown[i], new Rect2(32 + i % 3 * 145, 154 + i / 3 * 136, 142, 122));

        if (pages < 2)
            return;

        var next = CreateSmallButton($"More ({_shelfPage + 1}/{pages})", () =>
        {
            _shelfPage = (_shelfPage + 1) % pages;
            RefreshShelf();
        });
        next.Position = new Vector2(170, 100);
        _shelfContent.AddChild(next);
    }

    private void DrawDevice(PixelCanvas canvas, RepairJob job, Rect2 place)
    {
        var corner = place.Position;
        if (job == _repair.Job)
            canvas.Rect(corner.X, corner.Y, place.Size.X, place.Size.Y, new Color("#ffc870", 0.22f));

        if (ArtStyle.Find($"phones/{job.Device.Model.Id}/icon") is { } icon)
        {
            var size = icon.GetSize() * 3;
            _shelfContent.AddChild(new TextureRect
            {
                Texture = icon,
                Position = corner + new Vector2(8, 70 - size.Y),
                Size = size,
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
                MouseFilter = Control.MouseFilterEnum.Ignore
            });
        }
        else
        {
            canvas.Phone(corner.X + 10, corner.Y + 8, 34, 62, "#373636", "#305e8a");
        }

        var (status, color) = DescribeProgress(job);
        var isLate = !job.Device.IsWorking && !IsOwnPhone(job) && DescribeDay(job) == "Today";
        AddTag(_shelfContent, status, corner + new Vector2(66, 8), color);
        AddText(_shelfContent, IsOwnPhone(job) ? "Yours" : job.CustomerName, corner + new Vector2(6, 70));
        AddText(_shelfContent, DescribeDay(job), corner + new Vector2(6, 94), isLate ? "#ff9c84" : "#c8b8a8");

        AddArea(_shelfContent, place, $"{job.CustomerName}: {job.Device.Model.Name}\n\"{job.Complaint}\"\n{DescribeTiming(job)}", () => PickUpDevice(job));
    }

    private void PickUpDevice(RepairJob job)
    {
        if (IsSliding)
            return;

        _partsPage = null;
        SelectJob(job);
        SlideTo(Place.Bench);
    }

    private static string DescribeDay(RepairJob job) =>
        job == Session.Day.QuickFixJob ? "Waiting now"
        : Session.Workshop.RepairShelf.FirstOrDefault(d => d.Job == job) is { } droppedOff
            ? Calendar.Describe(droppedOff.PickupDay, Session.DayNumber)
            : IsOrder(job) ? Calendar.Describe(Session.Workshop.ActiveOrder!.DueDay, Session.DayNumber)
            : "No hurry";

    private static (string Text, string Color) DescribeProgress(RepairJob job)
    {
        var device = job.Device;
        if (device.IsWorking)
            return ("DONE", "#3f8f4f");

        var lacksPart = device.Components.Any(c => c.IsBroken && c.IsTested && Session.Workshop.Inventory.GetCount(PartKey.For(device.Model, c.Type)) == 0);
        return lacksPart ? ("NO PART", "#b8603a")
            : device.Assembly.IsOpen ? ("OPEN", "#2f6f9f")
            : ("TO DO", "#6a6070");
    }

    // --- The shelf with spare parts ---

    private void DrawSpareParts()
    {
        var canvas = new PixelCanvas();
        _shelfContent.AddChild(canvas);

        // One page for phones, one for tablets and one for laptops, so everything has room.
        var offered = RepairServices.OfferedModels(Session.Workshop);
        var categories = offered.Select(m => m.Category).Distinct().ToList();
        var shown = _partsPage is { } page && categories.Contains(page) ? page
            : categories.Contains(Device.Model.Category) ? Device.Model.Category : categories[0];
        var models = offered.Where(m => m.Category == shown).ToList();
        var rowHeight = models.Count > 5 ? 68 : 82;
        _sparePartsTitle.Visible = categories.Count < 4; // no room for it beside four tabs
        if (categories.Count > 1)
        {
            var x = 500f;
            foreach (var category in categories)
            {
                var tab = CreateSmallButton($"{category}s", () =>
                {
                    _partsPage = category;
                    RefreshShelf();
                });
                tab.Position = new Vector2(x, 100);
                tab.Disabled = category == shown;
                _shelfContent.AddChild(tab);
                x += 112;
            }
        }

        for (var row = 0; row < models.Count; row++)
        {
            var model = models[row];
            var top = 150 + row * rowHeight;
            var isCurrent = model == Device.Model;
            AddText(_shelfContent, model.Name.Replace(" ", "\n"), new Vector2(502, top + (rowHeight - 74) / 2 + 4), isCurrent ? "#ffc870" : "#f0e6d8")
                .AddThemeConstantOverride("line_spacing", -6);

            for (var column = 0; column < model.Components.Count; column++)
                DrawCompartment(canvas, PartKey.For(model, model.Components[column]), new Rect2(590 + column * 90, top, 84, rowHeight - 8));
        }
    }

    private void DrawCompartment(PixelCanvas canvas, PartKey part, Rect2 place)
    {
        var workshop = Session.Workshop;
        var count = workshop.Inventory.GetCount(part);
        var ordered = workshop.PendingOrders.Concat(workshop.Storage).Where(o => o.Part == part).Sum(o => o.Quantity);
        var noted = workshop.Notes.GetCount(part);
        var (x, y, width, height) = (place.Position.X, place.Position.Y, place.Size.X, place.Size.Y);

        // The part that the open device needs is easy to find.
        var isNeeded = part.Model == Device.Model && Device.GetComponent(part.Component) is { IsBroken: true, IsTested: true };
        if (isNeeded)
            canvas.Rect(x - 4, y - 4, width + 8, height + 8, "#ffc870");
        canvas.Inset(x, y, width, height, isNeeded ? "#5a4632" : "#33233a");

        var icon = CreatePartIcon(part.Model, part.Component, new Rect2(place.Position + new Vector2(14, 4), PartIconSize));
        icon.Modulate = new Color(1, 1, 1, count > 0 ? 1 : 0.22f);
        _shelfContent.AddChild(icon);

        AddText(_shelfContent, $"{count}", new Vector2(x + 6, y + height - 26), count > 0 ? "#f0e6d8" : "#ff9c84");
        if (ordered > 0)
            AddText(_shelfContent, $"+{ordered}", new Vector2(x + 50, y + height - 26), "#9fd08a");
        if (noted > 0)
            AddTag(_shelfContent, $"{noted}", new Vector2(x + width - 24, y + 2), "#a8842c");

        AddArea(_shelfContent, place, $"{part.DisplayName}\nIn stock: {count}"
            + (ordered > 0 ? $"\nOrdered: {ordered}" : "") + (noted > 0 ? $"\nIn your notes: {noted}" : "")
            + (count > 0 ? "" : "\nClick to write it down"), () => OnCompartmentClicked(part));
    }

    private void OnCompartmentClicked(PartKey part)
    {
        var workshop = Session.Workshop;

        if (IsSliding)
            return;

        if (workshop.Inventory.Has(part))
        {
            _shelfHint.Text = "New parts are in the drawer at the bench too. Drag them from there.";
            return;
        }

        NotePart(part);
        RefreshAll();
        _shelfHint.Text = $"{part.DisplayName} is in your notes now ({workshop.Notes.GetCount(part)}).";
    }

    private static void NotePart(PartKey part)
    {
        Session.Workshop.Notes.AddPart(part);
        Session.Sounds.Play("click");
    }

    private const string ShelfHint = "Click a device to work on it, or an empty box to write the part down.";

    // --- Pictures of parts ---

    /// <summary>A small picture of a part, in the middle of the given box.</summary>
    public static Control CreatePartIcon(DeviceModel model, ComponentType type, Rect2 box)
    {
        var holder = new Control { Position = box.Position, Size = box.Size, MouseFilter = Control.MouseFilterEnum.Ignore };

        if (FindPartPicture(model, type) is { } path)
        {
            var texture = GD.Load<Texture2D>(path);
            var used = GetUsedRect(path, texture);
            var scale = FitScale(used.Size, box.Size);
            holder.AddChild(new TextureRect
            {
                // Before the size, otherwise the picture refuses to be smaller than it is.
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                Texture = new AtlasTexture { Atlas = texture, Region = used },
                Position = (box.Size - used.Size * scale) / 2,
                Size = used.Size * scale,
                TextureFilter = scale < 1 ? CanvasItem.TextureFilterEnum.Linear : CanvasItem.TextureFilterEnum.Nearest,
                MouseFilter = Control.MouseFilterEnum.Ignore
            });
            return holder;
        }

        // Parts without a picture are drawn, just like on the mat.
        var size = (model.Category == DeviceCategory.Phone ? SlotRects[type].Size
            : LayoutOf(model).Parts[type].Slot.Size) * PixelCanvas.Pixel;
        var zoom = FitScale(size, box.Size);
        var canvas = new PixelCanvas { Scale = Vector2.One * zoom, Position = (box.Size - size * zoom) / 2 };
        PartArt(type)(canvas, size.X, size.Y);
        holder.AddChild(canvas);
        return holder;
    }

    private static float FitScale(Vector2 size, Vector2 box) => Mathf.Min(1.5f, Mathf.Min(box.X / size.X, box.Y / size.Y));

    private static string? FindPartPicture(DeviceModel model, ComponentType type)
    {
        if (model.Category != DeviceCategory.Phone)
            return FindDevicePicture(model, $"{LayoutOf(model).Name}_{type.ToString().ToLowerInvariant()}");

        var path = SlotSprites.TryGetValue(type, out var shared) ? PhonePath(model, shared, SpriteName(type))
            : null;

        return ResourceLoader.Exists(path) ? path : null;
    }

    // --- Marks: new, broken or fine ---

    private static PartMark MarkOf(Component component) =>
        component.IsReplaced && !component.IsBroken ? PartMark.New
        : !component.IsTested ? PartMark.None
        : component.IsBroken ? PartMark.Broken
        : component.IsCorroded ? PartMark.Green : PartMark.Fine;

    /// <summary>A tag on a part, so it's never a guess which one is the new one.</summary>
    private void AddMark(Component component, Vector2 corner, bool isOut = false)
    {
        var (text, color) = MarkOf(component) switch
        {
            PartMark.New => ("NEW", "#2f6f9f"),
            PartMark.Broken => ("BAD", "#b8453a"),
            PartMark.Green => ("BRUSH", "#2f7f70"),
            PartMark.Fine => ("OK", "#3f8f4f"),
            _ => (isOut ? "OLD" : "", "#6a6070")
        };

        if (component.IsCorroded)
            AddCrust(component.Type, corner - MarkOffset);
        if (text != "")
            AddTag(_badges, text, corner, color);
    }

    /// <summary>Water leaves a green crust on the contacts. Whoever looks closely sees it before the meter does.</summary>
    private void AddCrust(ComponentType type, Vector2 corner)
    {
        var size = PartRect(type).Size;
        var crust = new PixelCanvas { Position = corner };
        _badges.AddChild(crust);

        var spots = 0;
        for (var i = 0; i < 60 && spots < 9; i++)
        {
            var at = new Vector2(size.X * (0.12f + i * 29 % 76 / 100f), size.Y * (0.5f + i * 17 % 42 / 100f));
            if (!IsDrawnAt(type, at))
                continue;

            var width = 4 + i % 3 * 2;
            crust.Rect(at.X, at.Y, width, 4, "#3fa58c").Rect(at.X, at.Y, 2, 2, "#a8ecd0");
            spots++;
        }
    }

    private static void AddTag(Node parent, string text, Vector2 corner, string color)
    {
        var label = UiFactory.CreateLabel(text);
        label.MouseFilter = Control.MouseFilterEnum.Ignore;
        label.AddThemeColorOverride("font_color", Colors.White);
        var width = label.GetThemeFont("font").GetStringSize(text, fontSize: UiFactory.ToPixelFontSize(16)).X;
        label.Position = new Vector2(5, -5);

        var tag = new PixelCanvas { Position = corner };
        tag.Box(0, 0, width + 10, 20, color);
        tag.AddChild(label);
        parent.AddChild(tag);
    }
}
