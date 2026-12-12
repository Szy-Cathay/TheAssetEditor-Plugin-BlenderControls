using Shared.Core.Settings;

namespace Editors.BlenderControls.Settings;

internal sealed class BlenderControlsSettingsService
{
    private readonly object _gate = new();
    private readonly Func<BlenderControlsSettings> _load;
    private readonly Action _save;
    private BlenderControlsOptions? _current;

    public BlenderControlsSettingsService(ApplicationSettingsService settings)
        : this(() => settings.GetPluginSettings<BlenderControlsSettings>(BlenderControlsPlugin.Id), () =>
        {
            if (!settings.AllowSettingsUpdate)
                throw new InvalidOperationException("AssetEditor settings are read-only.");
            settings.Save();
        })
    {
    }

    internal BlenderControlsSettingsService(Func<BlenderControlsSettings> load, Action save)
    {
        _load = load;
        _save = save;
    }

    public BlenderControlsOptions Current
    {
        get
        {
            lock (_gate)
                return _current ??= Read(_load());
        }
    }

    public bool TryApply(BlenderControlsOptions next, out Exception? error)
    {
        lock (_gate)
        {
            var persisted = _load();
            var previous = Read(persisted);
            _current ??= previous;
            Write(persisted, next);
            try
            {
                _save();
            }
            catch (Exception exception)
            {
                Write(persisted, previous);
                error = exception;
                return false;
            }

            _current = next;
            error = null;
            return true;
        }
    }

    private static BlenderControlsOptions Read(BlenderControlsSettings settings) =>
        new(settings.EnableNavigation, settings.EnableAltNavigation, settings.EnableKitbashModeling);

    private static void Write(BlenderControlsSettings settings, BlenderControlsOptions options)
    {
        settings.EnableNavigation = options.EnableNavigation;
        settings.EnableKitbashModeling = options.EnableKitbashModeling;
        settings.EnableAltNavigation = options.EnableAltNavigation;
    }
}
