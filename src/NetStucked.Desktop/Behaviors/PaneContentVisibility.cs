using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Markup;

namespace NetStucked.Desktop.Behaviors;

// In a one-pane workspace the selector already controls visibility. Remember the
// user's fold setting for the next wide layout without folding the selected page.
public sealed class PaneContentVisibilityExtension(string path) : MarkupExtension, IMultiValueConverter
{
    public override object ProvideValue(IServiceProvider serviceProvider)
    {
        var binding = new MultiBinding { Converter = this, Mode = BindingMode.OneWay };
        binding.Bindings.Add(new Binding(path));
        binding.Bindings.Add(new Binding(nameof(AdaptivePaneGrid.IsCompact))
            { RelativeSource = new RelativeSource(RelativeSourceMode.FindAncestor, typeof(AdaptivePaneGrid), 1) });
        return binding.ProvideValue(serviceProvider);
    }

    public object Convert(object[] values, Type type, object parameter, CultureInfo culture) =>
        values.Any(value => value is true) ? Visibility.Visible : Visibility.Collapsed;
    public object[] ConvertBack(object value, Type[] types, object parameter, CultureInfo culture) => throw new NotSupportedException();
}
