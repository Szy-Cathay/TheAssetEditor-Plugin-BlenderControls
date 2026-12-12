using GameWorld.Core.Components.Navigation;
using GameWorld.Core.Components.Rendering;
using GameWorld.Core.WpfWindow.Input;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Test.BlenderControls;

public class ViewPresetTests
{
    [TestCase(Keys.NumPad1, false, 0, 0, -1)]
    [TestCase(Keys.NumPad1, true, 0, 0, 1)]
    [TestCase(Keys.NumPad3, false, -1, 0, 0)]
    [TestCase(Keys.NumPad3, true, 1, 0, 0)]
    [TestCase(Keys.NumPad7, false, 0, -1, 0)]
    [TestCase(Keys.NumPad7, true, 0, 1, 0)]
    public void AxisPresetsUseTheKeyEdgeModifierAndLookExactlyAlongTheAxis(Keys key, bool control, int x, int y, int z)
    {
        using var view = new NavigationHarness();
        view.Key(key, control ? ViewportModifiers.Control : ViewportModifiers.None);
        view.FinishTransition();
        Assert.That(view.State.ProjectionType, Is.EqualTo(ProjectionType.Orthographic));
        Assert.That(Vector3.Distance(view.Camera.GetCameraFrame().Forward, new Vector3(x, y, z)), Is.LessThan(0.00001f));
        view.Middle(new Vector2(10, 4));
        Assert.That(view.State.ProjectionType, Is.EqualTo(ProjectionType.Perspective));
    }

    [Test]
    public void NumPad5PreservesAnglesAndVisibleScaleAndAllowsFreeOrthoOrbit()
    {
        using var view = new NavigationHarness();
        view.Camera.TryApplyNavigationState(view.State with { LookAt = new Vector3(2, 3, 4) });
        var old = view.State;
        var point = old.LookAt + view.Camera.GetCameraFrame().Right;
        var before = Project(view, point);
        view.Key(Keys.NumPad5);
        Assert.That(view.State.ProjectionType, Is.EqualTo(ProjectionType.Orthographic));
        Assert.That(view.State.LookAt, Is.EqualTo(old.LookAt));
        Assert.That(view.State.Yaw, Is.EqualTo(old.Yaw));
        Assert.That(view.State.Pitch, Is.EqualTo(old.Pitch));
        var after = Project(view, point);
        Assert.That(Vector2.Distance(new Vector2(before.X, before.Y), new Vector2(after.X, after.Y)), Is.LessThan(0.001f));
        view.Key(Keys.NumPad5);
        Assert.That(view.State.Zoom, Is.EqualTo(old.Zoom).Within(0.00001f));
        view.Key(Keys.NumPad5);
        view.Middle(new Vector2(25, 12));
        Assert.That(view.State.ProjectionType, Is.EqualTo(ProjectionType.Orthographic));
        Assert.That(view.State.Yaw, Is.Not.EqualTo(old.Yaw));
    }

    [TestCase("wheel")]
    [TestCase("drag")]
    [TestCase("focus")]
    [TestCase("reset")]
    [TestCase("external")]
    [TestCase("input-lost")]
    [TestCase("projection")]
    public void ManualActionsTakePriorityOverAnInProgressTransition(string action)
    {
        using var view = new NavigationHarness();
        view.Key(Keys.NumPad7);
        view.Frame(seconds: 0.13);
        Assert.That(view.State.ProjectionType, Is.EqualTo(ProjectionType.Orthographic));
        switch (action)
        {
            case "wheel": view.Frame(wheel: 120); break;
            case "drag": view.Middle(new Vector2(9, 12)); view.Frame(); break;
            case "focus":
                view.Selection = new BoundingBox(new Vector3(8, 2, 1), new Vector3(8, 2, 1));
                view.Key(Keys.Decimal);
                break;
            case "reset": view.Strategy.Reset(); break;
            case "external": view.Camera.LookAt = new Vector3(99); break;
            case "input-lost":
                // Model the host's interruption callback, then regain pointer access.
                view.Strategy.CancelTransition();
                view.Frame(generation: 1, available: false);
                view.Frame(generation: 1);
                break;
            case "projection": view.Key(Keys.NumPad5); break;
        }
        var visible = view.State;
        view.FinishTransition();
        Assert.That(view.State, Is.EqualTo(visible));
    }

    [Test]
    public void PerspectivePresetTakesTheShortestAngularPath()
    {
        using var view = new NavigationHarness();
        view.Camera.TryApplyNavigationState(view.State with { Pitch = -3 });
        view.Strategy.RequestView(ViewPresetType.Perspective);
        view.Frame(seconds: 0.125);
        Assert.That(view.State.Pitch, Is.GreaterThan(1.3f));
        view.FinishTransition();
        Assert.That(view.State.Pitch, Is.EqualTo(0.32f).Within(0.00001f));
    }

