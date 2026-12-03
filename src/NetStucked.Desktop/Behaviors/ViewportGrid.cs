using System.Windows;
using System.Windows.Controls;

namespace NetStucked.Desktop.Behaviors;

// Give star-sized result tables a finite viewport. Extra height is scrollable when
// wrapped form fields and the table's minimum height exceed the visible page.
public sealed class ViewportGrid : Grid
{
    public static readonly DependencyProperty ViewportHeightProperty = DependencyProperty.Register(nameof(ViewportHeight),
        typeof(double), typeof(ViewportGrid), new FrameworkPropertyMetadata(0d, FrameworkPropertyMetadataOptions.AffectsMeasure));

    public double ViewportHeight { get => (double)GetValue(ViewportHeightProperty); set => SetValue(ViewportHeightProperty, value); }

    protected override Size MeasureOverride(Size available)
    {
        double height = Math.Max(1, ViewportHeight - Margin.Top - Margin.Bottom);
        var desired = base.MeasureOverride(new Size(available.Width, Math.Min(height, available.Height)));
        return new(desired.Width, Math.Max(desired.Height, Math.Min(height, available.Height)));
    }
}
