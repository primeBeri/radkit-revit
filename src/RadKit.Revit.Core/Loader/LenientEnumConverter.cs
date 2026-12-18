using System;
using System.Collections.Generic;
using System.Globalization;
using Huml.Net.Parser;
using Huml.Net.Serialization;
using Huml.Net.Versioning;
using Serilog;

namespace RadKit.Revit.Core.Loader;

/// <summary>
/// Huml.Net lenient-enum converter for a single non-nullable enum <typeparamref name="TEnum"/> —
/// an unrecognised HUML string/integer scalar logs a warning and returns a safe fallback instead of
/// throwing <c>HumlDeserializeException</c> and aborting the entire manifest parse (TASK-060/061).
/// See <see cref="LenientEnumConverterFactory"/> for how instances of this class are produced and
/// registered, and <see cref="LenientNullableEnumConverter{TEnum}"/> for the nullable counterpart
/// (used where "invalid" must be distinguishable from "explicitly the fallback value" — see
/// <c>ModuleManifest.LogLevel</c>).
/// </summary>
internal sealed class LenientEnumConverter<TEnum> : HumlConverter<TEnum> where TEnum : struct, Enum
{
    private readonly TEnum _fallback;
    private readonly string _fieldHint;
    private readonly Dictionary<string, TEnum> _byHumlName;
    private readonly Dictionary<long, TEnum> _byNumeric;
    private readonly string _allowedValuesText;
    private readonly string _fallbackHumlName;

    /// <param name="fallback">Value returned when the HUML value is missing/unrecognised.</param>
    /// <param name="fieldHint">
    /// Human-readable field name for the warning message (e.g. <c>"status"</c>). Converters receive
    /// only the value node, not the enclosing property name, so this is supplied by the caller.
    /// </param>
    public LenientEnumConverter(TEnum fallback, string fieldHint)
    {
        _fallback = fallback;
        _fieldHint = fieldHint;

        // Mirror Huml.Net's own native enum-name mapping (EnumNameCache: policy.ConvertName(member),
        // exact match then case-insensitive fallback) so a value this converter accepts is identical
        // to what native deserialization would have accepted, and vice versa.
        _byHumlName = new Dictionary<string, TEnum>(StringComparer.OrdinalIgnoreCase);
        _byNumeric = new Dictionary<long, TEnum>();
        var names = new List<string>();
        foreach (var member in Enum.GetValues<TEnum>())
        {
            var humlName = HumlNamingPolicy.KebabCase.ConvertName(member.ToString());
            _byHumlName[humlName] = member;
            // Convert.ToInt64 per member is safe for any underlying enum type;
            // Enum.IsDefined(Type, object) is NOT — it throws ArgumentException when the boxed
            // lookup value's type (Int64 here) differs from the enum's underlying type (Int32).
            _byNumeric[Convert.ToInt64(member)] = member;
            names.Add(humlName);
        }
        _allowedValuesText = string.Join(", ", names);
        _fallbackHumlName = HumlNamingPolicy.KebabCase.ConvertName(fallback.ToString());
    }

    /// <inheritdoc />
    public override TEnum Read(HumlNode node)
    {
        switch (node)
        {
            case HumlScalar { Kind: ScalarKind.String } scalar:
                var raw = scalar.Value as string ?? string.Empty;
                if (_byHumlName.TryGetValue(raw, out var match))
                    return match;
                Warn(raw, node.Line);
                return _fallback;

            case HumlScalar { Kind: ScalarKind.Integer } intScalar:
                // A long, or since Huml.Net 0.2.0-rc.2 a ulong above long.MaxValue (huml-dotnet #55): never a member.
                if (intScalar.Value is long numeric && _byNumeric.TryGetValue(numeric, out var byOrdinal))
                    return byOrdinal;
                Warn(Convert.ToString(intScalar.Value, CultureInfo.InvariantCulture) ?? "", node.Line);
                return _fallback;

            default:
                Warn(node.GetType().Name, node.Line);
                return _fallback;
        }
    }

    /// <inheritdoc />
    public override void Write(HumlWriterContext context, TEnum value)
    {
        // Not used for deserialization-only flow (no-op).
    }

    private void Warn(string raw, int line) =>
        Log.Warning(
            "module.huml: [line {Line}] unrecognised {Field} value \"{Value}\" — expected one of: " +
            "{AllowedValues}; defaulting to \"{Fallback}\"",
            line, _fieldHint, raw, _allowedValuesText, _fallbackHumlName);
}

/// <summary>
/// Nullable counterpart of <see cref="LenientEnumConverter{TEnum}"/> — an unrecognised value warns
/// and falls back to <see langword="null"/> instead of a fixed member. Use this over the non-nullable
/// converter when a property's "absent" semantic already means something (e.g.
/// <c>ModuleManifest.LogLevel</c> null → falls back to the global level), which a value-returning
/// <see cref="HumlConverter{T}.Read"/> for a non-nullable <c>T</c> cannot express.
/// </summary>
internal sealed class LenientNullableEnumConverter<TEnum> : HumlConverter<TEnum?> where TEnum : struct, Enum
{
    private readonly string _fieldHint;
    private readonly Dictionary<string, TEnum> _byHumlName;
    private readonly Dictionary<long, TEnum> _byNumeric;
    private readonly string _allowedValuesText;

