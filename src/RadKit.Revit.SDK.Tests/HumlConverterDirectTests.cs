using System;
using System.Collections.Generic;
using Huml.Net.Parser;
using Huml.Net.Serialization;
using Huml.Net.Versioning;
using RadKit.Revit.Core.Loader;
using RadKit.Revit.SDK;
using RadKit.Revit.SDK.Config;
using Xunit;
using HumlApi = Huml.Net.HumlSerializer;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// Direct, node-level tests for the custom Huml.Net converters (
/// <c>LenientEnumConverter&lt;T&gt;</c>, <c>LenientNullableEnumConverter&lt;T&gt;</c>) — TASK-063
/// (QC-01/QC-20). The whole-manifest tests in <see cref="ModuleManifestDeserializationTests"/>
/// only exercise the string path; the integer-scalar branch regressed unnoticed because nothing
/// called <c>Read</c> with an integer node. These tests construct <see cref="HumlScalar"/> /
/// <see cref="HumlSequence"/> nodes directly so every switch branch is pinned at the converter
/// boundary.
/// </summary>
public class HumlConverterDirectTests
{
    private static HumlScalar Str(string value) => new(ScalarKind.String, value);
    private static HumlScalar Int(long value) => new(ScalarKind.Integer, value);
    private static HumlScalar Null() => new(ScalarKind.Null, null!);
    private static HumlSequence Seq() => new(new List<HumlNode>());

    // ------------------------------------------- LenientEnumConverter<TEnum> (non-nullable)

    private static LenientEnumConverter<ModuleStatus> StatusConverter() =>
        new(ModuleStatus.Development, "status");

    [Fact]
    public void LenientEnum_KnownString_Maps()
    {
        Assert.Equal(ModuleStatus.Production, StatusConverter().Read(Str("production")));
    }

    [Fact]
    public void LenientEnum_StringIsCaseInsensitive()
    {
        Assert.Equal(ModuleStatus.Beta, StatusConverter().Read(Str("BETA")));
    }

    [Fact]
    public void LenientEnum_UnknownString_FallsBack()
    {
        Assert.Equal(ModuleStatus.Development, StatusConverter().Read(Str("prod")));
    }

    [Fact]
    public void LenientEnum_ValidIntegerOrdinal_Maps()
    {
        // QC-01 regression: Enum.IsDefined(typeof(TEnum), long) threw ArgumentException for ANY
        // integer against these int-backed enums, hard-failing the manifest parse.
        Assert.Equal(ModuleStatus.Production, StatusConverter().Read(Int(2)));
    }

    [Fact]
    public void LenientEnum_OutOfRangeInteger_FallsBack()
    {
        Assert.Equal(ModuleStatus.Development, StatusConverter().Read(Int(99)));
    }

    [Fact]
    public void LenientEnum_IntegerAboveLongMaxValue_FallsBack()
    {
        // Huml.Net 0.2.0-rc.2 reads such a literal as a ulong (huml-dotnet #55); it must soft-fail like any other.
        Assert.Equal(ModuleStatus.Development, StatusConverter().Read(new HumlScalar(ScalarKind.Integer, ulong.MaxValue)));
    }

    [Fact]
    public void LenientEnum_NullScalar_FallsBack()
    {
        Assert.Equal(ModuleStatus.Development, StatusConverter().Read(Null()));
    }

    [Fact]
    public void LenientEnum_WrongNodeKind_FallsBack()
    {
        Assert.Equal(ModuleStatus.Development, StatusConverter().Read(Seq()));
    }

    /// <summary>
    /// Synthetic enum: keeps multi-word kebab-case mapping pinned after ModuleHighlightMode lost
    /// its only multi-word member (UpdateAvailable → Updated, TASK-099).
    /// </summary>
    private enum MultiWordProbe
    {
        None,
        UpdateAvailable,
    }

    [Fact]
    public void LenientEnum_MultiWordMember_MapsFromKebabStringAndInteger()
    {
        var converter = new LenientEnumConverter<MultiWordProbe>(MultiWordProbe.None, "probe");
        Assert.Equal(MultiWordProbe.UpdateAvailable, converter.Read(Str("update-available")));
        Assert.Equal(MultiWordProbe.UpdateAvailable, converter.Read(Int(1)));
    }

