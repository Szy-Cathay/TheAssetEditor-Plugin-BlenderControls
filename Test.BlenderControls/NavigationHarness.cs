using Editors.BlenderControls.Navigation;
using GameWorld.Core.Components.Navigation;
using GameWorld.Core.Components.Rendering;
using GameWorld.Core.WpfWindow.Input;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace Test.BlenderControls;

internal sealed class NavigationHarness : IDisposable
{
    public ArcBallCamera Camera { get; } = new(null!);
    public BlenderViewportNavigation Strategy { get; }
    public ViewportCameraState State => Camera.CaptureNavigationState();
    public readonly List<(MouseButton Button, ViewportPointerCaptureMode Mode)> Captures = [];
    public NavigationAxis Hit { get; set; }
    public Vector2? HitPosition { get; private set; }
    public BoundingBox? Selection { get; set; }
    public bool EnableAlt { get; set; } = true;
    public bool CaptureSucceeds { get; set; } = true;
    public static ViewportMetrics Metrics { get; } = new(new Vector2(400, 400), new Viewport(0, 0, 800, 800));

    public NavigationHarness(bool initialize = true, Action? focusEditorSelection = null)
    {
        Strategy = new BlenderViewportNavigation(Camera, point =>
        {
            HitPosition = point;
            return Hit;
        }, (button, mode) =>
        {
            Captures.Add((button, mode));
            return CaptureSucceeds;
        }, (out BoundingBox bounds) =>
        {
            bounds = Selection.GetValueOrDefault();
            return Selection.HasValue;
        }, () => EnableAlt, focusEditorSelection);
        if (initialize)
            Strategy.ApplyInitialCameraState();
    }

    public void Frame(Vector2 motion = default, Vector2 position = default, int wheel = 0,
        ViewportButtons buttons = ViewportButtons.None, ViewportModifiers modifiers = ViewportModifiers.None,
        long generation = 0, bool available = true, double seconds = 1.0 / 60,
        ViewportButtonTransition[]? mouse = null, ViewportKeyTransition[]? keys = null) =>
        Strategy.Update(new ViewportNavigationFrame(TimeSpan.FromSeconds(seconds), Metrics, position, motion,
            wheel, buttons, modifiers, generation, mouse ?? [], keys ?? [], available));

    public void Middle(Vector2 motion, ViewportModifiers modifiers = ViewportModifiers.None) =>
        Frame(motion, motion, buttons: ViewportButtons.Middle, modifiers: modifiers,
            mouse: [new(MouseButton.Middle, true, Vector2.Zero, modifiers)]);

    public void Key(Keys key, ViewportModifiers modifiers = ViewportModifiers.None) =>
        Frame(keys: [new(key, false, modifiers)]);

    public void FinishTransition() => Frame(seconds: 0.3);

    public void Dispose()
    {
        Strategy.Dispose();
        Camera.Dispose();
    }
}
