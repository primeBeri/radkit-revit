using System.Collections.Generic;

namespace RadKit.Fixtures.HappyFixtureModule;

/// <summary>The fixture's settings: an enum, a list and a nested class, all types of this (collectible) module.</summary>
public sealed class FixtureSettings
{
    public FixtureUnits Units { get; set; }
    public List<string> Recent { get; set; } = new();
    public FixturePoint Origin { get; set; } = new();
    public List<FixturePoint> Path { get; set; } = new();
    public FixturePoint[] Corners { get; set; } = System.Array.Empty<FixturePoint>();
    public Dictionary<string, FixturePoint> Named { get; set; } = new();
}

public enum FixtureUnits { Millimetres, Metres }

public sealed class FixturePoint
{
    public double X { get; set; }
    public double Y { get; set; }
}
