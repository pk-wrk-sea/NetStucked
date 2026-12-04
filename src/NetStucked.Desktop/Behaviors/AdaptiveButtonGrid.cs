using System.Windows;
using System.Windows.Controls.Primitives;

namespace NetStucked.Desktop.Behaviors;

// Keep complete action captions: use one column when their natural widths no longer fit.
public sealed class AdaptiveButtonGrid : UniformGrid
{
    protected override Size MeasureOverride(Size available)
    {
        double required = 0;
        foreach (UIElement child in Children)
        {
            child.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            required = Math.Max(required, child.DesiredSize.Width);
        }
        int columns = required * Children.Count > available.Width ? 1 : Math.Max(1, Children.Count);
        if (Columns != columns) Columns = columns;
        return base.MeasureOverride(available);
    }
}
