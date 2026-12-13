using System;
using System.Collections.Generic;
using Xunit;

namespace RadKit.Revit.SDK.Tests.Examples;

/// <summary>
/// Demonstrates the payoff of the imperative-shell / functional-core pattern that
/// <c>IRevitCommandContext</c> enables: the command's decision logic is a pure function over POCOs,
/// so it is exercised here with plain xUnit — no running Revit, no <c>StaFact</c>, no Revit types.
/// </summary>
public class SelectionMathTests
{
    [Fact]
    public void Summarise_EmptySelection_ReturnsZeros()
    {
        var summary = SelectionMath.Summarise(Array.Empty<long>());

        Assert.Equal(0, summary.Total);
        Assert.Equal(0, summary.Distinct);
        Assert.Equal(0, summary.DuplicateCount);
    }

    [Fact]
    public void Summarise_DistinctIds_CountsAllAsDistinct()
    {
        var summary = SelectionMath.Summarise(new List<long> { 101, 102, 103 });

        Assert.Equal(3, summary.Total);
        Assert.Equal(3, summary.Distinct);
        Assert.Equal(0, summary.DuplicateCount);
    }

    [Fact]
    public void Summarise_WithRepeats_CountsDuplicates()
    {
        var summary = SelectionMath.Summarise(new List<long> { 101, 101, 102, 102, 102 });

        Assert.Equal(5, summary.Total);
        Assert.Equal(2, summary.Distinct);
        Assert.Equal(3, summary.DuplicateCount);
    }
}
