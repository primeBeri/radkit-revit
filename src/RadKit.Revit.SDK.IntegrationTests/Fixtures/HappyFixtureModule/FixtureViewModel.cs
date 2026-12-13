using System.ComponentModel;

namespace RadKit.Fixtures.HappyFixtureModule;

/// <summary>
/// A module view model that reports its own changes, with a text, a number and a module-enum property (TASK-327):
/// the headless tests bind a WPF element to each and check whether the module can still unload.
/// </summary>
public sealed class FixtureViewModel : INotifyPropertyChanged
{
    private string _status = "Ready";
    private int _count = 3;

    public event PropertyChangedEventHandler? PropertyChanged;

    public string Status
    {
        get => _status;
        set { _status = value; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Status))); }
    }

    public int Count
    {
        get => _count;
        set { _count = value; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Count))); }
    }

    public FixtureUnits Units { get; set; } = FixtureUnits.Metres;
}
