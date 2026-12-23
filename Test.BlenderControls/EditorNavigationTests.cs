using System.Windows.Input;
using Editors.BlenderControls;
using Editors.BlenderControls.Navigation;
using Editors.BlenderControls.Settings;
using GameWorld.Core.Components.Navigation;
using GameWorld.Core.WpfWindow.Input;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Shared.Core.ToolCreation;

namespace Test.BlenderControls;

public class EditorNavigationTests
{
    [TestCase("Kitbash_Editor", true)]
    [TestCase("VisualSkeletonEditor", true)]
    [TestCase("AnimationKeyFrame_Editor", true)]
    [TestCase("MountTool_Editor", true)]
    [TestCase("AnimationRetarget_Editor", true)]
    [TestCase("SuperView_Editor", true)]
    [TestCase("BMD_Editor", true)]
    [TestCase("Csc_Editor", true)]
    [TestCase("Vfx_Editor", true)]
    [TestCase("kitbash_editor", false)]
    [TestCase("AnimationKeyframe_Editor", false)]
    [TestCase("Twui_Editor", false)]
    [TestCase("Texture_Editor", false)]
    [TestCase("Meta_Editor", false)]
    [TestCase("ThirdParty_Editor", false)]
    public void NavigationIsLimitedToBuiltIn3DEditors(string id, bool expected)
    {
        var settings = new BlenderControlsSettingsService(() => new BlenderControlsSettings(), () => { });
        var provider = new BlenderNavigationProvider(settings);
        Assert.That(provider.Supports(new EditorId(id)), Is.EqualTo(expected));
    }

    [Test]
    public void NavigationIsScopedAndModelingUsesOnlyTheKitbashRegistration()
    {
        var services = new ServiceCollection();
        new BlenderControlsPlugin().ConfigureServices(services);
        var navigation = services.Single(s => s.ServiceType == typeof(IViewportNavigationProvider));
        Assert.That(navigation.ImplementationType, Is.EqualTo(typeof(BlenderNavigationProvider)));
        Assert.That(navigation.Lifetime, Is.EqualTo(ServiceLifetime.Scoped));
        Assert.That(services.Single(s => s.ServiceType == typeof(EditorSelectionFocus)).Lifetime, Is.EqualTo(ServiceLifetime.Scoped));
        Assert.That(services.Count(s => s.ServiceType.Name == "KitbashProviderRegistration"), Is.EqualTo(1));
        Assert.That(services.Any(s => s.ServiceType == typeof(IGameComponent)), Is.False);
    }

    [TestCase(Keys.F, ViewportModifiers.Control)]
    [TestCase(Keys.Decimal, ViewportModifiers.None)]
    public void EditorFocusRunsOnlyWhenTheHostHasNoBounds(Keys key, ViewportModifiers modifiers)
    {
        var calls = 0;
        using var view = new NavigationHarness(focusEditorSelection: () => calls++);
        var point = new Vector3(3, 4, 5);
        view.Selection = new BoundingBox(point, point);
        view.Key(key, modifiers);
        Assert.That(calls, Is.Zero);
        Assert.That(view.State.LookAt, Is.EqualTo(point));
        view.Selection = null;
        view.Key(key, modifiers);
        Assert.That(calls, Is.EqualTo(1));
        Assert.That(view.State.LookAt, Is.EqualTo(point));
    }

    [TestCase(Keys.F, ViewportModifiers.Control | ViewportModifiers.Shift)]
    [TestCase(Keys.F, ViewportModifiers.None)]
    [TestCase(Keys.NumPad1, ViewportModifiers.Alt)]
    [TestCase(Keys.NumPad5, ViewportModifiers.Control)]
    [TestCase(Keys.Decimal, ViewportModifiers.Shift)]
    public void UnassignedShortcutsLeaveTheCameraAlone(Keys key, ViewportModifiers modifiers)
    {
        using var view = new NavigationHarness(focusEditorSelection: () => Assert.Fail("Unexpected focus"));
        var before = view.State;
        view.Key(key, modifiers);
        view.FinishTransition();
        Assert.That(view.State, Is.EqualTo(before));
    }

    [Test]
    public void SkeletonFocusUsesTheDisplayedBoneAndKeepsTheCurrentZoom()
    {
        var editor = new SelectionEditor();
        using var view = new NavigationHarness();
        var before = view.State;
        EditorSelectionFocus.Focus("VisualSkeletonEditor", editor, view.Camera);
        Assert.That(view.State, Is.EqualTo(before));
        var position = new Vector3(8, 3, -6);
        editor.SelectedBoneDisplayPosition = position;
        EditorSelectionFocus.Focus("VisualSkeletonEditor", editor, view.Camera);
        Assert.That(view.State, Is.EqualTo(before with { LookAt = position }));
    }

    [Test]
    public void CscAndSuperViewRespectTheirOwnSelectionAndCameraGuards()
    {
        var editor = new SelectionEditor();
        using var view = new NavigationHarness();
        void Focus(string id) => EditorSelectionFocus.Focus(id, editor, view.Camera);
        Focus("Csc_Editor");
        editor.HasSelection = true;
        editor.IsLookingThroughCamera = true;
        Focus("Csc_Editor");
        editor.IsLookingThroughCamera = false;
        Focus("Vfx_Editor");
        Focus("Kitbash_Editor");
        Assert.That(editor.FocusSelectedCommand.Calls, Is.Zero);
        Focus("Csc_Editor");
        Assert.That(editor.FocusSelectedCommand.Calls, Is.EqualTo(1));
        editor.FocusSelectedTagCommand.Enabled = false;
        Focus("SuperView_Editor");
        Assert.That(editor.FocusSelectedTagCommand.Calls, Is.Zero);
        editor.FocusSelectedTagCommand.Enabled = true;
        Focus("SuperView_Editor");
        Assert.That(editor.FocusSelectedTagCommand.Calls, Is.EqualTo(1));
    }

    private sealed class SelectionEditor : IEditorInterface
    {
        public string DisplayName { get; set; } = "";
        public void Close() { }
        public Vector3? SelectedBoneDisplayPosition { get; set; }
        public bool HasSelection { get; set; }
        public bool IsLookingThroughCamera { get; set; }
        public FocusCommand FocusSelectedCommand { get; } = new();
        public FocusCommand FocusSelectedTagCommand { get; } = new();
    }

    private sealed class FocusCommand : ICommand
    {
        public int Calls { get; private set; }
        public bool Enabled { get; set; } = true;
        public bool CanExecute(object? parameter) => Enabled;
        public void Execute(object? parameter) => Calls++;
        public event EventHandler? CanExecuteChanged { add { } remove { } }
    }
}
