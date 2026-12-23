using GameWorld.Core.Components.Navigation;
using GameWorld.Core.Components.Rendering;
using GameWorld.Core.WpfWindow.Input;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Editors.BlenderControls.Navigation;

internal sealed class BlenderViewportNavigation(
    ArcBallCamera camera,
    Func<Vector2, NavigationAxis> hitTestAxis,
    Func<MouseButton, ViewportPointerCaptureMode, bool> tryCapture,
    BlenderViewportNavigation.TryGetBounds tryGetBounds,
    Func<bool> enableAltNavigation,
    Action? focusEditorSelection = null) : IViewportNavigation
{
    internal delegate bool TryGetBounds(out BoundingBox bounds);

    private readonly BlenderViewTransition _transition = new();
    private MouseButton? _dragButton;
    private MouseButton? _waitForRelease;
    private ViewportCameraState _gestureStart;
    private bool _gestureStartAutoPerspective;
    private bool _autoPerspectiveOnOrbit;
    private bool _axisPressHeld;
    private float _orbitDirection;
    private long? _inputGeneration;

    public void ApplyInitialCameraState() =>
        Apply(new ViewportCameraState(Vector3.Zero, MathHelper.ToRadians(26), MathHelper.ToRadians(-24),
            10, 10, ProjectionType.Perspective, true));

    public void Update(in ViewportNavigationFrame frame)
    {
        if (_inputGeneration != frame.InputGeneration || !frame.IsPointerAvailable)
        {
            // A normal capture release also advances the generation. Only losing pointer access cancels here.
            if (!frame.IsPointerAvailable)
                CancelTransition();
            _inputGeneration = frame.InputGeneration;
            _dragButton = null;
            _axisPressHeld = false;
        }

        if (_waitForRelease is { } cancelled)
        {
            if (IsHeld(frame.Buttons, cancelled) && !HasNewPress(frame.ButtonTransitions.Span, cancelled))
                return;
            _waitForRelease = null;
        }

        if (!frame.IsPointerAvailable)
            return;

        if (_dragButton is { } active && IsCancelRequested(frame))
        {
            Apply(_gestureStart);
            _autoPerspectiveOnOrbit = _gestureStartAutoPerspective;
            _dragButton = null;
            _waitForRelease = active;
            CancelTransition();
            return;
        }

        if (_dragButton is { } held && !IsHeld(frame.Buttons, held))
            _dragButton = null;

        if (_axisPressHeld)
        {
            _axisPressHeld = IsHeld(frame.Buttons, MouseButton.Left);
            if (frame.WheelDelta != 0)
                CancelTransition();
            if (!HandleKeys(frame))
                _transition.Advance(camera, frame.Elapsed);
            return;
        }

        if (_dragButton == null && TryStartDragOrAxis(frame, out var start))
        {
            if (_dragButton is { } button)
            {
                if (IsCancelRequested(frame, acceptRightButton: button != MouseButton.Right))
                {
                    _dragButton = null;
                    _waitForRelease = button;
                }
                else
                {
                    ApplyWheel(frame.WheelDelta);
                    UpdateDrag(frame, frame.LogicalPosition - start.LogicalPosition, start.Modifiers);
                }
            }
            return;
        }

        ApplyWheel(frame.WheelDelta);

        if (_dragButton != null)
        {
            UpdateDrag(frame, frame.PointerDelta, frame.Modifiers);
            return;
        }

        if (!HandleKeys(frame) && frame.WheelDelta == 0)
            _transition.Advance(camera, frame.Elapsed);
    }

    private bool TryStartDragOrAxis(in ViewportNavigationFrame frame, out ViewportButtonTransition start)
    {
        start = default;
        foreach (var edge in frame.ButtonTransitions.Span)
        {
            if (!edge.IsPressed)
                continue;

            var altDrag = edge.Button is MouseButton.Left or MouseButton.Right &&
                enableAltNavigation() && edge.Modifiers.HasFlag(ViewportModifiers.Alt);
            var axis = edge.Button == MouseButton.Left && !altDrag
                ? hitTestAxis(edge.LogicalPosition) : NavigationAxis.None;
            if (axis != NavigationAxis.None && tryCapture(MouseButton.Left, ViewportPointerCaptureMode.UntilRelease))
            {
                _axisPressHeld = IsHeld(frame.Buttons, MouseButton.Left);
                ApplyWheel(frame.WheelDelta);
                RequestView(ViewForAxis(axis));
                return true;
            }

            if ((edge.Button != MouseButton.Middle && !altDrag) ||
                !tryCapture(edge.Button, ViewportPointerCaptureMode.ContinuousWrap))
                continue;

            CancelTransition();
            _dragButton = edge.Button;
            _gestureStart = camera.CaptureNavigationState();
            _gestureStartAutoPerspective = _autoPerspectiveOnOrbit;
            _orbitDirection = MathF.Cos(_gestureStart.Pitch) < 0 ? -1 : 1;
            start = edge;
            return true;
        }
        return false;
    }

    private void UpdateDrag(in ViewportNavigationFrame frame, Vector2 motion, ViewportModifiers modifiers)
    {
        if (_dragButton != MouseButton.Middle &&
            (!enableAltNavigation() || !modifiers.HasFlag(ViewportModifiers.Alt)))
        {
            _waitForRelease = _dragButton;
            _dragButton = null;
            return;
        }

        if (_dragButton == MouseButton.Right ||
            _dragButton == MouseButton.Middle && modifiers.HasFlag(ViewportModifiers.Shift))
        {
            Pan(motion, frame.Metrics);
        }
        else if (_dragButton == MouseButton.Middle && modifiers.HasFlag(ViewportModifiers.Control))
        {
            Zoom(MathF.Exp(Math.Clamp(motion.Y * 0.01f, -10, 10)));
        }
        else
        {
            Orbit(motion);
        }

        if (_dragButton is { } button && !IsHeld(frame.Buttons, button))
            _dragButton = null;
    }

    private void Orbit(Vector2 motion)
    {
        var state = camera.CaptureNavigationState();
        if (_dragButton == MouseButton.Middle && state.ProjectionType == ProjectionType.Orthographic && _autoPerspectiveOnOrbit)
        {
            state = FlipProjection(state);
            _autoPerspectiveOnOrbit = false;
        }

        Apply(state with
        {
            Yaw = MathHelper.WrapAngle(state.Yaw + motion.X * 0.01f * _orbitDirection),
            Pitch = MathHelper.WrapAngle(state.Pitch - motion.Y * 0.01f),
            UseOrbitUp = true
        });
    }

    private void Pan(Vector2 motion, ViewportMetrics metrics)
    {
        if (motion == Vector2.Zero || !metrics.IsValid)
            return;
        var state = camera.CaptureNavigationState();
        var frame = camera.GetCameraFrame();
        var height = state.ProjectionType == ProjectionType.Orthographic
            ? state.OrthoSize : BlenderViewTransition.PerspectiveHeight(state.Zoom);
        var aspect = (float)metrics.RenderViewport.Width / metrics.RenderViewport.Height;
        // Same focal-plane displacement as unprojecting at the target depth. Using the camera basis
        // avoids near/far depth round-off accumulating on high-refresh displays. AE mirrors X.
        var displacement = frame.Right * (motion.X * height * aspect / metrics.LogicalSize.X)
            + frame.Up * (motion.Y * height / metrics.LogicalSize.Y);
        Apply(state with { LookAt = state.LookAt + displacement });
    }

    private void Zoom(float factor)
    {
        var state = camera.CaptureNavigationState();
        Apply(state.ProjectionType == ProjectionType.Orthographic
            ? state with { OrthoSize = state.OrthoSize * factor }
            : state with { Zoom = state.Zoom * factor });
    }

    private void ApplyWheel(int delta)
    {
        if (delta == 0)
            return;
        CancelTransition();
        // The host reports forward WPF scroll as positive. AECN uses previous minus current.
        Zoom(MathF.Pow(1.2f, Math.Clamp(-delta / 120f, -20, 20)));
    }

    private bool HandleKeys(in ViewportNavigationFrame frame)
    {
        var handled = false;
        foreach (var edge in frame.KeyTransitions.Span)
            if (!edge.IsPressed)
                handled |= HandleKeyRelease(edge);
        return handled;
    }

    private bool HandleKeyRelease(ViewportKeyTransition edge)
    {
        var control = edge.Modifiers == ViewportModifiers.Control;
        // Leave combinations such as AE's Ctrl+Shift+F search to the host.
        if (!control && edge.Modifiers != ViewportModifiers.None)
            return false;
        switch (edge.Key)
        {
            case Keys.NumPad1: RequestView(control ? ViewPresetType.Back : ViewPresetType.Front); return true;
            case Keys.NumPad3: RequestView(control ? ViewPresetType.Left : ViewPresetType.Right); return true;
            case Keys.NumPad7: RequestView(control ? ViewPresetType.Bottom : ViewPresetType.Top); return true;
            case Keys.NumPad5 when !control:
                CancelTransition();
                _autoPerspectiveOnOrbit = false;
                Apply(FlipProjection(camera.CaptureNavigationState()));
                return true;
            case Keys.Decimal when !control:
            case Keys.F when control:
                CancelTransition();
                if (tryGetBounds(out var bounds))
                    ApplyBounds(bounds);
                else
                    focusEditorSelection?.Invoke();
                return true;
            default:
                return false;
        }
    }

    private static ViewportCameraState FlipProjection(ViewportCameraState state) =>
        state.ProjectionType == ProjectionType.Perspective
            ? state with { ProjectionType = ProjectionType.Orthographic, OrthoSize = BlenderViewTransition.PerspectiveHeight(state.Zoom) }
            : state with { ProjectionType = ProjectionType.Perspective, Zoom = BlenderViewTransition.DistanceForHeight(state.OrthoSize) };

    public void RequestView(ViewPresetType view)
    {
        _autoPerspectiveOnOrbit = view != ViewPresetType.Perspective;
        _transition.Start(camera.CaptureNavigationState(), view);
    }

    private ViewPresetType ViewForAxis(NavigationAxis axis)
    {
        var view = ViewPresets.AxisToViewPreset(axis);
        var (yaw, pitch) = BlenderViewTransition.Angles(view);
        var direction = Vector3.Transform(Vector3.Forward, Matrix.CreateFromYawPitchRoll(yaw, pitch, 0));
        // The host can return the near endpoint when two axis dots overlap.
        if (Vector3.Dot(direction, camera.GetCameraFrame().Forward) < 0.999999f)
            return view;
        return view switch
        {
            ViewPresetType.Front => ViewPresetType.Back,
            ViewPresetType.Back => ViewPresetType.Front,
            ViewPresetType.Right => ViewPresetType.Left,
            ViewPresetType.Left => ViewPresetType.Right,
            ViewPresetType.Top => ViewPresetType.Bottom,
            ViewPresetType.Bottom => ViewPresetType.Top,
            _ => view
        };
    }

    public void FrameBounds(in BoundingBox bounds)
    {
        CancelTransition();
        // PR 1 routes an empty vertex/face selection as a zero-size box at the mesh origin.
        if (IsPoint(bounds) && !tryGetBounds(out _))
            return;
        ApplyBounds(bounds);
    }

    private static bool IsPoint(in BoundingBox bounds) => Vector3.DistanceSquared(bounds.Min, bounds.Max) < 0.00000001f;

    private void ApplyBounds(in BoundingBox bounds)
    {
        var center = (bounds.Min + bounds.Max) * 0.5f;
        var state = camera.CaptureNavigationState() with { LookAt = center };
        if (!IsPoint(bounds))
        {
            var metrics = camera.GetViewportMetrics();
            var aspect = metrics.IsValid ? metrics.LogicalSize.X / metrics.LogicalSize.Y : 1;
            var view = camera.ViewMatrix;
            var distance = 0.01f;
            var height = 0f;
            var depth = 0f;
            foreach (var corner in bounds.GetCorners())
            {
                var point = Vector3.TransformNormal(corner - center, view);
                var halfHeight = Math.Max(MathF.Abs(point.Y), MathF.Abs(point.X) / aspect) * 1.2f;
                height = Math.Max(height, 2 * halfHeight);
                distance = Math.Max(distance, point.Z + BlenderViewTransition.DistanceForHeight(2 * halfHeight));
                depth = Math.Max(depth, point.Z);
            }
            state = state.ProjectionType == ProjectionType.Orthographic
                ? state with { OrthoSize = Math.Max(height, 0.1f), Zoom = Math.Max(BlenderViewTransition.DistanceForHeight(Math.Max(height, 0.1f)), depth + 0.02f) }
                : state with { Zoom = Math.Max(distance, depth + 0.02f) };
        }
        Apply(state);
    }

    public void Reset()
    {
        CancelTransition();
        Apply(camera.CaptureNavigationState() with { LookAt = Vector3.Zero, Zoom = 10, OrthoSize = BlenderViewTransition.PerspectiveHeight(10) });
    }

    public void CancelTransition() => _transition.Cancel();

    public void Dispose()
    {
        CancelTransition();
        _dragButton = null;
        _waitForRelease = null;
        _axisPressHeld = false;
    }

    private void Apply(in ViewportCameraState state)
    {
        if (state != camera.CaptureNavigationState())
            camera.TryApplyNavigationState(state);
    }

    private static bool IsCancelRequested(in ViewportNavigationFrame frame, bool acceptRightButton = true)
    {
        foreach (var edge in frame.KeyTransitions.Span)
            if (edge.IsPressed && edge.Key == Keys.Escape)
                return true;
        return acceptRightButton && HasNewPress(frame.ButtonTransitions.Span, MouseButton.Right);
    }

    private static bool HasNewPress(ReadOnlySpan<ViewportButtonTransition> edges, MouseButton button)
    {
        foreach (var edge in edges)
            if (edge.IsPressed && edge.Button == button)
                return true;
        return false;
    }

    private static bool IsHeld(ViewportButtons buttons, MouseButton button) =>
        (buttons & (button switch
        {
            MouseButton.Left => ViewportButtons.Left,
            MouseButton.Right => ViewportButtons.Right,
            MouseButton.Middle => ViewportButtons.Middle,
            _ => ViewportButtons.None
        })) != 0;
}
