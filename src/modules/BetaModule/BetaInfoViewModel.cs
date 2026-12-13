using System.ComponentModel;

namespace BetaModule;

/// <summary>
/// The state Beta's info window binds to (TASK-327). It reports its own changes and exposes only text and number
/// properties: the one form of binding to a module type that lets the module unload in session (wpf.md).
/// </summary>
internal sealed class BetaInfoViewModel : INotifyPropertyChanged
{
    private string _refreshed = string.Empty;
    private int _count;

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>When the window was last refreshed, as text.</summary>
    public string Refreshed
    {
        get => _refreshed;
        private set { _refreshed = value; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Refreshed))); }
    }

    /// <summary>How many times the window has been refreshed.</summary>
    public int Count
    {
        get => _count;
        private set { _count = value; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Count))); }
    }

    public void Refresh()
    {
        Count++;
        Refreshed = $"last at {System.DateTimeOffset.Now:HH:mm:ss}";
    }
}
