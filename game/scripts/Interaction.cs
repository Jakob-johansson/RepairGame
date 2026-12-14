using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

public sealed record Interaction(string Name, float X, Action Run)
{
    public const float Range = 35f;

    public static Interaction? Nearest(IEnumerable<Interaction> interactions, float playerX) =>
        interactions
            .Where(i => Mathf.Abs(i.X - playerX) <= Range)
            .OrderBy(i => Mathf.Abs(i.X - playerX))
            .FirstOrDefault();
}