using Editors.KitbasherEditor.Interactions;
using GameWorld.Core.Components.Gizmo;
using GameWorld.Core.Components.Selection;
using Microsoft.Xna.Framework;

namespace Editors.BlenderControls.Modeling;

internal sealed partial class BlenderKitbashInteraction
{
    public void BuildOverlay(KitbashOverlayBuilder overlay)
    {
        if (options.XRay)
            overlay.HighlightSelectionThroughGeometry(new Color(255, 183, 89));
        if (_boxStart is { } start)
            DrawBox(overlay, start, _boxEnd);
        var mode = viewport.GetSelection().Mode;
        UpdateWidget(mode);
        if (_transform == null && options.Circle && _hover is { } hover && BlenderSelection.IsEdit(mode))
            overlay.AddScreenCircle(hover, options.Radius, Color.White, 1.5f);
        if (_transform is not { } transform)
            return;

        if (transform.Constraint.Axis != GizmoAxis.None)
        {
            var length = Math.Clamp(Vector3.Distance(viewport.Camera.Position, transform.Pivot) * 3, 10, 10000);
            var axes = new[] { GizmoAxis.X, GizmoAxis.Y, GizmoAxis.Z };
            var colors = new[] { new Color(235, 75, 91), new Color(107, 212, 100), new Color(100, 150, 255) };
            for (var i = 0; i < axes.Length; i++)
            {
                if ((axes[i] == transform.Constraint.Axis) == transform.Constraint.Plane)
                    continue;
                var line = BlenderTransform.AxisDirection(axes[i], transform.Orientation) * length;
                overlay.AddWorldLine(transform.Pivot - line, transform.Pivot + line, colors[i], throughGeometry: true);
            }
        }

        if (transform.Kind is TransformKind.Rotate or TransformKind.Trackball or TransformKind.Scale)
        {
            overlay.AddScreenCircle(transform.ScreenPivot, 3, Color.White);
            overlay.AddScreenLine(transform.ScreenPivot, transform.GuidePointer, Color.White);
        }
    }

    private static void DrawBox(KitbashOverlayBuilder overlay, Vector2 first, Vector2 last)
    {
        var topRight = new Vector2(last.X, first.Y);
        var bottomLeft = new Vector2(first.X, last.Y);
        overlay.AddScreenLine(first, topRight, Color.White);
        overlay.AddScreenLine(topRight, last, Color.White);
        overlay.AddScreenLine(last, bottomLeft, Color.White);
        overlay.AddScreenLine(bottomLeft, first, Color.White);
    }

    private void UpdateWidget(GeometrySelectionMode? mode = null)
    {
        var edit = BlenderSelection.IsEdit(mode ?? viewport.GetSelection().Mode);
        SetCircleTool(edit && options.Circle);
        _widget?.UpdateState(IsBusy, edit);
    }

    private void UpdateNumericStatus(BlenderTransform transform)
    {
        if (!transform.Numeric.Active)
        {
            if (_numericStatus != null)
                ClearViewportStatus();
            return;
        }

        var status = string.Format(text("TransformStatus"), text(transform.Kind.ToString()),
            text(transform.Space.ToString()), transform.Numeric.Display);
        if ((transform.ErrorKey ?? _previewError) is { } error)
            status += Environment.NewLine + text(error);

        if (_numericStatus == status)
            return;
        _numericStatus = status;
        viewport.SetViewportStatus(status);
    }

    private void ClearViewportStatus()
    {
        _numericStatus = null;
        viewport.SetViewportStatus(null);
    }
}
