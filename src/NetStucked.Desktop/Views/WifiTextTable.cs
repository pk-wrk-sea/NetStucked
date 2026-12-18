using System.Collections;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using NetStucked.Desktop.ViewModels;

namespace NetStucked.Desktop.Views;

// One document per table lets Windows select text within a cell and across rows.
public sealed class WifiTextTable : RichTextBox
{
    public static readonly DependencyProperty RowsProperty = DependencyProperty.Register(nameof(Rows), typeof(IEnumerable),
        typeof(WifiTextTable), new PropertyMetadata(null, (sender, _) => ((WifiTextTable)sender).RenderRows()));

    public IEnumerable? Rows
    {
        get => (IEnumerable?)GetValue(RowsProperty);
        set => SetValue(RowsProperty, value);
    }

    public WifiTextTable()
    {
        IsReadOnly = true;
        IsUndoEnabled = false;
        AllowDrop = false;
        Cursor = Cursors.IBeam;
        BorderThickness = Padding = new Thickness(0);
        Background = Brushes.Transparent;
        HorizontalScrollBarVisibility = VerticalScrollBarVisibility = ScrollBarVisibility.Disabled;
        SetResourceReference(ForegroundProperty, "TextBrush");
        SetResourceReference(SelectionBrushProperty, "AccentBrush");
    }

    private void RenderRows()
    {
        var table = new Table { CellSpacing = 0, Margin = new Thickness(0) };
        var group = new TableRowGroup();
        table.RowGroups.Add(group);
        int[] widths = Rows is IReadOnlyList<WifiDifference> ? [26, 37, 37] : [28, 72];
        foreach (var width in widths)
            table.Columns.Add(new TableColumn { Width = new GridLength(width, GridUnitType.Star) });

        if (Rows is not null)
        {
            foreach (var item in Rows)
            {
                var row = new TableRow();
                group.Rows.Add(row);
                if (item is WifiDifference comparison)
                {
                    if (comparison.Changed)
                    {
                        row.SetResourceReference(TextElement.BackgroundProperty, "SelectionBrush");
                        row.FontWeight = FontWeights.SemiBold;
                    }
                    Cell(row, comparison.Name);
                    Cell(row, comparison.Selected);
                    Cell(row, comparison.Reference);
                }
                else if (item is WifiInfoField field)
                {
                    Cell(row, field.Name).SetResourceReference(TextElement.ForegroundProperty, "MutedBrush");
                    var value = Cell(row, field.Value);
                    value.FontWeight = FontWeights.SemiBold;
                    if (field.Status.Length > 0)
                        Append(value, field.Status, field.Status == "Internet connected" ? "SuccessBrush" : "WarningBrush");
                    if (field.Extra.Length > 0) Append(value, field.Extra, "AccentBrush");
                }
            }
        }

        Document = new FlowDocument(table) { PagePadding = new Thickness(0) };
    }

    private static Paragraph Cell(TableRow row, string text)
    {
        var paragraph = new Paragraph(new Run(text)) { Margin = new Thickness(0) };
        var cell = new TableCell(paragraph)
        {
            Padding = new Thickness(7, 5, 7, 5),
            BorderThickness = new Thickness(0, 1, 0, 0)
        };
        cell.SetResourceReference(TableCell.BorderBrushProperty, "GridLineBrush");
        row.Cells.Add(cell);
        return paragraph;
    }

    private static void Append(Paragraph paragraph, string text, string color)
    {
        var run = new Run("   " + text);
        run.SetResourceReference(TextElement.ForegroundProperty, color);
        paragraph.Inlines.Add(run);
    }
}