    [Fact]
    public void LenientEnum_HighlightUpdated_MapsFromStringAndInteger()
    {
        // "updated" is the canonical value post-TASK-099 (was "update-available").
        var converter = new LenientEnumConverter<ModuleHighlightMode>(ModuleHighlightMode.None, "highlight");
        Assert.Equal(ModuleHighlightMode.Updated, converter.Read(Str("updated")));
        Assert.Equal(ModuleHighlightMode.Updated, converter.Read(Int(2)));
    }

    // --------------------------------------- LenientNullableEnumConverter<TEnum> (nullable)

    private static LenientNullableEnumConverter<RadKitLogLevel> LogLevelConverter() =>
        new("log-level");

    [Fact]
    public void LenientNullableEnum_NullScalar_ReturnsNull()
    {
        Assert.Null(LogLevelConverter().Read(Null()));
    }

    [Fact]
    public void LenientNullableEnum_KnownString_Maps()
    {
        Assert.Equal(RadKitLogLevel.Warning, LogLevelConverter().Read(Str("warning")));
    }

    [Fact]
    public void LenientNullableEnum_UnknownString_ReturnsNull()
    {
        Assert.Null(LogLevelConverter().Read(Str("chatty")));
    }

    [Fact]
    public void LenientNullableEnum_ValidIntegerOrdinal_Maps()
    {
        // QC-01 regression — nullable twin of LenientEnum_ValidIntegerOrdinal_Maps.
        Assert.Equal(RadKitLogLevel.Warning, LogLevelConverter().Read(Int(3)));
    }

    [Fact]
    public void LenientNullableEnum_OutOfRangeInteger_ReturnsNull()
    {
        Assert.Null(LogLevelConverter().Read(Int(42)));
    }

    [Fact]
    public void LenientNullableEnum_IntegerAboveLongMaxValue_ReturnsNull()
        => Assert.Null(LogLevelConverter().Read(new HumlScalar(ScalarKind.Integer, ulong.MaxValue)));

    [Fact]
    public void LenientNullableEnum_WrongNodeKind_ReturnsNull()
    {
        Assert.Null(LogLevelConverter().Read(Seq()));
    }

    // TASK-394: the manifest's output key, the same converter claimed for OutputPresentation?.
    private static LenientNullableEnumConverter<RadKit.Revit.SDK.Config.OutputPresentation> OutputConverter() => new("output");

    [Fact]
    public void OutputPresentation_StringsAndOrdinals_Map_AndAnythingElseReadsAsUnset()
    {
        Assert.Equal(RadKit.Revit.SDK.Config.OutputPresentation.Toast, OutputConverter().Read(Str("toast")));
        Assert.Equal(RadKit.Revit.SDK.Config.OutputPresentation.Window, OutputConverter().Read(Str("window")));
        Assert.Equal(RadKit.Revit.SDK.Config.OutputPresentation.Window, OutputConverter().Read(Int(1)));
        Assert.Null(OutputConverter().Read(Str("popup")));
        Assert.Null(OutputConverter().Read(Int(2)));
        Assert.Null(OutputConverter().Read(Null()));
        Assert.Null(OutputConverter().Read(Seq()));
    }

    // ------------------------------------------------- full-pipeline integer-scalar smoke

    [Fact]
    public void Manifest_IntegerEnumScalars_DeserializeThroughThePipeline()
    {
        // Proves Huml.Net actually routes integer scalars into the lenient converters
        // (ScalarKind.Integer end-to-end), not just that Read handles a hand-built node.
        const string huml = """
            %HUML v0.2.0
            guid: "CCCCCCCC-DDDD-EEEE-FFFF-000000000001"
            id: "test.integerenums"
            name: "Integer Enum Test Module"
            description: "TASK-063 integer-scalar enum pipeline test"
            version: "1.0.0"
            status: 2
            highlight: 1
            log-level: 4
            author: "Test"
            min-core-version: "1.0.0"
            min-revit-version: 2026
            assembly: "TestModule.dll"
            entry-type: "TestModule.TestModule"
            ribbon:: []
            """;

        var options = new HumlOptions
        {
            PropertyNamingPolicy = HumlNamingPolicy.KebabCase,
            Converters = new List<HumlConverter> { new LenientEnumConverterFactory() },
        };

        var manifest = HumlApi.Deserialize<ModuleManifest>(huml, options)!;

        Assert.Equal(ModuleStatus.Production, manifest.Status);
        Assert.Equal(ModuleHighlightMode.New, manifest.Highlight);
        Assert.Equal(RadKitLogLevel.Error, manifest.LogLevel);
    }
}
