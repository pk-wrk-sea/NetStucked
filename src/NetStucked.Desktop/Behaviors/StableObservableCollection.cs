using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;

namespace NetStucked.Desktop.Behaviors;

public interface IStableUpdates
{
    event EventHandler? BeforeUpdate;
    event EventHandler? AfterUpdate;
}

public sealed class StableObservableCollection<T> : ObservableCollection<T>, IStableUpdates
{
    public event EventHandler? BeforeUpdate;
    public event EventHandler? AfterUpdate;
    // New sessions have no scroll/selection to retain. Publish their initial source
    // once, instead of forcing WPF to process thousands of collection-add events.
    public void ReplaceAll(IEnumerable<T> values)
    {
        CheckReentrancy();
        Items.Clear();
        foreach (var value in values) Items.Add(value);
        OnPropertyChanged(new PropertyChangedEventArgs(nameof(Count)));
        OnPropertyChanged(new PropertyChangedEventArgs("Item[]"));
        OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));
    }
    public void Update(Action action)
    {
        BeforeUpdate?.Invoke(this, EventArgs.Empty);
        try { action(); }
        finally { AfterUpdate?.Invoke(this, EventArgs.Empty); }
    }
}
