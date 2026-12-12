namespace Editors.BlenderControls.Settings;

internal sealed class BlenderControlsSettings
{
    private bool? _navigation;
    private bool _legacyEnabled = true;

    // Keep Phase 1 settings readable when rolling back to the accepted Phase 1 package.
    public bool Enabled
    {
        get => EnableNavigation;
        set => _legacyEnabled = value;
    }

    public bool EnableNavigation
    {
        get => _navigation ?? _legacyEnabled;
        set => _navigation = value;
    }

    public bool EnableKitbashModeling { get; set; } = true;
    public bool EnableAltNavigation { get; set; } = true;
}

internal readonly record struct BlenderControlsOptions(
    bool EnableNavigation, bool EnableAltNavigation, bool EnableKitbashModeling = true)
{
    public static BlenderControlsOptions Defaults => new(true, true, true);
}
