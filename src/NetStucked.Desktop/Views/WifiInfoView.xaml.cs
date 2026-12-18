using System.Windows;
using System.Windows.Controls;

namespace NetStucked.Desktop.Views;

public partial class WifiInfoView : UserControl
{
    public static readonly DependencyProperty StepColumnsProperty = DependencyProperty.Register(nameof(StepColumns), typeof(int),
        typeof(WifiInfoView), new PropertyMetadata(6));
    public int StepColumns { get => (int)GetValue(StepColumnsProperty); private set => SetValue(StepColumnsProperty, value); }

    public WifiInfoView()
    {
        InitializeComponent();
        SizeChanged += (_, args) =>
        {
            AddressGroups.Columns = AdapterGroups.Columns = args.NewSize.Width >= 680 ? 2 : 1;
            StepColumns = args.NewSize.Width >= 790 ? 6 : args.NewSize.Width >= 415 ? 3 : 2;
        };
        DataContextChanged += (_, _) => Details.SelectedIndex = 0;
    }
}
