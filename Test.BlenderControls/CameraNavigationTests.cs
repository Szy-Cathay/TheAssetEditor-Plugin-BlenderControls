using GameWorld.Core.Components.Rendering;
using GameWorld.Core.WpfWindow.Input;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Test.BlenderControls;

public class CameraNavigationTests
{
    [Test]
    public void StartupUsesAecnPoseAndReattachingAloneDoesNotOverwriteIt()
    {
        using var view = new NavigationHarness(initialize: false);
        var native = view.State;
        Assert.That(native.UseOrbitUp, Is.False);
        view.Strategy.ApplyInitialCameraState();
        Assert.That(view.State, Is.EqualTo(new ViewportCameraState(Vector3.Zero, MathHelper.ToRadians(26),
            MathHelper.ToRadians(-24), 10, 10, ProjectionType.Perspective, true)));
        view.Middle(new Vector2(30, 50));
        var visible = view.State;
        view.Strategy.Dispose();
        Assert.That(view.State, Is.EqualTo(visible));
    }

    [TestCase(175)]
    [TestCase(-220)]
    public void OrbitCrossesEitherPoleAndKeepsHorizontalSenseForTheGesture(int dy)
    {
        using var view = new NavigationHarness();
        var initial = view.State;
        view.Middle(new Vector2(10, dy));
        var crossed = view.State;
        Assert.That(MathF.Abs(crossed.Pitch), Is.GreaterThan(MathHelper.PiOver2));
        view.Frame(new Vector2(8, 0), buttons: ViewportButtons.Middle);
        Assert.That(view.State.Yaw, Is.EqualTo(initial.Yaw + 0.18f).Within(0.00001f));
        view.Frame();
        view.Middle(new Vector2(8, 0));
        Assert.That(view.State.Yaw, Is.EqualTo(initial.Yaw + 0.1f).Within(0.00001f));
        Assert.That(view.Camera.GetCameraFrame().Up.Length(), Is.EqualTo(1).Within(0.00001f));
    }

    [TestCase(ProjectionType.Perspective)]
    [TestCase(ProjectionType.Orthographic)]
    public void PanTracksPointerAtThePoleAndTakesPrecedenceOverControl(ProjectionType projection)
    {
        using var view = new NavigationHarness();
        view.Camera.TryApplyNavigationState(view.State with { Pitch = -MathHelper.PiOver2, ProjectionType = projection });
        var old = view.State;
        var pixel = Project(view, old.LookAt);
        view.Middle(new Vector2(35, 22), ViewportModifiers.Shift | ViewportModifiers.Control);
        Assert.That(Vector2.Distance(Project(view, old.LookAt), pixel + new Vector2(70, 44)), Is.LessThan(0.06));
        Assert.That(view.State.Zoom, Is.EqualTo(old.Zoom));
        Assert.That(view.State.OrthoSize, Is.EqualTo(old.OrthoSize));
    }

    [TestCase(ProjectionType.Perspective)]
    [TestCase(ProjectionType.Orthographic)]
    public void WheelIsReversibleAndControlDragUpZoomsIn(ProjectionType projection)
    {
        using var view = new NavigationHarness();
        view.Camera.TryApplyNavigationState(view.State with { ProjectionType = projection });
        view.Frame(wheel: 120);
        Assert.That(Size(view), Is.EqualTo(10 / 1.2f).Within(0.00001f));
        view.Frame(wheel: -120);
        Assert.That(Size(view), Is.EqualTo(10).Within(0.00001f));
        view.Middle(new Vector2(40, -25), ViewportModifiers.Control);
        Assert.That(Size(view), Is.EqualTo(10 * MathF.Exp(-0.25f)).Within(0.00001f));
        view.Frame(new Vector2(0, 50), buttons: ViewportButtons.Middle, modifiers: ViewportModifiers.Control);
        Assert.That(Size(view), Is.EqualTo(10 * MathF.Exp(0.25f)).Within(0.00001f));
    }

