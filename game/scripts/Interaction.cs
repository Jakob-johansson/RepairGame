using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

/// <summary>Something to do in a room, and where the player looks while they stand there. Most things are at the wall.</summary>
public sealed record Interaction(string Name, float X, Action Run, Facing Looks = Facing.Up)
{
    public const float Range = 35f;

    public static Interaction? Nearest(IEnumerable<Interaction> interactions, float playerX) =>
        interactions
            .Where(i => Mathf.Abs(i.X - playerX) <= Range)
            .OrderBy(i => Mathf.Abs(i.X - playerX))
            .FirstOrDefault();
}