    [TestCase(0)]
    [TestCase(3)]
    public void AxisGizmoUsesPressPositionAndCompletesAfterCaptureRelease(int heldFrames)
    {
        using var view = new NavigationHarness();
        view.Key(Keys.NumPad7);
        view.FinishTransition();
        // The host can report the near +Y endpoint when aligned; clicking it must reverse the view.
        view.Hit = NavigationAxis.PosY;
        var press = new Vector2(355, 55);
        var release = new Vector2(30, 360);
        var down = new ViewportButtonTransition(MouseButton.Left, true, press, ViewportModifiers.None);
        var up = new ViewportButtonTransition(MouseButton.Left, false, release, ViewportModifiers.None);
        if (heldFrames == 0)
            view.Frame(position: release, mouse: [down, up]);
        else
        {
            view.Frame(position: press, buttons: ViewportButtons.Left, mouse: [down]);
            for (var i = 0; i < heldFrames; i++)
                view.Frame(position: press, buttons: ViewportButtons.Left);
            view.Frame(position: release, mouse: [up]);
        }

        Assert.That(view.HitPosition, Is.EqualTo(press));
        // The host increments the generation after it finishes the release frame.
        view.Frame(generation: 1, seconds: 0.3);
        Assert.That(view.State.Pitch, Is.EqualTo(MathHelper.PiOver2).Within(0.00001f));
        Assert.That(view.Captures, Is.EqualTo(new[] { (MouseButton.Left, ViewportPointerCaptureMode.UntilRelease) }));
    }

    [Test]
    public void AxisCaptureLetsWheelInterruptAndKeyboardRetarget()
    {
        using var view = new NavigationHarness { Hit = NavigationAxis.PosY };
        view.Frame(buttons: ViewportButtons.Left, mouse: [new(MouseButton.Left, true, Vector2.Zero, ViewportModifiers.None)]);
        view.Frame(buttons: ViewportButtons.Left, seconds: 0.06);
        var visible = view.State;
        view.Frame(buttons: ViewportButtons.Left, wheel: 120, seconds: 0.06);
        view.Frame(buttons: ViewportButtons.Left, seconds: 0.3);
        Assert.That(view.State, Is.EqualTo(visible));
        view.Frame(buttons: ViewportButtons.Left, keys: [new(Keys.NumPad1, false, ViewportModifiers.Control)]);
        view.FinishTransition();
        Assert.That(Vector3.Distance(view.Camera.GetCameraFrame().Forward, Vector3.Backward), Is.LessThan(0.00001f));
    }

    [TestCase(Keys.Decimal, ViewportModifiers.None)]
    [TestCase(Keys.F, ViewportModifiers.Control)]
    public void FocusFitsWorldBoundsAndKeepsScaleForOnePoint(Keys key, ViewportModifiers modifiers)
    {
        using var view = new NavigationHarness();
        var bounds = new BoundingBox(new Vector3(3, 4, 9), new Vector3(5, 8, 11));
        view.Selection = bounds;
        view.Key(key, modifiers);
        Assert.That(view.State.LookAt, Is.EqualTo(new Vector3(4, 6, 10)));
        foreach (var corner in bounds.GetCorners())
        {
            var pixel = Project(view, corner);
            Assert.That(pixel.X, Is.InRange(0, 800));
            Assert.That(pixel.Y, Is.InRange(0, 800));
        }
        var framed = view.State;
        var point = new Vector3(13, 17, 19);
        view.Selection = new BoundingBox(point, point);
        view.Key(key, modifiers);
        Assert.That(view.State, Is.EqualTo(framed with { LookAt = point }));
        view.Selection = null;
        view.Key(key, modifiers);
        view.Strategy.FrameBounds(new BoundingBox(Vector3.Zero, Vector3.Zero));
        Assert.That(view.State, Is.EqualTo(framed with { LookAt = point }));
        view.Strategy.Reset();
        Assert.That(view.State.LookAt, Is.EqualTo(Vector3.Zero));
        Assert.That(view.State.Zoom, Is.EqualTo(10));
        Assert.That(view.State.OrthoSize, Is.EqualTo(20 * MathF.Tan(MathHelper.PiOver4 / 2)).Within(0.00001f));
    }

    private static Vector3 Project(NavigationHarness view, Vector3 point) =>
        NavigationHarness.Metrics.RenderViewport.Project(point, view.Camera.ProjectionMatrix, view.Camera.ViewMatrix, Matrix.Identity);
}
