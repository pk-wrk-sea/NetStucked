using System.Windows;
using System.Windows.Controls;

namespace NetStucked.Desktop.Behaviors;

// Wide headers keep commands right-aligned. Commands wrap below the title when
// their natural width and the title no longer fit on one line.
public sealed class ResultHeader : DockPanel
{
    protected override Size MeasureOverride(Size available)
    {
        if (Children.Count == 2)
        {
            var actions = Children[0];
            var title = Children[1];
            var natural = new Size(double.PositiveInfinity, available.Height);
            actions.Measure(natural);
            title.Measure(natural);
            var dock = actions.DesiredSize.Width + title.DesiredSize.Width + 8 > available.Width ? Dock.Bottom : Dock.Right;
            if (GetDock(actions) != dock) SetDock(actions, dock);
        }
        return base.MeasureOverride(available);
    }
}
