using System.ComponentModel;
using System.Runtime.CompilerServices;
using Shared.Core.Services;

namespace Editors.BlenderControls.Settings;

internal sealed class BlenderControlsSettingsViewModel : INotifyPropertyChanged
{
    private readonly BlenderControlsSettingsService _settings;
    private readonly LocalizationManager _strings;
    private bool _enableNavigation;
    private bool _enableKitbashModeling;
    private bool _enableAltNavigation;
    private string _status = string.Empty;

    public BlenderControlsSettingsViewModel(BlenderControlsSettingsService settings, LocalizationManager strings)
    {
        _settings = settings;
        _strings = strings;
        ApplyToDraft(settings.Current);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public string Title => Text("Name");
    public string EnabledLabel => Text("Enabled");
    public string ModelingLabel => Text("EnableModeling");
    public string AltLabel => Text("Alt");
    public string ScopeHelp => Text("Scope");
    public string PluginHelp => Text("PluginToggle");
    public string ApplyLabel => Text("Apply");
    public string CancelLabel => Text("Cancel");
    public string ResetLabel => Text("Defaults");

    public bool EnableNavigation
    {
        get => _enableNavigation;
        set => Set(ref _enableNavigation, value);
    }

    public bool EnableKitbashModeling
    {
        get => _enableKitbashModeling;
        set => Set(ref _enableKitbashModeling, value);
    }

    public bool EnableAltNavigation
    {
        get => _enableAltNavigation;
        set => Set(ref _enableAltNavigation, value);
    }

    public string Status
    {
        get => _status;
        private set => Set(ref _status, value);
    }

    public void Apply()
    {
        var next = new BlenderControlsOptions(EnableNavigation, EnableAltNavigation, EnableKitbashModeling);
        Status = _settings.TryApply(next, out var error)
            ? Text("Applied")
            : string.Format(Text("SaveFailed"), error!.Message);
    }

    public void ResetDefaults()
    {
        ApplyToDraft(BlenderControlsOptions.Defaults);
        Status = string.Empty;
    }

    private void ApplyToDraft(BlenderControlsOptions options)
    {
        EnableNavigation = options.EnableNavigation;
        EnableKitbashModeling = options.EnableKitbashModeling;
        EnableAltNavigation = options.EnableAltNavigation;
    }

    private string Text(string key) => _strings.Get(BlenderControlsPlugin.Strings + key);

    private void Set<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
            return;
        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
