using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using RepairGame.Core.Apps;
using RepairGame.Core.Days;
using RepairGame.Core.Devices;
using RepairGame.Core.Refurbishing;
using RepairGame.Core.Shop;
using RepairGame.Core.Stock;
using RepairGame.Core.Story;
using RepairGame.Core.Town;

/// <summary>The app shop, and the apps that can be downloaded from it.</summary>
public partial class PhonePanel
{
    private void OpenOwnApp(OwnApp app)
    {
        switch (app)
        {
            case OwnApp.Scanner: ShowScanner(); break;
            case OwnApp.PartsApp: ShowMissingParts(); break;
            case OwnApp.TownMap: ShowTownMap(); break;
            default: ShowCats(); break;
        }
    }

    // --- The app shop ---

    private void ShowStore()
    {
        var list = StartApp(Store);
        var workshop = Session.Workshop;
        list.AddChild(Skins.CreateText($"In the account: {workshop.Wallet.Balance} kr", Skins.Dim));

        foreach (var app in AppShop.All)
        {
            var column = AddEmptyCard(list);
            var row = new HBoxContainer();
            row.AddThemeConstantOverride("separation", 12);
            column.AddChild(row);
            row.AddChild(new AppIcon(app.Name));

            var words = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
            words.AddThemeConstantOverride("separation", 0);
            row.AddChild(words);
            words.AddChild(Skins.CreateText(app.Name, Skins.Bright));
            words.AddChild(Skins.CreateText(app.Price == 0 ? "Free" : $"{app.Price} kr, once", Skins.Gold));

            var isInstalled = workshop.Apps.Has(app.Type);
            var button = CreateButton(isInstalled ? "Open" : "Get", () =>
            {
                if (isInstalled)
                {
                    OpenOwnApp(app.Type);
                    return;
                }

                workshop.Install(app.Type);
                if (app.Type == OwnApp.Scanner)
                    Session.HasNewFind = Session.Day.ScannerFinds.Count > 0;
                ShowStore();
            });
            button.Disabled = !isInstalled && !workshop.CanInstall(app.Type);
            button.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
            button.CustomMinimumSize = new Vector2(64, 0);
            row.AddChild(button);
            column.AddChild(Skins.CreateText(app.Description, Skins.Dim, wraps: true));
        }
    }

    // --- The market scanner ---

    private void ShowScanner()
    {
        var list = StartApp(AppShop.Get(OwnApp.Scanner).Name);
        var workshop = Session.Workshop;
        Session.HasNewFind = false;

        list.AddChild(Skins.CreateText("Tell me about cheap... (tap to change)", Skins.Dim, wraps: true));
        var kinds = new GridContainer { Columns = 2 };
        kinds.AddThemeConstantOverride("h_separation", 6);
        list.AddChild(kinds);
        foreach (var kind in Enum.GetValues<DeviceCategory>())
        {
            var isOn = workshop.Apps.ScansFor(kind);
            var button = CreateButton($"{kind}s", () =>
            {
                workshop.Apps.SetScanning(kind, !isOn);
                ShowScanner();
            });
            button.Modulate = isOn ? Colors.White : new Color(1, 1, 1, 0.4f);
            button.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            kinds.AddChild(button);
        }

        if (Session.DayNumber < UsedAdGenerator.FirstDay)
        {
            AddCard(list, "Rummage is still closed to the public. It opens on Wednesday.", "Nothing to scan");
            return;
        }

        var finds = Session.Day.ScannerFinds;
        foreach (var ad in finds)
        {
            var column = AddEmptyCard(list);
            column.AddChild(Skins.CreateText(ad == Session.Day.LateAd ? "Just posted" : "This morning", Skins.Dim));
            column.AddChild(CreateAdLine(ad));
            var read = CreateButton("Read the ad", () => ShowAd(ad));
            read.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;
            column.AddChild(read);
        }

        if (finds.Count == 0)
            AddCard(list, "Nothing cheap right now.", "Still looking");
        var missing = Enum.GetValues<DeviceCategory>().Where(c => workshop.Apps.ScansFor(c) && !RepairServices.CanRepair(c, workshop)).ToList();
        if (missing.Count > 0)
            list.AddChild(Skins.CreateText($"{string.Join(" and ", missing.Select(c => $"{c}s"))} show up when your shop has the tools for them.", Skins.Dim, wraps: true));
        list.AddChild(Skins.CreateText("The app only knows prices. It can't smell a trick.", Skins.Dim, wraps: true));
    }

