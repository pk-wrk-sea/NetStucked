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
    public bool PreserveMinimumContent { get; set; }

    protected override Size MeasureOverride(Size available)
    {
        double height = Math.Max(1, ViewportHeight - Margin.Top - Margin.Bottom);
        var desired = base.MeasureOverride(new Size(available.Width, Math.Min(height, available.Height)));
        if (PreserveMinimumContent)
        {
            // Grid can clip the desired size of a star row even when a descendant
            // has a minimum height. Give the outer scroller the full required extent.
            // Never measure a DataGrid with infinite height: retain its finite viewport.
            double required = MinimumContentHeight(this);
            if (required > height)
            {
                height = required;
                desired = base.MeasureOverride(new Size(available.Width, height));
            }
        }
        return new(desired.Width, Math.Max(desired.Height, Math.Min(height, available.Height)));
    }

    private static double MinimumContentHeight(FrameworkElement element)
    {
        if (element.Visibility == Visibility.Collapsed) return 0;
        double content;
        if (element is DataGrid) content = element.MinHeight;
        else if (element is Border border)
            content = (border.Child is FrameworkElement child ? MinimumContentHeight(child) : 0)
                + border.Padding.Top + border.Padding.Bottom + border.BorderThickness.Top + border.BorderThickness.Bottom;
        else if (element is Grid grid)
        {
            int count = Math.Max(1, grid.RowDefinitions.Count);
            var heights = new double[count];
            for (int i = 0; i < count; i++)
                if (grid.RowDefinitions.Count > 0)
                {
                    var row = grid.RowDefinitions[i];
                    heights[i] = Math.Max(row.MinHeight, row.Height.IsAbsolute ? row.Height.Value : 0);
                }
            foreach (FrameworkElement child in grid.Children.OfType<FrameworkElement>())
                if (GetRowSpan(child) == 1 && child.Visibility != Visibility.Collapsed)
                {
                    int row = Math.Min(count - 1, GetRow(child));
                    heights[row] = Math.Max(heights[row], MinimumContentHeight(child));
                }
            content = heights.Sum();
        }
        else return Math.Max(element.MinHeight + element.Margin.Top + element.Margin.Bottom, element.DesiredSize.Height);
        return Math.Max(element.MinHeight, content) + element.Margin.Top + element.Margin.Bottom;
    }
}
