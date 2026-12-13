using System;
using System.Collections.Generic;

namespace AlphaModule;

/// <summary>
/// The Revit-free core of <see cref="CreateDemoElementsCommand"/>: its geometry as plain numbers and its link text.
/// The command turns these into Revit lines and links. Keeping them free of Revit types lets a headless test check
/// them (AlphaModule.Tests), the functional-core pattern in docs/conventions/command-authoring.md.
/// </summary>
public static class DemoTriangle
{
    /// <summary>The three edges of a right triangle in the XY plane, corner to corner, closing the loop.</summary>
    /// <param name="size">The length of the two short sides, in feet; positive.</param>
    public static IReadOnlyList<((double X, double Y) Start, (double X, double Y) End)> Edges(double size)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(size);
        (double X, double Y)[] corners = [(0, 0), (size, 0), (size, size)];
        var edges = new List<((double X, double Y) Start, (double X, double Y) End)>(corners.Length);
        for (var i = 0; i < corners.Length; i++)
            edges.Add((corners[i], corners[(i + 1) % corners.Length]));
        return edges;
    }

    /// <summary>The Output link text for the line at <paramref name="index"/> (from 0).</summary>
    public static string LinkLabel(int index, long elementId) => $"Model line #{index + 1} (id {elementId})";
}
