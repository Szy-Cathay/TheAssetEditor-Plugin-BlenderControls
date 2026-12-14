using System.Text.Json;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Editors.BlenderControls;
using Editors.BlenderControls.Modeling;
using Editors.BlenderControls.Navigation;
using Editors.BlenderControls.Settings;
using Shared.Core.Services;
using Shared.Core.Settings;

namespace Test.BlenderControls;

public class ModelingSettingsTests
{
    [TestCase(false, false, false)]
    [TestCase(true, false, true)]
    [TestCase(false, true, true)]
    [TestCase(true, true, false)]
    public void HostSettingsRoundTripKeepsSwitchesIndependentAndOtherSectionsIntact(bool nav, bool alt, bool modeling)
    {
        var host = new ApplicationSettingsService();
        host.LoadFromJson("""{"Plugins":{"other":{"keep":17},"blender-controls":{"Enabled":false}}}""");
        var settings = new BlenderControlsSettingsService(host);
        Assert.That(settings.Current, Is.EqualTo(new BlenderControlsOptions(false, true, true)));

        var expected = new BlenderControlsOptions(nav, alt, modeling);
        // Use the host's serializer without touching the account's settings file.
        var editable = new BlenderControlsSettingsService(
            () => host.GetPluginSettings<BlenderControlsSettings>(BlenderControlsPlugin.Id), () => { });
        Assert.That(editable.TryApply(expected, out _), Is.True);
        var restarted = new ApplicationSettingsService();
        restarted.LoadFromJson(host.ToJson());
        Assert.That(new BlenderControlsSettingsService(restarted).Current, Is.EqualTo(expected));
        Assert.That(restarted.CurrentSettings.Plugins["other"].GetProperty("keep").GetInt32(), Is.EqualTo(17));
    }

    [TestCase("{\"Enabled\":false,\"EnableAltNavigation\":false}", false, false)]
    [TestCase("{\"EnableNavigation\":true,\"Enabled\":false}", true, true)]
    [TestCase("{\"Enabled\":true,\"EnableNavigation\":false}", false, true)]
    [TestCase("{}", true, true)]
    public void LegacyEnabledMapsToNavigationAndModernValueTakesPrecedence(string json, bool nav, bool alt)
    {
        var dto = JsonSerializer.Deserialize<BlenderControlsSettings>(json)!;
        var service = new BlenderControlsSettingsService(() => dto, () => { });
        Assert.That(service.Current, Is.EqualTo(new BlenderControlsOptions(nav, alt, true)));
    }

    [Test]
    public void AllThreeSettingsPersistAndExistingProvidersReadTheUpdatedSnapshot()
    {
        var dto = new BlenderControlsSettings();
        var saved = "";
        var service = new BlenderControlsSettingsService(() => dto, () => saved = JsonSerializer.Serialize(dto));
        var strings = new LocalizationManager();
        var vm = new BlenderControlsSettingsViewModel(service, strings);
        var nav = new BlenderNavigationProvider(service);
        var modeling = new BlenderKitbashInteractionProvider(service, strings);

        Assert.That(nav.IsEnabled && modeling.IsEnabled && vm.EnableAltNavigation, Is.True);
        vm.EnableNavigation = false;
        vm.EnableAltNavigation = false;
        vm.Apply();
        Assert.That(nav.IsEnabled, Is.False);
        Assert.That(modeling.IsEnabled, Is.True);

        vm.EnableNavigation = true;
        vm.EnableKitbashModeling = false;
        vm.Apply();
        Assert.That(nav.IsEnabled, Is.True);
        Assert.That(modeling.IsEnabled, Is.False);
        var loaded = JsonSerializer.Deserialize<BlenderControlsSettings>(saved)!;
        Assert.That(loaded.EnableNavigation, Is.True);
        Assert.That(loaded.EnableKitbashModeling, Is.False);
        Assert.That(loaded.EnableAltNavigation, Is.False);
    }

    [Test]
    [Apartment(ApartmentState.STA)]
    public void ShortcutsWindowAndWidgetUseDynamicHostThemeBrushes()
    {
        var style = new Style(typeof(Window));
        style.Setters.Add(new Setter(Window.BackgroundProperty, new DynamicResourceExtension("Window.Static.Background")));
        var window = new BlenderShortcutsWindow(new LocalizationManager());
        var widget = new BlenderViewportWidget(new BlenderViewportOptions(), key => key, _ => { }, () => { });
        Assert.That(widget.Orientation, Is.EqualTo(Orientation.Horizontal));
        Assert.That(widget.Children, Has.Count.EqualTo(4));
        try
        {
            window.Resources["CustomWindowStyle"] = style;
            foreach (var brush in new[] { Brushes.DimGray, Brushes.WhiteSmoke })
            {
                window.Resources["Window.Static.Background"] = brush;
                widget.Resources["ToolBarTrayBackground"] = brush;
                Assert.That(window.Style, Is.SameAs(style));
                Assert.That(window.Background, Is.SameAs(brush));
                Assert.That(widget.Background, Is.SameAs(brush));
            }
            widget.UpdateState(busy: true, edit: true);
            Assert.That(((ComboBox)widget.Children[0]).IsEnabled, Is.False);
            Assert.That(((ComboBox)widget.Children[1]).IsEnabled, Is.False);
            widget.UpdateState(busy: false, edit: true);
            Assert.That(((ComboBox)widget.Children[0]).IsEnabled, Is.True);
            Assert.That(((ComboBox)widget.Children[1]).IsEnabled, Is.True);
        }
        finally { window.Close(); }
    }
}
