using Editors.BlenderControls.Modeling;
using Editors.BlenderControls.Navigation;
using Editors.KitbasherEditor.Interactions;
using Editors.BlenderControls.Settings;
using GameWorld.Core.Components.Navigation;
using Microsoft.Extensions.DependencyInjection;
using Shared.Core.Plugins;
using Shared.Core.ToolCreation;

[assembly: AssetEditorPlugin(typeof(Editors.BlenderControls.BlenderControlsPlugin))]

namespace Editors.BlenderControls;

public sealed class BlenderControlsPlugin : AssetEditorPlugin
{
    public const string Id = "blender-controls";
    public const string Name = "BlenderControls";
    internal const string Strings = "Plugins." + Id + ".";

    public override PluginInfo Info => new(Id, Name);

    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddScoped<EditorSelectionFocus>();
        services.AddScoped<IViewportNavigationProvider, BlenderNavigationProvider>();
        services.AddKitbashInteractionProvider<BlenderKitbashInteractionProvider>();
        services.AddSingleton<BlenderControlsSettingsService>();
        services.AddSingleton<BlenderControlsSettingsWindowManager>();
    }

    public override void Register(IPluginRegistrar registrar)
    {
        registrar.AddSettings<BlenderControlsSettings>();
        registrar.AddMenuItem<OpenBlenderControlsSettingsCommand>(MainMenu.View, Strings + "Open");
        registrar.AddMenuItem<OpenBlenderShortcutsCommand>(MainMenu.View, Strings + "OpenHelp");
    }
}
