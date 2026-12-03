using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using NetStucked.Desktop.ViewModels;
using System.Diagnostics;
using System.IO;

namespace NetStucked.Desktop.Views;
public partial class ConfigCollectorView : UserControl
{
    private bool _updatingSecrets;
    public ConfigCollectorView()
    {
        InitializeComponent();
        Unloaded += (_, _) => { ClearPasswords(); if (DataContext is ConfigCollectorViewModel vm) vm.Workflow.ForgetCredentials(); };
        IsVisibleChanged += (_, _) => { if (!IsVisible) { ClearPasswords(); if (DataContext is ConfigCollectorViewModel vm) vm.Workflow.ForgetCredentials(); } };
        foreach (var p in new[] { Password1, Enable1, Password2, Enable2 }) p.PasswordChanged += (_, _) => SecretsEdited();
        foreach (var p in new[] { RevealPassword1, RevealEnable1, RevealPassword2, RevealEnable2 }) p.TextChanged += (_, _) => SecretsEdited();
    }
    private void SecretsEdited() { if (!_updatingSecrets && DataContext is ConfigCollectorViewModel vm) vm.Workflow.CredentialsEdited(); }
    private async void Start_Click(object sender, RoutedEventArgs e)
    {
        var vm = (ConfigCollectorViewModel)DataContext;
        if (HasInvalidInput(this)) { vm.Message = "Correct invalid numeric fields before starting."; ClearPasswords(); return; }
        ClearPasswords(); await vm.Workflow.StartAsync();
    }
    private void ClearPasswords()
    {
        _updatingSecrets = true;
        Password1.Clear(); Enable1.Clear(); Password2.Clear(); Enable2.Clear();
        RevealPassword1.Clear(); RevealEnable1.Clear(); RevealPassword2.Clear(); RevealEnable2.Clear();
        ShowPasswords.IsChecked = false;
        _updatingSecrets = false;
    }
    private void ShowPasswords_Changed(object sender, RoutedEventArgs e)
    {
        bool wasUpdating = _updatingSecrets; _updatingSecrets = true;
        bool show = ShowPasswords.IsChecked == true;
        foreach (var (password, text) in new[] { (Password1, RevealPassword1), (Enable1, RevealEnable1), (Password2, RevealPassword2), (Enable2, RevealEnable2) })
        {
            if (show) { text.Text = password.Password; password.Visibility = Visibility.Collapsed; text.Visibility = Visibility.Visible; }
            else { password.Password = text.Text; text.Clear(); password.Visibility = Visibility.Visible; text.Visibility = Visibility.Collapsed; }
        }
        _updatingSecrets = wasUpdating;
    }
    private async void VerifyAuth_Click(object sender, RoutedEventArgs e)
    {
        var vm = (ConfigCollectorViewModel)DataContext;
        if (HasInvalidInput(this)) { vm.Workflow.Summary = "Correct invalid input fields before verification."; return; }
        bool shown = ShowPasswords.IsChecked == true;
        var task = vm.Workflow.VerifyAuthAsync(shown ? RevealPassword1.Text : Password1.Password, shown ? RevealEnable1.Text : Enable1.Password,
            shown ? RevealPassword2.Text : Password2.Password, shown ? RevealEnable2.Text : Enable2.Password);
        ClearPasswords(); await task;
    }
    private async void Ping_Click(object sender, RoutedEventArgs e) => await ((ConfigCollectorViewModel)DataContext).Workflow.VerifyPingAsync();
    private void Manual_Click(object sender, RoutedEventArgs e) => ((ConfigCollectorViewModel)DataContext).Workflow.LoadManual();
    private async void Import_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog { Title = "Import Collector devices", Filter = "Collector devices (*.xlsx;*.csv)|*.xlsx;*.csv", Multiselect = false };
        if (dialog.ShowDialog(Window.GetWindow(this)) == true) await ((ConfigCollectorViewModel)DataContext).Workflow.ImportAsync(dialog.FileName);
    }
    private async void Template_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new SaveFileDialog { Title = "Export empty Collector template", Filter = "Excel workbook (*.xlsx)|*.xlsx", FileName = "NetStucked-Collector-Template-v2.xlsx", AddExtension = true };
        if (dialog.ShowDialog(Window.GetWindow(this)) == true) await ((ConfigCollectorViewModel)DataContext).Workflow.TemplateAsync(dialog.FileName);
    }
    private async void Report_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new SaveFileDialog { Title = "Export Collector report", Filter = "Excel workbook (*.xlsx)|*.xlsx", FileName = "Collector-Report-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".xlsx", AddExtension = true };
        if (dialog.ShowDialog(Window.GetWindow(this)) == true) await ((ConfigCollectorViewModel)DataContext).Workflow.ReportAsync(dialog.FileName);
    }
    private async void HostKeys_Click(object sender, RoutedEventArgs e)
    {
        var vm = (ConfigCollectorViewModel)DataContext;
        await vm.RefreshHostKeysCommand.ExecuteAsync(null);
        new TerminalKnownHostsWindow { Owner = Window.GetWindow(this), DataContext = vm }.ShowDialog();
    }
    private static bool HasInvalidInput(DependencyObject node)
        => Validation.GetHasError(node) || LogicalTreeHelper.GetChildren(node).OfType<DependencyObject>().Any(HasInvalidInput);
    private void OpenFolder_Click(object sender, RoutedEventArgs e)
    {
        var vm = (ConfigCollectorViewModel)DataContext;
        string? file = vm.SelectedRow is { } row ? new[] { row.Result.TxtPath, row.Result.JsonPath }.FirstOrDefault(s => s.Length > 0) : null;
        string folder = file is null ? vm.OutputFolder : Path.GetDirectoryName(file)!;
        try { if (Directory.Exists(folder)) Process.Start(new ProcessStartInfo(Path.GetFullPath(folder)) { UseShellExecute = true }); else vm.Message = "No capture folder exists yet."; }
        catch (Exception ex) when (ex is IOException or System.ComponentModel.Win32Exception or ArgumentException) { vm.Message = "The capture folder could not be opened."; }
    }
    private void Browse_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog { Title = "Collector output folder", Multiselect = false };
        if (dialog.ShowDialog(Window.GetWindow(this)) == true) ((ConfigCollectorViewModel)DataContext).OutputFolder = dialog.FolderName;
    }
}
