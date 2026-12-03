using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace NetStucked.Desktop.Behaviors;

/// <summary>A split workspace becomes a two-choice view when the two panes no longer fit.
/// The existing visual trees stay attached, including live grids, bindings and selection.</summary>
public sealed class AdaptivePaneGrid : Grid
{
    private static readonly DependencyPropertyKey CompactKey = DependencyProperty.RegisterReadOnly(nameof(IsCompact),
        typeof(bool), typeof(AdaptivePaneGrid), new FrameworkPropertyMetadata(false));
    public static readonly DependencyProperty IsCompactProperty = CompactKey.DependencyProperty;
    public bool IsCompact => (bool)GetValue(IsCompactProperty);
    private static readonly DependencyPropertyKey DetailKey = DependencyProperty.RegisterReadOnly(nameof(IsShowingDetail),
        typeof(bool), typeof(AdaptivePaneGrid), new FrameworkPropertyMetadata(false));
    public static readonly DependencyProperty IsShowingDetailProperty = DetailKey.DependencyProperty;
    public bool IsShowingDetail => (bool)GetValue(IsShowingDetailProperty);
    public string? DetailLabel { get; set; }
    public string FirstLabel { get; set; } = "Inputs";
    public string SecondLabel { get; set; } = "Results";
    public double CompactBelow { get; set; } = 760;

    private readonly StackPanel _choices = new() { Orientation = Orientation.Horizontal, Margin = new(0, 0, 0, 5) };
    private readonly RadioButton _firstChoice = new(), _secondChoice = new();
    private UIElement? _first, _second, _actions;
    private GridSplitter? _splitter;
    private int _selectedPane;

    protected override void OnInitialized(EventArgs e)
    {
        base.OnInitialized(e);
        foreach (UIElement child in Children)
        {
            if (child is GridSplitter splitter) _splitter = splitter;
            else if (GetRow(child) == 1) _actions = child;
            else if (GetColumn(child) == 2) _second = child;
            else _first = child;
        }
        AddChoice(_firstChoice, FirstLabel);
        AddChoice(_secondChoice, SecondLabel);
        if (DetailLabel is { } detail)
        {
            var detailChoice = new RadioButton();
            AddChoice(detailChoice, detail);
            detailChoice.Checked += (_, _) => SelectPane(2);
        }
        _firstChoice.IsChecked = true;
        _choices.Visibility = Visibility.Collapsed;
        _firstChoice.Checked += (_, _) => SelectPane(0);
        _secondChoice.Checked += (_, _) => SelectPane(1);
        Children.Add(_choices);
        ClipToBounds = true;
    }

    private void AddChoice(RadioButton button, string label)
    {
        button.Content = label;
        button.MinHeight = 28;
        button.VerticalContentAlignment = VerticalAlignment.Center;
        button.Margin = new(2, 0, 12, 0);
        button.SetResourceReference(Control.ForegroundProperty, "TextBrush");
        AutomationProperties.SetName(button, label);
        _choices.Children.Add(button);
    }

    private void SelectPane(int index)
    {
        _selectedPane = index;
        ApplyVisibility();
        InvalidateMeasure();
    }

    private void ApplyVisibility()
    {
        SetValue(DetailKey, IsCompact && _selectedPane == 2);
        if (_first is not null) _first.Visibility = !IsCompact || _selectedPane == 0 ? Visibility.Visible : Visibility.Collapsed;
        if (_second is not null) _second.Visibility = !IsCompact || _selectedPane != 0 ? Visibility.Visible : Visibility.Collapsed;
        if (_splitter is not null) _splitter.IsEnabled = !IsCompact;
        _choices.Visibility = IsCompact ? Visibility.Visible : Visibility.Collapsed;
    }

    protected override Size MeasureOverride(Size available)
    {
        bool compact = available.Width < CompactBelow;
        if (IsCompact != compact)
        {
            if (compact && _first?.IsKeyboardFocusWithin == true) _firstChoice.IsChecked = true;
            if (compact && _second?.IsKeyboardFocusWithin == true && _selectedPane != 2) _secondChoice.IsChecked = true;
            SetValue(CompactKey, compact);
            ApplyVisibility();
        }
        if (!compact || _first is null || _second is null) return base.MeasureOverride(available);
        _choices.Measure(available);
        _actions?.Measure(available);
        double chrome = _choices.DesiredSize.Height + (_actions?.DesiredSize.Height ?? 0);
        var pane = _selectedPane != 0 ? _second : _first;
        pane.Measure(new Size(available.Width, Math.Max(0, available.Height - chrome)));
        return new(Math.Min(available.Width, Math.Max(pane.DesiredSize.Width, _choices.DesiredSize.Width)),
            Math.Min(available.Height, pane.DesiredSize.Height + chrome));
    }

    protected override Size ArrangeOverride(Size size)
    {
        if (!IsCompact || _first is null || _second is null) return base.ArrangeOverride(size);
        double header = Math.Min(size.Height, _choices.DesiredSize.Height);
        double footer = Math.Min(size.Height - header, _actions?.DesiredSize.Height ?? 0);
        _choices.Arrange(new Rect(0, 0, size.Width, header));
        (_selectedPane != 0 ? _second : _first).Arrange(new Rect(0, header, size.Width, size.Height - header - footer));
        _actions?.Arrange(new Rect(0, size.Height - footer, size.Width, footer));
        _splitter?.Arrange(new Rect(0, 0, 0, 0));
        return size;
    }
}
