using System.Windows;
using System.Windows.Input;

namespace Editors.BlenderControls.Settings;

public partial class BlenderControlsSettingsWindow : Window
{
    private readonly BlenderControlsSettingsViewModel _viewModel;

    internal BlenderControlsSettingsWindow(BlenderControlsSettingsViewModel viewModel)
    {
        _viewModel = viewModel;
        InitializeComponent();
        DataContext = viewModel;
    }

    private void Apply_Click(object sender, RoutedEventArgs e) => _viewModel.Apply();
    private void Reset_Click(object sender, RoutedEventArgs e) => _viewModel.ResetDefaults();
    private void Cancel_Click(object sender, RoutedEventArgs e) => Close();

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        base.OnPreviewKeyDown(e);
        if (e.Key == Key.Escape)
        {
            Close();
            e.Handled = true;
        }
    }
}
