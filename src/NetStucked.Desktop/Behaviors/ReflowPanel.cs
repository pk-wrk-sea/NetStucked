using System.Windows;
using System.Windows.Controls;

namespace NetStucked.Desktop.Behaviors;

/// <summary>Two equal columns where space permits, otherwise two natural-height rows.</summary>
public sealed class ReflowPanel : Panel
{
    private const double Gap = 12;
    private const double ColumnWidth = 300;
    protected override Size MeasureOverride(Size available)
    {
        bool stacked = available.Width < 2 * ColumnWidth + Gap;
        double width = stacked ? available.Width : (available.Width - Gap) / 2;
        double height = 0, desiredWidth = 0;
        foreach (UIElement item in InternalChildren)
        {
            item.Measure(new Size(width, available.Height));
            desiredWidth = Math.Max(desiredWidth, item.DesiredSize.Width);
            height = stacked ? height + item.DesiredSize.Height : Math.Max(height, item.DesiredSize.Height);
        }
        return stacked ? new(desiredWidth, height + Gap) : new(desiredWidth * 2 + Gap, height);
    }

    protected override Size ArrangeOverride(Size size)
    {
        bool stacked = size.Width < 2 * ColumnWidth + Gap;
        double width = stacked ? size.Width : (size.Width - Gap) / 2, offset = 0;
        foreach (UIElement item in InternalChildren)
        {
            item.Arrange(stacked ? new Rect(0, offset, width, item.DesiredSize.Height) : new Rect(offset, 0, width, size.Height));
            offset += (stacked ? item.DesiredSize.Height : width) + Gap;
        }
        return size;
    }
}
