using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Linq;
using System.Text;
using Huml.Net;
using Huml.Net.Versioning;
using RadKit.Revit.SDK;

namespace RadKit.Revit.Core.Services;

/// <summary>
/// A module's <c>settings.huml</c> in its data directory: what <see cref="IRadKitServiceProvider.GetSettings{T}()"/> and
/// <see cref="IRadKitServiceProvider.SaveSettings{T}(T)"/> read and write (TASK-086).
/// </summary>
/// <remarks>
/// Huml.Net only ever sees BCL shapes here; <see cref="SettingsTree"/> maps them to the module's type, so no module
/// type enters Huml.Net's static caches (see its remarks). The file is shared by every Revit year and process, so a
/// save writes a temporary file beside it and moves it over the old one: a reader never sees half a file.
/// </remarks>
internal sealed class ModuleSettingsStore
{
    internal const string FileName = "settings.huml";

    /// <summary>The options for this format: no naming policy or converters, as only BCL shapes pass through.</summary>
    private static readonly HumlOptions Options = new();

    private static readonly UTF8Encoding Utf8NoBom = new(encoderShouldEmitUTF8Identifier: false);

    // How long a read or the move waits out another program or Revit session holding the file: about two seconds.
    private const int BusyAttempts = 20;
    private static readonly TimeSpan BusyRetryDelay = TimeSpan.FromMilliseconds(100);

    private readonly string _directory;
    private readonly IRadKitLogger _log;
    private readonly string _fileName;

    /// <param name="fileName"><see cref="FileName"/>, or a named file's <c>settings.{name}.huml</c>
    /// (<see cref="ModuleSettingsName"/>, TASK-279): the unreadable copies and temporary files go by the same name.</param>
    public ModuleSettingsStore(string directory, IRadKitLogger log, string fileName = FileName)
    {
        _directory = directory;
        _fileName = fileName;
        FilePath = Path.Combine(directory, fileName);
        _log = log;
    }

    public string FilePath { get; }

    /// <summary>The saved settings, or the defaults when there are none or they cannot be read. Never throws.</summary>
    public T Load<T>() where T : class, new()
    {
        string text;
        try
        {
            // Waits out a virus scan or a sync client: defaults given here replace the user's values at the next save.
            text = WhileTheFileIsBusy(ReadText);
        }
        catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
        {
            _log.Debug("No saved settings at {SettingsPath}: using the defaults", FilePath);
            return new T();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _log.Warning(ex, "Settings at {SettingsPath} could not be read: using the defaults", FilePath);
            return new T();
        }

        if (string.IsNullOrWhiteSpace(text))
        {
            // Not a file a save writes: an interrupted write or a power cut, so say so before a save makes it final.
            _log.Warning("Settings at {SettingsPath} are empty: using the defaults", FilePath);
            return new T();
        }

        if (!TryParse(text, out var tree, out var error))
        {
            var copy = PreserveUnreadable(text);
            _log.Warning(error, "Settings at {SettingsPath} could not be parsed: using the defaults. The file is kept as {SettingsCopy}",
                FilePath, copy ?? "(the copy could not be made)");
            return new T();
        }

        return SettingsTree.ToObject<T>(tree, (key, type, failure) => _log.Warning(
            "Settings key {SettingsKey} in {SettingsPath} could not be set as a {SettingsType} ({SettingsError}): its default is kept",
            key, FilePath, type.Name, failure.Message));
    }

    /// <summary>
    /// Writes <paramref name="settings"/>, keeping the file's top-level keys that <typeparamref name="T"/> does not
    /// have: they belong to the module's other settings classes, or to its newer version in another Revit year. Throws
    /// <see cref="NotSupportedException"/> for an unsupported property type (nothing written), and
    /// <see cref="IOException"/> or <see cref="UnauthorizedAccessException"/> when the file cannot be written.
    /// </summary>
    public void Save<T>(T settings) where T : class
    {
        ArgumentNullException.ThrowIfNull(settings);
        var tree = SettingsTree.ToTree(settings);
        KeepOtherKeys(tree, settings.GetType());
        var bytes = Utf8NoBom.GetBytes(HumlSerializer.Serialize(tree, Options));
        SweepStaleTemporaryFiles();

        var temporary = $"{FilePath}.{Guid.NewGuid():N}.tmp"; // unique: two Revit sessions may save at once
        try
        {
            using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                stream.Write(bytes);
                stream.Flush(flushToDisk: true); // on disk before the move, so a power cut cannot leave an empty file
            }
            MoveIntoPlace(temporary);
        }
        finally
        {
            try { File.Delete(temporary); } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
    }