    private static HBoxContainer CreateAdLine(UsedAd ad)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 12);
        var picture = new Control { CustomMinimumSize = new Vector2(48, 56) };
        var canvas = new PixelCanvas();
        picture.AddChild(canvas);
        DeviceIcons.AddTo(canvas, ad.Model, new Rect2(2, 2, 44, 52));
        row.AddChild(picture);

        var words = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        words.AddThemeConstantOverride("separation", 0);
        row.AddChild(words);
        words.AddChild(Skins.CreateText(ad.Model.Name, Skins.Bright));
        words.AddChild(Skins.CreateText($"{ad.Cost} kr with shipping", Skins.Gold));
        words.AddChild(Skins.CreateText($"Working: {UsedPhonePrices.Working(ad.Model)} kr", Skins.Dim));
        return row;
    }

    private void ShowAd(UsedAd ad)
    {
        var list = StartApp(AppShop.Get(OwnApp.Scanner).Name);
        var column = AddEmptyCard(list);
        column.AddThemeConstantOverride("separation", 10);
        column.AddChild(CreateAdLine(ad));
        column.AddChild(Skins.CreateText(ad.Title, Skins.Gold, wraps: true));
        column.AddChild(Skins.CreateText(ad.Text, Skins.Bright, wraps: true));
        column.AddChild(Skins.CreateText($"Seller: {ad.Seller}. {ad.SellerInfo}", Skins.Dim, wraps: true));

        var buttons = new HBoxContainer();
        buttons.AddThemeConstantOverride("separation", 10);
        list.AddChild(buttons);
        buttons.AddChild(CreateButton("Back", ShowScanner));
        var buy = CreateButton($"Buy it ({ad.Cost} kr)", () =>
        {
            Session.Day.BuyAd(ad);
            Session.Message = $"Paid {ad.Cost} kr to {ad.Seller} for the {ad.Model.Name}. It should be here tomorrow.";
            ShowScanner();
        });
        buy.Disabled = !Session.Day.CanBuyAd(ad);
        buttons.AddChild(buy);
        list.AddChild(Skins.CreateText("No returns.", Skins.Dim));
    }

    // --- Parts that have run out ---

    private void ShowMissingParts()
    {
        var list = StartApp(AppShop.Get(OwnApp.PartsApp).Name);
        var workshop = Session.Workshop;
        var missing = RepairServices.OfferedModels(workshop)
            .SelectMany(m => m.Components.Where(c => RepairServices.IsOffered(c, Session.DayNumber, workshop)).Select(c => PartKey.For(m, c)))
            .Where(p => !workshop.Inventory.Has(p))
            .ToList();

        if (missing.Count == 0)
            AddCard(list, "At least one of everything.", "Nothing has run out");

        foreach (var model in missing.GroupBy(p => p.Model))
        {
            var column = AddEmptyCard(list);
            column.AddChild(Skins.CreateText(model.Key.Name, Skins.Dim));
            foreach (var part in model)
            {
                var row = new HBoxContainer();
                column.AddChild(row);
                var name = Skins.CreateText(UiFactory.ShortName(part.Component), Skins.Bright);
                name.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
                row.AddChild(name);

                var isComing = workshop.GetOrdered(part) > 0 || workshop.Storage.Any(o => o.Part == part);
                if (isComing)
                {
                    row.AddChild(Skins.CreateText(workshop.GetOrdered(part) > 0 ? "Comes tomorrow" : "In the storage", Skins.Gold));
                    continue;
                }

                var order = CreateButton($"Order ({workshop.GetOrderCost(part, 1)} kr)", () =>
                {
                    Session.Day.OrderParts(part, 1);
                    ShowMissingParts();
                });
                order.Disabled = !workshop.CanOrder(part, 1);
                row.AddChild(order);
            }
        }
    }

    // --- Who is where ---

    private void ShowTownMap()
    {
        var list = StartApp(AppShop.Get(OwnApp.TownMap).Name);
        var day = Session.Day;
        var isEvening = !TownHours.IsMorning(day);
        list.AddChild(Skins.CreateText(TownHours.CanGoOut(day) ? "Right now" : "This evening, when you have closed", Skins.Dim));

        // Only people the player has talked to. The app doesn't introduce anybody.
        var people = Townspeople.Names.Where(p => Session.Dialogues.HasMet(p, Session.SeenDialogues)).ToList();
        foreach (var place in people.Select(p => (Name: p, Place: Townspeople.WhereIs(p, Session.DayNumber, isEvening))).OrderBy(p => p.Place == TownPlace.Home))
            AddCard(list, place.Place switch
            {
                TownPlace.Home => "At home",
                TownPlace.Cafe => "In the cafe",
                TownPlace.Bar => "In the bar",
                TownPlace.Park => "In the park",
                TownPlace.BusStop => "At the bus stop",
                TownPlace.NoticeBoard => "At the notice board",
                _ => "On the market square"
            }, place.Name);
        if (people.Count == 0)
            AddCard(list, "Say hello to somebody in town, and they show up here.", "Nobody yet");

        var open = new List<string>();
        if (Session.DayNumber >= Cafe.OpensOnDay)
            open.Add("Cafe: before and after work");
        if (Session.DayNumber >= Bar.OpensOnDay)
            open.Add("Bar: evenings");
        if (Session.SeenDialogues.Contains(SuneShop.MeetingDialogue))
            open.Add($"{SuneShop.OwnerName}: Tue, Thu, Sat evenings");
        if (MarketDistrict.IsRoadOpen(Session.DayNumber))
            open.AddRange([$"{PartsDealer.OwnerName}: all days but Sunday", "Flea market: Saturdays"]);
        if (open.Count > 0)
            AddCard(list, string.Join("\n", open), "Opening hours");
    }

    // --- The cats ---

    private void ShowCats()
    {
        var list = StartApp(AppShop.Get(OwnApp.CatCam).Name);
        var cats = new[] { Session.Workshop.Golfen, Session.Workshop.Balder };

        // One empty camera is enough while nobody has been met.
        foreach (var cat in cats.Where(c => c.Visits > 0).DefaultIfEmpty(cats[0]))
        {
            var column = AddEmptyCard(list);
            var isHome = cat.HasMovedIn;
            var isKnown = cat.Visits > 0;
            var view = new Control { CustomMinimumSize = new Vector2(300, 116), ClipContents = true };
            column.AddChild(view);

            // A bad camera at night, or in the grass by the lake.
            var canvas = new PixelCanvas();
            view.AddChild(canvas);
            canvas.Rect(0, 0, 330, 80, isHome ? "#4a3a48" : "#5a86a0").Rect(0, 80, 330, 36, isHome ? "#7a5040" : "#5c8a4c");
            if (isHome)
                canvas.Ellipse(150, 98, 80, 12, new Color("#a0584c"));
            else
                canvas.Ellipse(60, 70, 60, 16, new Color("#74acd4")).Blob(280, 40, 44, 34, "#4c8250");
            if (isKnown)
                view.AddChild(ParkView.CreateCat(cat, isHome && Session.Day.CurrentTime / 90 % 2 == 0 ? "sleeping" : "sitting", new Vector2(150, 98)));
            canvas = new PixelCanvas();
            view.AddChild(canvas);
            canvas.Rect(8, 8, 8, 8, "#d8483e");
            for (var y = 2; y < 116; y += 8)
                canvas.Rect(0, y, 330, 2, new Color(0, 0, 0, 0.10f));

            column.AddChild(Skins.CreateText(isKnown ? cat.Name : "Camera by the lake", Skins.Dim));
            column.AddChild(Skins.CreateText(DescribeCat(cat), Skins.Bright, wraps: true));
        }
    }

    private static string DescribeCat(Cat cat)
    {
        string[] thoughts = cat.HasMovedIn
            ? ["Asleep on your pillow. The other pillow is not good enough.", "Looking straight into the camera. How long has this been going on?",
                "Hunting a cable. The cable is winning.", "Sitting in a box from Sparely. The part is on the floor."]
            : ["Counting ducks.", "Washing one paw, very slowly.", "Looking at something that isn't there.", "Waiting for somebody. Maybe you."];
        return cat.Visits == 0 ? "Grass, water and a duck. Something just moved behind the tree."
            : thoughts[(Session.DayNumber * 3 + Session.Day.CurrentTime / 90 + cat.Name.Length) % thoughts.Length];
    }

    // --- Building blocks ---

    private static VBoxContainer AddEmptyCard(Container list)
    {
        var card = new PanelContainer();
        list.AddChild(card);
        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 6);
        card.AddChild(column);
        return column;
    }

    private static Button CreateButton(string text, Action run)
    {
        var button = new Button { Text = text, FocusMode = Control.FocusModeEnum.None };
        button.Pressed += () => Tap(run);
        return button;
    }
}
