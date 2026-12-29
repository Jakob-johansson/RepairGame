using Godot;
using RepairGame.Core.Days;
using RepairGame.Core.Town;

/// <summary>What somebody in town asks for, and later the moment they get it back.</summary>
public partial class TownJobPanel : PanelContainer
{
    private readonly CustomerCard _card = new();
    private Label _words = null!;
    private Label _details = null!;
    private Button _yes = null!;
    private Button _no = null!;
    private TownJobPerson _person = null!;

    private static GameSession Session => GameSession.Instance;

    public override void _Ready()
    {
        Position = new Vector2(276, 96);
        CustomMinimumSize = new Vector2(600, 0);
        Visible = false;

        var content = UiFactory.CreatePanelContent(this, "In town");
        content.AddChild(_card);
        _words = AddText(content);
        _details = AddText(content);
        _details.AddThemeColorOverride("font_color", Skins.Dim);

        var buttons = UiFactory.CreateRow(12);
        content.AddChild(buttons);
        _yes = new Button { FocusMode = FocusModeEnum.None };
        _yes.Pressed += SayYes;
        buttons.AddChild(_yes);
        _no = new Button { Text = "Not today", FocusMode = FocusModeEnum.None };
        _no.Pressed += () => Visible = false;
        buttons.AddChild(_no);
    }

    private static Label AddText(VBoxContainer content)
    {
        var label = UiFactory.CreateLabel();
        label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        content.AddChild(label);
        return label;
    }

    /// <summary>Opens the panel if there is something to decide. Otherwise they only say something.</summary>
    public void TalkTo(TownJobPerson person)
    {
        _person = person;
        if (person.Offer is { } offer)
            ShowOffer(offer);
        else if (person.Job is not { } job)
            Session.Say($"{person.PersonName} doesn't look up from the phone. That's a good sign.");
        else if (job.IsReady)
            ShowReturn(job);
        else if (job.IsPickedUp)
            Session.Say($"\"Not done yet? No stress,\" says {person.PersonName}. Last day: {Describe(job.DueDay)}.");
        else if (job.IsLost)
            Session.Say($"\"Have you found it?\" {person.PersonName} looks at your hands. {job.Request.MeetAt.DescribeSearch()}, said the note.");
        else
            ShowHandOver(job);
    }

    private void ShowOffer(TownOffer offer)
    {
        var canTake = Session.Day.CanTakeTownJob;
        Show(offer.Person, offer.Model, $"{offer.Pay} kr", $"\"{offer.Request.Text}\"", canTake
            ? $"Fix it at your bench, and give it back in town: {offer.Request.ReturnAt.Describe()}. Last day: {Describe(Session.DayNumber + TownRequests.DaysToFinish)}."
            : "You have promised enough people already. Finish something first.");
        SetButtons("Take it with you", canTake);
    }

    private void ShowHandOver(TownJob job)
    {
        Show(job.Person, job.Model, $"{job.Pay} kr", "\"You read my note! I was starting to think that nobody looks at that board. Here it is.\"",
            $"Give it back in town: {job.Request.ReturnAt.Describe()}. Last day: {Describe(job.DueDay)}.");
        SetButtons("Take it with you", true);
    }

    private void ShowReturn(TownJob job)
    {
        Show(job.Person, job.Model, $"{job.Pay} kr", job.IsLost
            ? $"{job.Person} sees what you have in your hand, and stops in the middle of a word."
            : $"{job.Person} looks at the {job.Model.Name}, then at you, then at the {job.Model.Name} again.", "");
        SetButtons($"Give it back (+{job.Pay} kr)", true);
    }

    private void Show(string name, RepairGame.Core.Devices.DeviceModel model, string sign, string words, string details)
    {
        _card.Show(name, model, sign);
        _words.Text = words;
        _details.Text = details;
        _details.Visible = details != "";
        UiFactory.ShowSnug(this);
    }

    private void SetButtons(string yes, bool canSayYes)
    {
        _yes.Text = yes;
        _yes.Disabled = !canSayYes;
        _no.Visible = _person.Offer is not null;
    }

    private void SayYes()
    {
        Visible = false;
        if (_person.Job is { IsReady: true } ready)
        {
            GiveBack(ready);
            return;
        }

        if (_person.Job is { } waiting)
            Session.Day.PickUp(waiting);
        else
            _person.SetJob(Session.Day.TakeStreetJob());

        var job = _person.Job!;
        _person.SetJob(job);
        Session.Sounds.Play("pick_up");
        Session.Announce($"{job.Person}'s {job.Model.Name} is in your pocket. It's on your bench when you get home.");
    }

    /// <summary>The player bends down and picks up what somebody has lost.</summary>
    public static void Find(TownJob job)
    {
        Session.Day.PickUp(job);
        Session.Sounds.Play("pick_up");
        Session.Announce($"A {job.Model.Name}, face down. That must be {job.Person}'s! {job.WhereIs(Session.DayNumber).Describe()}, that's where they are.");
    }

    private void GiveBack(TownJob job)
    {
        var pay = Session.Day.GiveBack(job);
        _person.Thank();
        Session.Sounds.Play("pay");
        Session.Say($"\"{job.Request.Thanks}\"");
        Session.Message = $"+{pay} kr from {job.Person}.";
    }

    private static string Describe(int day) => Calendar.Describe(day, Session.DayNumber);
}
