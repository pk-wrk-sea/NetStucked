using System.Windows;
using System.Windows.Controls;

namespace NetStucked.Desktop.Views;

public partial class WifiInfoView : UserControl
{
    public WifiInfoView()
    {
        InitializeComponent();
        SizeChanged += (_, args) => AddressGroups.Columns = AdapterGroups.Columns = args.NewSize.Width >= 680 ? 2 : 1;
        DataContextChanged += (_, _) => Details.SelectedIndex = 0;
    }
}
