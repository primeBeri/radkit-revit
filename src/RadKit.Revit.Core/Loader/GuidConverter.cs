using System;
using Huml.Net.Parser;
using Huml.Net.Serialization;

namespace RadKit.Revit.Core.Loader;

/// <summary>
/// Huml.Net custom converter that parses a quoted HUML string scalar as a <see cref="Guid"/>.
/// Huml.Net reads a Guid natively since 0.2.0-rc.2 (huml-dotnet #57), and a registered converter still wins. Kept because
/// its error names the bad value, which the built-in one does not (huml-dotnet #63): ModuleLoader folds it into the
/// module's ErrorMessage. Remove it once #63 ships.
/// </summary>
internal sealed class GuidConverter : HumlConverter<Guid>
{
    public static readonly GuidConverter Instance = new();

    public override Guid Read(HumlNode node)
    {
        if (node is HumlScalar scalar)
        {
            var raw = scalar.Value?.ToString() ?? string.Empty;
            if (Guid.TryParse(raw, out var guid))
                return guid;

            // guid is a hard-fail identity field (TASK-061 — see .claude/rules/huml.md's "decide the
            // failure mode" rule) — a malformed value cannot be safely defaulted, so this still
            // throws and aborts the module's load. The point of naming the value + line here (instead
            // of letting a context-free Guid.Parse FormatException bubble up) is that ModuleLoader
            // folds this message into the module's user-facing ErrorMessage.
            throw new InvalidOperationException(
                $"[line {node.Line}] \"{raw}\" is not a valid GUID.");
        }

        throw new InvalidOperationException(
            $"[line {node.Line}] Expected a scalar value for Guid, got {node.GetType().Name}.");
    }

    public override void Write(HumlWriterContext context, Guid value)
    {
        // Not used for deserialization — no-op.
    }
}