    private void KeepOtherKeys(Dictionary<string, object?> tree, Type type)
    {
        string text;
        try
        {
            // Waits out another session's save like the move does; any other failure stops this save, because
            // writing without the file's other keys would delete them.
            text = WhileTheFileIsBusy(ReadText);
        }
        catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
        {
            return; // no file yet: nothing to keep
        }

        if (string.IsNullOrWhiteSpace(text))
            return;
        if (!TryParse(text, out var existing, out _))
        {
            PreserveUnreadable(text); // the save is about to replace it
            return;
        }

        var own = SettingsTree.KeysOf(type);
        foreach (var (key, value) in existing)
            if (!own.Contains(SettingsTree.Normalise(key)) && !tree.ContainsKey(key))
                tree[key] = value; // BCL shapes from Huml.Net, written back as they were read
    }

    private string ReadText()
    {
        using var reader = new StreamReader(OpenForReading(FilePath), Encoding.UTF8);
        return reader.ReadToEnd();
    }

    private static bool TryParse(
        string text, [NotNullWhen(true)] out Dictionary<string, object?>? tree, [NotNullWhen(false)] out Exception? error)
    {
        if (HoldsOnlyTheVersionHeader(text))
        {
            // What Huml.Net 0.2.0-rc.1 wrote for a class with nothing to save, and its parser rejects as an empty document
            // (huml-dotnet #53). rc.2 writes {} instead, but files already on disk must still load.
            (tree, error) = (new Dictionary<string, object?>(StringComparer.Ordinal), null);
            return true;
        }
        try
        {
            tree = HumlSerializer.Deserialize<Dictionary<string, object?>>(text, Options);
            if (tree is not null)
            {
                error = null;
                return true;
            }
            error = new FormatException("The document is empty.");
            return false;
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            (tree, error) = (null, ex);
            return false;
        }
    }

    private static bool HoldsOnlyTheVersionHeader(string text)
        => text.Split('\n').All(line => line.Trim() is "" || line.TrimStart().StartsWith("%HUML", StringComparison.Ordinal));

    /// <summary>
    /// Copies an unreadable file beside itself before anything can replace it, once per content. Returns the copy's
    /// path, or <see langword="null"/> if it could not be made.
    /// </summary>
    private string? PreserveUnreadable(string text)
    {
        try
        {
            foreach (var earlier in Directory.EnumerateFiles(_directory, _fileName + ".unreadable-*"))
                if (File.ReadAllText(earlier) == text)
                    return earlier;
            var copy = $"{FilePath}.unreadable-{DateTimeOffset.Now:yyyyMMdd-HHmmss-fff}";
            File.WriteAllText(copy, text, Utf8NoBom);
            return copy;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>
    /// Opens the file to read, sharing write and delete, so another Revit session can save (move a new file over this
    /// one) while it is being read.
    /// </summary>
    internal static FileStream OpenForReading(string path)
        => new(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);

    /// <summary>
    /// Moves the new file over the old one. Windows refuses while another session has the old file open to read, which
    /// lasts milliseconds, so this retries for up to about two seconds before letting the error out.
    /// </summary>
    private void MoveIntoPlace(string temporary)
        => WhileTheFileIsBusy(() =>
        {
            File.Move(temporary, FilePath, overwrite: true);
            return true;
        });

    /// <summary>
    /// Runs <paramref name="action"/>, retrying while another program or Revit session holds the file (about two
    /// seconds at most), then lets the failure out.
    /// </summary>
    private static TResult WhileTheFileIsBusy<TResult>(Func<TResult> action)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                return action();
            }
            // Only what waiting can cure: Windows reports "open in another session" as access denied or a sharing
            // violation. A full disk or a missing folder fails at once.
            catch (Exception ex) when (attempt < BusyAttempts
                                       && (ex is UnauthorizedAccessException || (ex is IOException && (ex.HResult & 0xFFFF) is 32 or 33)))
            {
                System.Threading.Thread.Sleep(BusyRetryDelay);
            }
        }
    }

    /// <summary>Deletes temporary files over an hour old: a save interrupted by a crash leaves one behind.</summary>
    private void SweepStaleTemporaryFiles()
    {
        try
        {
            foreach (var stale in Directory.EnumerateFiles(_directory, _fileName + ".*.tmp"))
                if (File.GetLastWriteTimeUtc(stale) < DateTime.UtcNow.AddHours(-1))
                    File.Delete(stale);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _log.Debug("Could not sweep old temporary settings files beside {SettingsPath}: {Error}", FilePath, ex.Message);
        }
    }
}
