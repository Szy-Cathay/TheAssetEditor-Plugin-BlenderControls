using System.IO;
using System.Text.Json;
using System.Threading;
using System.Windows;
using System.Windows.Media;
using Editors.BlenderControls;
using Editors.BlenderControls.Modeling;
using Editors.BlenderControls.Navigation;
using Editors.BlenderControls.Settings;
using Shared.Core.Services;
using Shared.Core.ToolCreation;

namespace Test.BlenderControls;

public class SettingsAndResourcesTests
{
    [Test]
    public void DefaultsAreOnAndAnExistingProviderReadsTheSavedSnapshot()
    {
        var dto = new BlenderControlsSettings();
        var saves = 0;
        var service = new BlenderControlsSettingsService(() => dto, () => saves++);
        var openViewport = new BlenderNavigationProvider(service);
        var otherOpenViewport = new BlenderNavigationProvider(service);
        Assert.That(service.Current, Is.EqualTo(new BlenderControlsOptions(true, true)));
        Assert.That(openViewport.Supports(new EditorId("Kitbash_Editor")), Is.True);
        Assert.That(otherOpenViewport.Supports(new EditorId("Csc_Editor")), Is.True);
        Assert.That(openViewport.IsEnabled, Is.True);

        Assert.That(service.TryApply(new(false, true), out _), Is.True);
        Assert.That(openViewport.IsEnabled, Is.False);
        Assert.That(otherOpenViewport.IsEnabled, Is.False);
        Assert.That(dto.Enabled, Is.False);
        Assert.That(service.TryApply(new(true, false), out _), Is.True);
        Assert.That(openViewport.IsEnabled, Is.True);
        Assert.That(otherOpenViewport.IsEnabled, Is.True);
        Assert.That(dto.EnableAltNavigation, Is.False);
        Assert.That(saves, Is.EqualTo(2));
    }

    [Test]
    public void SaveFailureRestoresPersistedValuesAndDoesNotPublishTheDraft()
    {
        var dto = new BlenderControlsSettings();
        var service = new BlenderControlsSettingsService(() => dto, () => throw new IOException("locked"));
        Assert.That(service.TryApply(new(false, false), out var error), Is.False);
        Assert.That(error, Is.TypeOf<IOException>());
        Assert.That(service.Current, Is.EqualTo(BlenderControlsOptions.Defaults));
        Assert.That(dto.Enabled && dto.EnableAltNavigation, Is.True);
    }

    [Test]
    public void EmbeddedLanguageKeysMatchAndNameThePluginInEachLanguage()
    {
        var english = ReadLanguage("En");
        var chinese = ReadLanguage("Cn");
        var french = ReadLanguage("Fr");
        Assert.That(chinese.Keys, Is.EquivalentTo(english.Keys));
        Assert.That(french.Keys, Is.EquivalentTo(english.Keys));
        Assert.That(english.Keys.All(key => key.StartsWith(BlenderControlsPlugin.Strings, StringComparison.Ordinal)), Is.True);
        foreach (var resource in new[] { english, chinese, french })
        {
            Assert.That(resource[BlenderControlsPlugin.Strings + "Name"], Is.EqualTo(BlenderControlsPlugin.Name));
            Assert.That(resource[BlenderControlsPlugin.Strings + "Open"], Is.EqualTo(BlenderControlsPlugin.Name + "…"));
            Assert.That(resource[BlenderControlsPlugin.Strings + "Scope"], Does.Contain("9").And.Contain("Kitbash"));
            Assert.That(resource[BlenderControlsPlugin.Strings + "HelpNavigationHeading"], Does.Contain("9"));
            Assert.That(resource[BlenderControlsPlugin.Strings + "HelpModelingHeading"], Does.Contain("Kitbash"));
        }
    }