    [TestCase(30, ViewportModifiers.None)]
    [TestCase(60, ViewportModifiers.None)]
    [TestCase(144, ViewportModifiers.None)]
    [TestCase(30, ViewportModifiers.Shift)]
    [TestCase(60, ViewportModifiers.Shift)]
    [TestCase(144, ViewportModifiers.Shift)]
    [TestCase(30, ViewportModifiers.Control)]
    [TestCase(60, ViewportModifiers.Control)]
    [TestCase(144, ViewportModifiers.Control)]
    public void EqualPointerDisplacementIsIndependentOfFrameRate(int frames, ViewportModifiers modifiers)
    {
        using var reference = new NavigationHarness();
        using var sampled = new NavigationHarness();
        var displacement = new Vector2(120, -60);
        reference.Middle(displacement, modifiers);
        sampled.Middle(displacement / frames, modifiers);
        for (var i = 1; i < frames; i++)
            sampled.Frame(displacement / frames, buttons: ViewportButtons.Middle, modifiers: modifiers, seconds: 1.0 / frames);

        Assert.Multiple(() =>
        {
            Assert.That(sampled.State.Yaw, Is.EqualTo(reference.State.Yaw).Within(0.00002f));
            Assert.That(sampled.State.Pitch, Is.EqualTo(reference.State.Pitch).Within(0.00002f));
            Assert.That(sampled.State.Zoom, Is.EqualTo(reference.State.Zoom).Within(0.00015f));
            Assert.That(Vector3.Distance(sampled.State.LookAt, reference.State.LookAt), Is.LessThan(0.005));
        });
    }

    [TestCase(false)]
    [TestCase(true)]
    public void ExplicitCancelRestoresStateAndHeldMiddleCannotRestart(bool rightButton)
    {
        using var view = new NavigationHarness();
        var original = view.State;
        view.Middle(new Vector2(36, 42));
        view.Frame(new Vector2(15, 20), wheel: -120, buttons: ViewportButtons.Middle,
            mouse: rightButton ? [new(MouseButton.Right, true, Vector2.Zero, ViewportModifiers.None)] : [],
            keys: rightButton ? [] : [new(Keys.Escape, true, ViewportModifiers.None)]);
        Assert.That(view.State, Is.EqualTo(original));
        view.Frame(new Vector2(50), wheel: -120, buttons: ViewportButtons.Middle);
        Assert.That(view.State, Is.EqualTo(original));
        view.Frame();
        view.Middle(new Vector2(20, 1));
        Assert.That(view.State, Is.Not.EqualTo(original));
    }

    [Test]
    public void CaptureLossPreservesLastFrameAndRequiresANewPress()
    {
        using var view = new NavigationHarness();
        view.Middle(new Vector2(21, 30));
        var visible = view.State;
        view.Frame(new Vector2(70), buttons: ViewportButtons.Middle, generation: 1, available: false);
        view.Frame(new Vector2(70), buttons: ViewportButtons.Middle, generation: 1);
        Assert.That(view.State, Is.EqualTo(visible));
        view.Frame(position: new Vector2(22, 28), motion: new Vector2(900), buttons: ViewportButtons.Middle,
            generation: 1, mouse: [new(MouseButton.Middle, true, new Vector2(20, 24), ViewportModifiers.None)]);
        Assert.That(view.State.Yaw, Is.EqualTo(visible.Yaw + 0.02f).Within(0.00001f));
        Assert.That(view.State.Pitch, Is.EqualTo(visible.Pitch - 0.04f).Within(0.00001f));
        Assert.That(view.Captures.All(item => item.Mode == ViewportPointerCaptureMode.ContinuousWrap), Is.True);
    }

    [TestCase(MouseButton.Left)]
    [TestCase(MouseButton.Right)]
    public void AltDragCanBeDisabledAndEnabledInAnExistingStrategy(MouseButton button)
    {
        using var view = new NavigationHarness();
        var original = view.State;
        var buttons = button == MouseButton.Left ? ViewportButtons.Left : ViewportButtons.Right;
        ViewportButtonTransition[] press = [new(button, true, Vector2.Zero, ViewportModifiers.Alt)];
        view.EnableAlt = false;
        view.Frame(position: new Vector2(20), buttons: buttons, modifiers: ViewportModifiers.Alt, mouse: press);
        Assert.That(view.State, Is.EqualTo(original));
        view.Frame();
        view.EnableAlt = true;
        view.Frame(position: new Vector2(20), buttons: buttons, modifiers: ViewportModifiers.Alt, mouse: press);
        Assert.That(view.State, Is.Not.EqualTo(original));
    }

    private static float Size(NavigationHarness view) =>
        view.State.ProjectionType == ProjectionType.Orthographic ? view.State.OrthoSize : view.State.Zoom;

    private static Vector2 Project(NavigationHarness view, Vector3 point)
    {
        var pixel = NavigationHarness.Metrics.RenderViewport.Project(point,
            view.Camera.ProjectionMatrix, view.Camera.ViewMatrix, Matrix.Identity);
        return new Vector2(pixel.X, pixel.Y);
    }
}