    /// <param name="fieldHint">Human-readable field name for the warning message.</param>
    public LenientNullableEnumConverter(string fieldHint)
    {
        _fieldHint = fieldHint;

        _byHumlName = new Dictionary<string, TEnum>(StringComparer.OrdinalIgnoreCase);
        _byNumeric = new Dictionary<long, TEnum>();
        var names = new List<string>();
        foreach (var member in Enum.GetValues<TEnum>())
        {
            var humlName = HumlNamingPolicy.KebabCase.ConvertName(member.ToString());
            _byHumlName[humlName] = member;
            // Same underlying-type-safe numeric map as LenientEnumConverter<TEnum> — see the
            // comment there for why Enum.IsDefined(Type, object) must not be used.
            _byNumeric[Convert.ToInt64(member)] = member;
            names.Add(humlName);
        }
        _allowedValuesText = string.Join(", ", names);
    }

    /// <inheritdoc />
    public override TEnum? Read(HumlNode node)
    {
        switch (node)
        {
            case HumlScalar { Kind: ScalarKind.Null }:
                return null;

            case HumlScalar { Kind: ScalarKind.String } scalar:
                var raw = scalar.Value as string ?? string.Empty;
                if (_byHumlName.TryGetValue(raw, out var match))
                    return match;
                Warn(raw, node.Line);
                return null;

            case HumlScalar { Kind: ScalarKind.Integer } intScalar:
                // A long, or since Huml.Net 0.2.0-rc.2 a ulong above long.MaxValue (huml-dotnet #55): never a member.
                if (intScalar.Value is long numeric && _byNumeric.TryGetValue(numeric, out var byOrdinal))
                    return byOrdinal;
                Warn(Convert.ToString(intScalar.Value, CultureInfo.InvariantCulture) ?? "", node.Line);
                return null;

            default:
                Warn(node.GetType().Name, node.Line);
                return null;
        }
    }

    /// <inheritdoc />
    public override void Write(HumlWriterContext context, TEnum? value)
    {
        // Not used for deserialization-only flow (no-op).
    }

    private void Warn(string raw, int line) =>
        Log.Warning(
            "module.huml: [line {Line}] unrecognised {Field} value \"{Value}\" — expected one of: " +
            "{AllowedValues}; defaulting to absent (null)",
            line, _fieldHint, raw, _allowedValuesText);
}

/// <summary>
/// Single <see cref="HumlConverterFactory"/> serving every soft-fail enum in the module.huml schema
/// (TASK-061 — supersedes the bespoke per-enum <c>HighlightModeConverter</c> from TASK-060, which this
/// factory folds in as one of three cases). Registered once in <c>ModuleLoader.cs</c>'s
/// <c>KebabCaseOptions.Converters</c>.
/// <para>
/// Add a new soft-fail enum here rather than writing another bespoke converter class — see
/// <c>.claude/rules/huml.md</c>'s "decide the failure mode" rule for the soft-fail/hard-fail decision
/// this factory implements one branch of; hard-fail fields (<c>ButtonType</c> et al.) are deliberately
/// NOT claimed here and keep throwing <c>HumlDeserializeException</c> on Huml.Net's native path.
/// </para>
/// </summary>
internal sealed class LenientEnumConverterFactory : HumlConverterFactory
{
    /// <inheritdoc />
    public override bool CanConvert(Type typeToConvert) =>
        typeToConvert == typeof(SDK.ModuleStatus) ||
        typeToConvert == typeof(SDK.Config.ModuleHighlightMode) ||
        typeToConvert == typeof(SDK.RadKitLogLevel?) ||
        typeToConvert == typeof(SDK.Config.OutputPresentation?);

    /// <inheritdoc />
    public override HumlConverter? CreateConverter(Type typeToConvert, HumlOptions options)
    {
        if (typeToConvert == typeof(SDK.ModuleStatus))
            return new LenientEnumConverter<SDK.ModuleStatus>(SDK.ModuleStatus.Development, "status");

        if (typeToConvert == typeof(SDK.Config.ModuleHighlightMode))
            return new LenientEnumConverter<SDK.Config.ModuleHighlightMode>(SDK.Config.ModuleHighlightMode.None, "highlight");

        // Claimed directly (not left to ConverterCache's Nullable<T> auto-unwrap) so an invalid
        // log-level falls back to null — the field's "absent" semantic (global level) — rather than
        // to a fixed member, which the non-nullable LenientEnumConverter<T> cannot express.
        if (typeToConvert == typeof(SDK.RadKitLogLevel?))
            return new LenientNullableEnumConverter<SDK.RadKitLogLevel>("log-level");

        // TASK-394: likewise absent on a typo, so a button inherits its module's output and a module Core's default.
        if (typeToConvert == typeof(SDK.Config.OutputPresentation?))
            return new LenientNullableEnumConverter<SDK.Config.OutputPresentation>("output");

        return null;
    }
}
