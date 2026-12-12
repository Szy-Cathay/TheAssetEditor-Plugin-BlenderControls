using Editors.BlenderControls.Settings;
using GameWorld.Core.Components.Navigation;
using Shared.Core.ToolCreation;

namespace Editors.BlenderControls.Navigation;

internal sealed class BlenderNavigationProvider(BlenderControlsSettingsService settings) : IViewportNavigationProvider
{
    private static readonly EditorId Kitbash = new("Kitbash_Editor");

    public string Id => BlenderControlsPlugin.Id;
    public bool Supports(EditorId editorId) => editorId == Kitbash;
    public bool IsEnabled => settings.Current.EnableNavigation;

    public IViewportNavigation Create(ViewportNavigationContext context) =>
        new BlenderViewportNavigation(context.Camera, context.HitTestAxis, context.TryCapturePointer,
            context.TryGetSelectionBounds, () => settings.Current.EnableAltNavigation);
}
