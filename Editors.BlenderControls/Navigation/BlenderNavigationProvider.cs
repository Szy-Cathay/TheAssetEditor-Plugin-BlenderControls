using Editors.BlenderControls.Settings;
using GameWorld.Core.Components.Navigation;
using Shared.Core.ToolCreation;

namespace Editors.BlenderControls.Navigation;

internal sealed class BlenderNavigationProvider(BlenderControlsSettingsService settings, EditorSelectionFocus? editorFocus = null)
    : IViewportNavigationProvider
{
    public string Id => BlenderControlsPlugin.Id;

    // AE 0.80 registration IDs are case-sensitive. Leave third-party viewports to their own providers.
    public bool Supports(EditorId editorId) => editorId.Value is
        "Kitbash_Editor" or "AnimationKeyFrame_Editor" or "MountTool_Editor" or "AnimationRetarget_Editor" or
        "BMD_Editor" or "Vfx_Editor" or EditorSelectionFocus.Skeleton or EditorSelectionFocus.SuperView or EditorSelectionFocus.Csc;

    public bool IsEnabled => settings.Current.EnableNavigation;

    public IViewportNavigation Create(ViewportNavigationContext context) =>
        new BlenderViewportNavigation(context.Camera, context.HitTestAxis, context.TryCapturePointer,
            context.TryGetSelectionBounds, () => settings.Current.EnableAltNavigation, () => editorFocus?.Focus(context.Camera));
}
