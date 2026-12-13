using Godot;
using RepairGame.Core.Devices;

public partial class Main : Node2D
{
	public override void _Ready()
	{
		var phone = new Device("Fyxa 3", new[]
		{
			new Component(ComponentType.Battery, isBroken: true),
			new Component(ComponentType.Screen)
		});

		GD.Print($"{phone.Model} fungerar: {phone.IsWorking}");

		phone.ReplaceComponent(ComponentType.Battery);

		GD.Print($"Efter batteribyte: {phone.IsWorking}");
	}
}
