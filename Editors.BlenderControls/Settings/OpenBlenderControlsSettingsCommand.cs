using System.Windows;
using Shared.Core.Events;
using Shared.Core.Services;

namespace Editors.BlenderControls.Settings;

internal sealed class OpenBlenderControlsSettingsCommand(BlenderControlsSettingsWindowManager windows) : IAeCommand
{
    public void Execute() => windows.Show();
}

internal sealed class BlenderControlsSettingsWindowManager(
    BlenderControlsSettingsService settings, LocalizationManager strings)
{
    private BlenderControlsSettingsWindow? _window;

    public void Show()
    {
        if (_window != null)
        {
            if (_window.WindowState == WindowState.Minimized)
                _window.WindowState = WindowState.Normal;
            _window.Activate();
            return;
        }

        var window = new BlenderControlsSettingsWindow(new BlenderControlsSettingsViewModel(settings, strings))
        {
            Owner = Application.Current.MainWindow
        };
        window.Closed += (_, _) => _window = null;
        window.Show();
        _window = window;
    }
}
