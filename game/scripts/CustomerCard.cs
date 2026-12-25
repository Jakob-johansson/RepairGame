using Godot;
using RepairGame.Core.Devices;

/// <summary>Who it is about: the portrait, the name and the device, with a small sign that says why they are here.</summary>
public partial class CustomerCard : VBoxContainer
{
    private static readonly Vector2 BigPortrait = new(120, 120);
    private static readonly Vector2 SmallPortrait = new(44, 44);

    private readonly TextureRect _portrait;
    private readonly Label _name;
    private readonly TextureRect _deviceIcon;
    private readonly Label _device;
    private readonly PanelContainer _signBelow;
    private readonly PanelContainer _signBeside;
    private string _shownName = "";
    private bool _isShownSmall;

    public CustomerCard()
    {
        AddThemeConstantOverride("separation", 10);
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 14);
        AddChild(row);

        var frame = new PanelContainer { SizeFlagsVertical = SizeFlags.ShrinkCenter };
        frame.AddThemeStyleboxOverride("panel", Skins.CreateInset(4));
        row.AddChild(frame);
        _portrait = new TextureRect
        {
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            TextureFilter = TextureFilterEnum.Nearest
        };
        frame.AddChild(_portrait);

        var words = new VBoxContainer { SizeFlagsVertical = SizeFlags.ShrinkCenter, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        words.AddThemeConstantOverride("separation", 0);
        row.AddChild(words);
        _name = UiFactory.CreateLabel();
        words.AddChild(_name);

        var deviceRow = new HBoxContainer();
        deviceRow.AddThemeConstantOverride("separation", 6);
        words.AddChild(deviceRow);
        _deviceIcon = UiIcons.Create(UiIcons.Get("phone"), Skins.Dim);
        deviceRow.AddChild(_deviceIcon);
        _device = Skins.CreateText("", Skins.Dim);
        deviceRow.AddChild(_device);

        _signBeside = UiFactory.CreateSign("");
        _signBeside.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        row.AddChild(_signBeside);
        _signBelow = UiFactory.CreateSign("");
        AddChild(_signBelow);
    }

    /// <summary>Can be called every frame.</summary>
    /// <param name="isSmall">When there are two customers to show, and less room for each.</param>
    public void Show(string name, DeviceModel model, string sign, bool isSmall = false)
    {
        Visible = true;
        if (_shownName != name || _isShownSmall != isSmall)
        {
            _shownName = name;
            _isShownSmall = isSmall;
            _name.Text = name.ToUpperInvariant();
            _portrait.Texture = Portraits.FindFace(name, isSmall);
        }

        _portrait.CustomMinimumSize = isSmall ? SmallPortrait : BigPortrait;
        _deviceIcon.Texture = UiIcons.For(model);
        _device.Text = model.Name;
        _signBelow.Visible = !isSmall && sign != "";
        _signBeside.Visible = isSmall && sign != "";
        _signBelow.GetChild<Label>(0).Text = _signBeside.GetChild<Label>(0).Text = sign;
    }
}