    [Test]
    public void PluginAndBothViewportProvidersHaveOneStableIdentity()
    {
        var info = new BlenderControlsPlugin().Info;
        var settings = new BlenderControlsSettingsService(() => new BlenderControlsSettings(), () => { });
        Assert.That(info.Id, Is.EqualTo("blender-controls"));
        Assert.That(info.Name, Is.EqualTo("BlenderControls"));
        Assert.That(BlenderControlsPlugin.Strings, Is.EqualTo("Plugins.blender-controls."));
        Assert.That(new BlenderNavigationProvider(settings).Id, Is.EqualTo(info.Id));
        Assert.That(new BlenderKitbashInteractionProvider(settings, new LocalizationManager()).Id, Is.EqualTo(info.Id));
    }

    [Test]
    [Apartment(ApartmentState.STA)]
    public void SettingsWindowUsesHostWindowStyleAndFollowsThemeBrushes()
    {
        var hostStyle = new Style(typeof(Window));
        hostStyle.Setters.Add(new Setter(Window.BackgroundProperty, new DynamicResourceExtension("Window.Static.Background")));
        hostStyle.Setters.Add(new Setter(Window.ForegroundProperty, new DynamicResourceExtension("Window.Static.Foreground")));
        hostStyle.Setters.Add(new Setter(Window.BorderBrushProperty, new DynamicResourceExtension("Window.Static.Border")));

        var settings = new BlenderControlsSettingsService(() => new BlenderControlsSettings(), () => { });
        var window = new BlenderControlsSettingsWindow(new BlenderControlsSettingsViewModel(settings, new LocalizationManager()));
        try
        {
            window.Resources["CustomWindowStyle"] = hostStyle;

            AssertPalette(Brushes.DimGray, Brushes.White, Brushes.Black);
            AssertPalette(Brushes.WhiteSmoke, Brushes.Black, Brushes.Silver);
        }
        finally { window.Close(); }

        void AssertPalette(Brush background, Brush foreground, Brush border)
        {
            window.Resources["Window.Static.Background"] = background;
            window.Resources["Window.Static.Foreground"] = foreground;
            window.Resources["Window.Static.Border"] = border;
            Assert.Multiple(() =>
            {
                Assert.That(window.Style, Is.SameAs(hostStyle));
                Assert.That(window.Background, Is.SameAs(background));
                Assert.That(window.Foreground, Is.SameAs(foreground));
                Assert.That(window.BorderBrush, Is.SameAs(border));
            });
        }
    }

    [TestCase("En")]
    [TestCase("Cn")]
    [TestCase("Fr")]
    public void ShortcutHelpBuildsSixLocalizedGroupsWithStructuredRows(string language)
    {
        var resources = ReadLanguage(language);
        var resolved = new HashSet<string>();
        var content = new BlenderShortcutsContent(key =>
        {
            resolved.Add(key);
            return resources[BlenderControlsPlugin.Strings + key];
        });

        Assert.That(content.Navigation.Groups.Select(group => group.Rows.Count), Is.EqualTo(new[] { 5, 5 }));
        Assert.That(content.Modeling.Groups.Select(group => group.Rows.Count), Is.EqualTo(new[] { 12, 7, 12, 2 }));
        var rows = content.Navigation.Groups.Concat(content.Modeling.Groups).SelectMany(group => group.Rows);
        Assert.That(rows.All(row => !string.IsNullOrWhiteSpace(row.Keys) &&
            !row.Keys.Contains('\n') && !string.IsNullOrWhiteSpace(row.Description)), Is.True);
        var shortcutPrefix = BlenderControlsPlugin.Strings + "HelpShortcut.";
        Assert.That(resources.Keys.Where(key => key.StartsWith(shortcutPrefix, StringComparison.Ordinal)),
            Is.EquivalentTo(resolved.Where(key => key.StartsWith("HelpShortcut.", StringComparison.Ordinal))
                .Select(key => BlenderControlsPlugin.Strings + key)));
    }

    private static Dictionary<string, string> ReadLanguage(string code)
    {
        using var stream = typeof(BlenderControlsPlugin).Assembly.GetManifestResourceStream($"Language_{code}.json");
        Assert.That(stream, Is.Not.Null);
        return JsonSerializer.Deserialize<Dictionary<string, string>>(stream!)!;
    }
}
