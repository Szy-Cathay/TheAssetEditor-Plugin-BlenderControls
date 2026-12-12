using System.Windows;
using Editors.KitbasherEditor.Interactions;
using GameWorld.Core.Components.Gizmo;
using GameWorld.Core.Components.Selection;
using GameWorld.Core.WpfWindow.Input;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Editors.BlenderControls.Modeling;

internal sealed partial class BlenderKitbashInteraction(
    IBlenderKitbashViewport viewport, BlenderViewportOptions options, Func<string, string> text, Action<Action> defer)
    : IKitbashInteraction
{
    private BlenderTransform? _transform;
    private IKitbashTransformSession? _transformSession;
    private KitbashTransformDelta _lastDelta = KitbashTransformDelta.Identity;
    private IDisposable? _pointerLease;
    private bool _handleDrag;
    private Vector2? _newWrappedHandleOrigin;
    private bool _confirm;
    private string? _previewError;
    private string? _numericStatus;
    private Vector2? _hover;
    private BlenderViewportWidget? _widget;
    private bool _disposed;
    private int _inputRevision;

    private bool IsBusy => _transform != null || _boxStart.HasValue || _circle != null;

    public FrameworkElement CreateViewportWidget()
    {
        _widget = new BlenderViewportWidget(options, text,
            circle =>
            {
                if (!_disposed && !IsBusy)
                    SetCircleTool(circle && BlenderSelection.IsEdit(viewport.GetSelection().Mode));
            },
            () => defer(() =>
            {
                if (!_disposed)
                    viewport.FocusViewport();
            }));
        UpdateWidget();
        return _widget;
    }

    public bool TryHandleInput(in KitbashInputEvent input)
    {
        if (input.Kind != KitbashInputKind.KeyUp)
            _inputRevision++;
        if (_transform is { } transform)
            return HandleTransformInput(transform, input);
        if (input.Kind is KitbashInputKind.PointerDown or KitbashInputKind.PointerUp)
            return HandleSelectionPointer(input);
        if (input.Kind != KitbashInputKind.KeyDown)
            return false;

        var key = input.Key;
        var mods = input.Modifiers;
        var selection = viewport.GetSelection();
        var edit = BlenderSelection.IsEdit(selection.Mode);
        if (IsBusy)
        {
            if (key == Keys.Escape)
                FinishPointerSelection(released: false);
            else if (_circle != null && key is Keys.Add or Keys.Subtract)
                ResizeCircle(key);
            else
                return OverrideNativeTool(key);
            return true;
        }

        if (mods == ViewportModifiers.Control && key == Keys.Z)
        {
            viewport.TryUndo();
            return true;
        }
        if (mods == (ViewportModifiers.Control | ViewportModifiers.Shift) && key == Keys.Z)
        {
            viewport.TryRedo();
            return true;
        }
        if (mods == ViewportModifiers.Control && key is Keys.I or Keys.L)
        {
            ApplyBulkSelection(selection, invert: key == Keys.I, linked: key == Keys.L);
            return true;
        }
        if (key == Keys.A && mods is ViewportModifiers.None or ViewportModifiers.Alt)
        {
            if (mods == ViewportModifiers.Alt)
                ReplaceSelection(BlenderSelection.Clear(selection));
            else
                ApplyBulkSelection(selection);
            return true;
        }
        if (key == Keys.Tab && mods == ViewportModifiers.None)
        {
            ToggleEditMode(selection.Mode);
            return true;
        }
        if ((mods & ~ViewportModifiers.Shift) == 0)
        {
            if (edit && key is Keys.D1 or Keys.D2 or Keys.D3)
            {
                SwitchEditMode(selection, key switch
                {
                    Keys.D1 => GeometrySelectionMode.Vertex,
                    Keys.D2 => GeometrySelectionMode.Edge,
                    _ => GeometrySelectionMode.Face
                });
                return true;
            }
            if (edit && key == Keys.W)
                SetCircleTool(!options.Circle);
            if (edit && options.Circle && key is Keys.Add or Keys.Subtract)
            {
                ResizeCircle(key);
                return true;
            }
            if (key is Keys.G or Keys.R or Keys.S)
            {
                var kind = key switch { Keys.G => TransformKind.Move, Keys.R => TransformKind.Rotate, _ => TransformKind.Scale };
                BeginTransform(kind, input.LogicalPosition, TransformConstraint.Free, handle: false);
                return true;
            }
        }
        return OverrideNativeTool(key);
    }

    internal static bool OverrideNativeTool(Keys key) => key is Keys.Q or Keys.W or Keys.E or Keys.R;

    public bool TryBeginHandleDrag(in KitbashHandleHit hit)
    {
        if (IsBusy || options.Circle || hit.Modifiers.HasFlag(ViewportModifiers.Alt))
            return false;
        var constraint = hit.Axis switch
        {
            GizmoAxis.X or GizmoAxis.Y or GizmoAxis.Z => new TransformConstraint(hit.Axis),
            _ => TransformConstraint.Free
        };
        if (constraint.Axis == GizmoAxis.None)
            return false;
        var kind = hit.Mode switch
        {
            GizmoMode.Translate => TransformKind.Move,
            GizmoMode.Rotate => TransformKind.Rotate,
            _ => TransformKind.Scale
        };
        return BeginTransform(kind, hit.LogicalPosition, constraint, handle: true);
    }

    private bool BeginTransform(TransformKind kind, Vector2 origin, TransformConstraint constraint, bool handle)
    {
        var selection = viewport.GetSelection();
        var metrics = viewport.Metrics;
        if (BlenderSelection.IsEmpty(selection) || !metrics.IsValid ||
            selection.Meshes is not { Count: > 0 } meshes)
            return false;
        if (!viewport.TryGetMeshPose(meshes[0], out var pose))
            return false;

        var local = Matrix.Identity;
        if (pose.World.Decompose(out _, out var orientation, out _) &&
            float.IsFinite(orientation.LengthSquared()) && orientation.LengthSquared() > 0)
            local = Matrix.CreateFromQuaternion(Quaternion.Normalize(orientation));
        var pivot = GetPivot(selection, pose);
        var camera = viewport.Camera;
        if (!float.IsFinite(pivot.LengthSquared()))
            return false;
        var capture = kind is TransformKind.Move or TransformKind.Scale
            ? ViewportPointerCaptureMode.ContinuousWrap : ViewportPointerCaptureMode.UntilRelease;
        if (!viewport.TryAcquirePointer(capture, out _pointerLease))
            return false;
        var draft = new BlenderTransform(kind, origin, pivot, local, options.Space, camera, metrics.LogicalSize, constraint);
        try
        {
            if (!viewport.TryBeginTransform(new KitbashTransformRequest(pivot, $"Kitbash {kind}"), out _transformSession))
                return false;

            _transform = draft;
            _lastDelta = KitbashTransformDelta.Identity;
            _handleDrag = handle;
            _newWrappedHandleOrigin = handle && capture == ViewportPointerCaptureMode.ContinuousWrap ? origin : null;
            _confirm = false;
            _previewError = null;
            UpdateWidget();
            return true;
        }
        finally
        {
            if (_transform == null)
                ReleasePointer();
        }
    }

    private Vector3 GetPivot(KitbashSelectionDraft selection, KitbashMeshPose first)
    {
        if (options.Pivot == PivotType.WorldOrigin)
            return Vector3.Zero;
        if (options.Pivot == PivotType.ObjectCenter)
            return ObjectCenter(first);
        if (selection.Mode == GeometrySelectionMode.Object)
        {
            var centers = new List<Vector3> { ObjectCenter(first) };
            foreach (var mesh in selection.Meshes!.Skip(1))
                if (viewport.TryGetMeshPose(mesh, out var pose))
                    centers.Add(ObjectCenter(pose));
            return Mean(centers);
        }
        var selected = new SelectionTopology(first).SelectedVertices(selection)
            .Where(index => (uint)index < (uint)first.WorldVertices.Count);
        return Mean(selected.Select(index => first.WorldVertices[index]));
    }

    private static Vector3 ObjectCenter(KitbashMeshPose pose)
    {
        if (pose.WorldVertices.Count == 0)
            return pose.World.Translation;
        var bounds = BoundingBox.CreateFromPoints(pose.WorldVertices);
        return bounds.Min * 0.5f + bounds.Max * 0.5f;
    }

    private static Vector3 Mean(IEnumerable<Vector3> vertices)
    {
        double x = 0, y = 0, z = 0;
        var count = 0;
        foreach (var vertex in vertices)
        {
            x += vertex.X;
            y += vertex.Y;
            z += vertex.Z;
            count++;
        }
        return count == 0 ? Vector3.Zero : new((float)(x / count), (float)(y / count), (float)(z / count));
    }

    private bool HandleTransformInput(BlenderTransform transform, in KitbashInputEvent input)
    {
        if (input.Kind is KitbashInputKind.Text or KitbashInputKind.Paste)
        {
            transform.Numeric.InsertText(input.Text ?? "", paste: input.Kind == KitbashInputKind.Paste);
            return true;
        }
        if (input.Kind is KitbashInputKind.PointerDown or KitbashInputKind.PointerUp)
        {
            if (input.Kind == KitbashInputKind.PointerDown && input.Button == MouseButton.Right)
                FinishTransform(commit: false);
            else if (input.Button == MouseButton.Left && input.Kind ==
                (_handleDrag ? KitbashInputKind.PointerUp : KitbashInputKind.PointerDown))
                _confirm = true;
            return true;
        }
        if (input.Kind != KitbashInputKind.KeyDown)
            return false;

        var key = input.Key;
        var modifiers = input.Modifiers;
        var control = modifiers.HasFlag(ViewportModifiers.Control);
        var shift = modifiers.HasFlag(ViewportModifiers.Shift);
        if (key == Keys.Escape)
        {
            FinishTransform(commit: false);
            return true;
        }
        if (key == Keys.Enter)
        {
            _confirm = true;
            return true;
        }
        if (transform.Numeric.Edit(key, control, shift))
            return true;
        if ((modifiers & ~ViewportModifiers.Shift) == 0)
        {
            if (!_handleDrag && !transform.Numeric.Active && key == Keys.R &&
                transform.Kind is TransformKind.Rotate or TransformKind.Trackball)
            {
                transform.ToggleTrackball(input.LogicalPosition);
                return true;
            }
            if (key is Keys.X or Keys.Y or Keys.Z && !transform.Numeric.ExpressionMode)
            {
                transform.CycleAxis(key switch { Keys.X => GizmoAxis.X, Keys.Y => GizmoAxis.Y, _ => GizmoAxis.Z }, shift);
                return true;
            }
            if (OverrideNativeTool(key))
            {
                if (transform.Numeric.ExpressionMode || key == Keys.E && transform.Numeric.Active)
                    transform.Numeric.InsertText(key.ToString().ToLowerInvariant());
                return true;
            }
        }
        // Keep viewport-local routing for textual input. The host turns Ctrl+V into one Paste event.
        return OverrideNativeTool(key) ||
            key is Keys.Tab or Keys.Delete or Keys.Back or Keys.Left or Keys.Right or Keys.Home or Keys.End ||
            control && key is (Keys.Z or Keys.I or Keys.L or Keys.A);
    }

    public void Update(in KitbashViewportFrame frame)
    {
        _hover = frame.IsPointerOverViewport ? frame.LogicalPosition : null;
        if (_transform is { } transform && _transformSession is { } session)
        {
            if (!frame.HasViewportFocus || !frame.IsPointerAvailable || !frame.Metrics.IsValid)
            {
                FinishTransform(commit: false);
                return;
            }

            // A handle press is routed after the mouse sample for this frame. Wrapping starts
            // at capture, so use the press-to-sample motion for that first update.
            var motion = _newWrappedHandleOrigin is { } press ? frame.LogicalPosition - press : frame.PointerDelta;
            _newWrappedHandleOrigin = null;
            transform.MovePointer(frame.LogicalPosition, motion, frame.Modifiers.HasFlag(ViewportModifiers.Shift));
            var valid = transform.TryGetDelta(frame.Modifiers, out var delta);
            _previewError = null;
            if (valid && delta != _lastDelta)
            {
                valid = session.TryReplacePreview(delta);
                if (valid)
                    _lastDelta = delta;
                else
                    _previewError = "InvalidTransform";
            }
            if (_confirm)
            {
                _confirm = false;
                if (valid)
                {
                    FinishTransform(commit: true);
                    return;
                }
            }
            UpdateNumericStatus(transform);
        }
        else if (frame.IsPointerAvailable)
        {
            if (_circle != null)
                PaintCircle(frame.LogicalPosition, frame.Modifiers);
            if (_boxStart.HasValue)
                _boxEnd = frame.LogicalPosition;
        }
    }

    private void FinishTransform(bool commit)
    {
        var session = _transformSession;
        _transformSession = null;
        _transform = null;
        _newWrappedHandleOrigin = null;
        _confirm = false;
        _previewError = null;
        try
        {
            if (commit)
                session?.TryCommit();
        }
        finally
        {
            try { session?.Dispose(); }
            finally
            {
                ReleasePointer();
                ClearViewportStatus();
            }
        }
        UpdateWidget();
    }

    private void ReleasePointer()
    {
        var pointer = _pointerLease;
        _pointerLease = null;
        pointer?.Dispose();
    }

    public void OnInterrupted(KitbashInterruption reason)
    {
        _hover = null;
        if (_transform != null)
            FinishTransform(commit: false);
        else
            ClearViewportStatus();

        if (reason is KitbashInterruption.NativeToolSelected or KitbashInterruption.Disabled or
            KitbashInterruption.Disposed or KitbashInterruption.Conflict or KitbashInterruption.Faulted)
            SetCircleTool(false);

        var circle = _circle;
        _circle = null;
        _boxStart = null;
        try { _selectionSession?.Dispose(); }
        finally
        {
            _selectionSession = null;
            ReleasePointer();
        }

        if (circle != null &&
            reason is (KitbashInterruption.FocusLost or KitbashInterruption.CaptureLost or KitbashInterruption.ViewportHidden) &&
            !BlenderSelection.Same(circle.Baseline, circle.Preview))
        {
            // The host has rolled back and blocks replacement transactions inside this callback.
            // Replay after it returns, only if the original selection and geometry still match.
            var revision = _inputRevision;
            var mesh = circle.Baseline.Meshes?.FirstOrDefault();
            var geometry = mesh?.Geometry;
            defer(() =>
            {
                if (!_disposed && revision == _inputRevision && !IsBusy && ReferenceEquals(mesh?.Geometry, geometry) &&
                    BlenderSelection.Same(viewport.GetSelection(), circle.Baseline))
                    ReplaceSelection(circle.Preview);
            });
        }
        UpdateWidget();
    }

    public void Dispose()
    {
        _disposed = true;
        OnInterrupted(KitbashInterruption.Disposed);
        _widget = null;
    }
}
