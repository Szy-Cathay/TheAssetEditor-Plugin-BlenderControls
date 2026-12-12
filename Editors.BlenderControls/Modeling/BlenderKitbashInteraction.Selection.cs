using Editors.KitbasherEditor.Interactions;
using GameWorld.Core.Components.Selection;
using GameWorld.Core.WpfWindow.Input;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Editors.BlenderControls.Modeling;

internal sealed partial class BlenderKitbashInteraction
{
    private IKitbashSelectionSession? _selectionSession;
    private CircleStroke? _circle;
    private Vector2? _boxStart;
    private Vector2 _boxEnd;
    private bool _radiusChanged;

    private void ToggleEditMode(GeometrySelectionMode mode)
    {
        if (BlenderSelection.IsEdit(mode))
            options.LastEditMode = mode;
        var next = mode == GeometrySelectionMode.Object ? options.LastEditMode : GeometrySelectionMode.Object;
        if (viewport.TrySetSelectionMode(next) && next == GeometrySelectionMode.Object)
            SetCircleTool(false);
    }

    private void SetCircleTool(bool circle)
    {
        if (options.Circle != circle || viewport.IsNativeGizmoSuppressed != circle)
        {
            options.Circle = circle;
            viewport.SetNativeGizmoSuppressed(circle);
        }
    }

    private void SwitchEditMode(KitbashSelectionDraft selection, GeometrySelectionMode next)
    {
        if (selection.Mode == next || selection.Meshes is not [var mesh] ||
            !viewport.TryGetMeshPose(mesh, out var pose))
            return;
        if (ReplaceSelection(new SelectionTopology(pose).Convert(selection, next)))
            options.LastEditMode = next;
    }

    private void ApplyBulkSelection(KitbashSelectionDraft selection, bool invert = false, bool linked = false)
    {
        if (selection.Mode == GeometrySelectionMode.Object && !linked)
        {
            var meshes = viewport.GetSelectableMeshes();
            ReplaceSelection(selection with
            {
                Meshes = invert ? meshes.Except(selection.Meshes ?? []).ToArray() : meshes
            });
        }
        else if (BlenderSelection.IsEdit(selection.Mode) && selection.Meshes is [var mesh] &&
            viewport.TryGetMeshPose(mesh, out var pose))
        {
            var topology = new SelectionTopology(pose);
            ReplaceSelection(linked ? topology.Linked(selection) : topology.Bulk(selection, invert));
        }
    }

    private bool ReplaceSelection(KitbashSelectionDraft draft)
    {
        if (!viewport.TryBeginSelection(out var session))
            return false;
        using (session)
            return session!.TryReplacePreview(draft) && session.TryCommit();
    }

    private void ResizeCircle(Keys key)
    {
        options.Radius = BlenderSelection.ChangeRadius(options.Radius, key == Keys.Add ? 1 : -1);
        _radiusChanged = true;
    }

    private bool HandleSelectionPointer(in KitbashInputEvent input)
    {
        if (input.Kind == KitbashInputKind.PointerDown && input.Button == MouseButton.Right && IsBusy)
        {
            FinishPointerSelection(released: false);
            return true;
        }
        if (input.Button != MouseButton.Left)
            return false;

        var point = input.LogicalPosition;
        var modifiers = input.Modifiers;
        if (input.Kind == KitbashInputKind.PointerDown)
        {
            var selection = viewport.GetSelection();
            if (IsBusy || modifiers.HasFlag(ViewportModifiers.Alt) ||
                selection.Mode != GeometrySelectionMode.Object && !BlenderSelection.IsEdit(selection.Mode) ||
                !viewport.TryAcquirePointer(ViewportPointerCaptureMode.UntilRelease, out _pointerLease))
                return false;

            if (options.Circle && BlenderSelection.IsEdit(selection.Mode))
            {
                if (!viewport.TryBeginSelection(out _selectionSession))
                {
                    ReleasePointer();
                    return false;
                }
                _circle = new CircleStroke(selection, point, modifiers);
                PaintCircle(point, modifiers);
            }
            else
                _boxStart = _boxEnd = point;
            UpdateWidget();
            return true;
        }

        if (_circle != null)
        {
            PaintCircle(point, modifiers);
            FinishPointerSelection(released: true);
            return true;
        }
        if (_boxStart is not { } start)
            return false;

        try
        {
            var pointPick = Vector2.DistanceSquared(start, point) < 16;
            var query = pointPick
                ? new KitbashSelectionQuery(KitbashSelectionShape.Point, point, XRay: options.XRay)
                : new KitbashSelectionQuery(KitbashSelectionShape.Box, start, point, XRay: options.XRay);
            if (viewport.TryPickSelection(query, out var hits))
            {
                var add = modifiers.HasFlag(ViewportModifiers.Shift);
                var remove = modifiers.HasFlag(ViewportModifiers.Control);
                ReplaceSelection(BlenderSelection.Merge(viewport.GetSelection(), hits, add, remove, toggle: add && pointPick));
            }
        }
        finally { FinishPointerSelection(released: true); }
        return true;
    }

    private void PaintCircle(Vector2 point, ViewportModifiers modifiers)
    {
        var circle = _circle!;
        circle.Observe(point, modifiers);
        var remove = modifiers.HasFlag(ViewportModifiers.Control);
        var last = circle.LastRemove == remove ? circle.LastPaint : null;
        if (last == point && !_radiusChanged)
            return;
        _radiusChanged = false;

        var query = BlenderSelection.CircleSweep(point, last, options.Radius, options.XRay);
        if (viewport.TryPickSelection(query, out var hits))
        {
            var preview = circle.Merge(hits, remove);
            if (BlenderSelection.Same(circle.Preview, preview) || _selectionSession!.TryReplacePreview(preview))
                circle.Accept(preview, point, remove);
        }
    }

    private void FinishPointerSelection(bool released)
    {
        var circle = _circle;
        var session = _selectionSession;
        _circle = null;
        _boxStart = null;
        _selectionSession = null;
        try
        {
            if (circle != null && session != null)
            {
                var result = circle.Finish(released);
                if (BlenderSelection.Same(result, circle.Preview) || session.TryReplacePreview(result))
                    session.TryCommit();
            }
        }
        finally
        {
            try { session?.Dispose(); }
            finally { ReleasePointer(); }
        }
        UpdateWidget();
    }
}
