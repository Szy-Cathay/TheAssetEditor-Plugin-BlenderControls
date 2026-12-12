using Editors.KitbasherEditor.Interactions;
using GameWorld.Core.Components.Gizmo;
using GameWorld.Core.Components.Rendering;
using GameWorld.Core.WpfWindow.Input;
using Microsoft.Xna.Framework;

namespace Editors.BlenderControls.Modeling;

internal enum TransformKind { Move, Rotate, Trackball, Scale }

internal readonly record struct TransformConstraint(GizmoAxis Axis, bool Plane = false)
{
    public static TransformConstraint Free => new(GizmoAxis.None);
}

internal sealed class BlenderTransform
{
    private readonly ViewportCameraFrame _camera;
    private readonly Vector2 _size;
    private readonly Matrix _viewProjection;
    private readonly Matrix _inverseViewProjection;
    private readonly Matrix _localOrientation;
    private readonly TransformSpace _initialSpace;
    private readonly float _screenSign;
    private readonly Vector2 _scaleStart;
    private Vector2 _previous;
    private Vector2 _accumulated;
    private double _angle;

    public BlenderTransform(TransformKind kind, Vector2 origin, Vector3 pivot, Matrix localOrientation,
        TransformSpace space, ViewportCameraFrame camera, Vector2 logicalSize, TransformConstraint constraint)
    {
        Kind = kind;
        Space = _initialSpace = space;
        Constraint = constraint;
        Pivot = pivot;
        _previous = origin;
        _camera = camera;
        _size = logicalSize;
        _viewProjection = camera.View * camera.Projection;
        _inverseViewProjection = Matrix.Invert(_viewProjection);
        _localOrientation = localOrientation;
        _screenSign = camera.Projection.M11 * camera.Projection.M22 -
            camera.Projection.M12 * camera.Projection.M21 < 0 ? -1 : 1;
        ScreenPivot = ProjectPivot(pivot, origin);
        var start = origin - ScreenPivot;
        _scaleStart = start.LengthSquared() >= 1 ? start : Vector2.UnitX;
        UpdateFieldCount();
    }

    public TransformKind Kind { get; private set; }
    public TransformSpace Space { get; private set; }
    public TransformConstraint Constraint { get; private set; }
    public Matrix Orientation => Space == TransformSpace.Local ? _localOrientation : Matrix.Identity;
    public Vector3 Pivot { get; }
    public Vector2 ScreenPivot { get; }
    public Vector2 GuidePointer => Kind == TransformKind.Scale ? ScreenPivot + _scaleStart + _accumulated : _previous;
    public TransformNumericInput Numeric { get; } = new();
    public string? ErrorKey { get; private set; }

    public void CycleAxis(GizmoAxis axis, bool plane)
    {
        if (Kind == TransformKind.Trackball)
            return;
        var constraint = new TransformConstraint(axis, plane && Kind != TransformKind.Rotate);
        if (Constraint != constraint)
        {
            Constraint = constraint;
            Space = _initialSpace;
        }
        else if (Space == _initialSpace)
            Space = Space == TransformSpace.Local ? TransformSpace.World : TransformSpace.Local;
        else
        {
            Constraint = TransformConstraint.Free;
            Space = _initialSpace;
        }
        UpdateFieldCount();
    }

    public void ToggleTrackball(Vector2 position)
    {
        Kind = Kind == TransformKind.Rotate ? TransformKind.Trackball : TransformKind.Rotate;
        Constraint = TransformConstraint.Free;
        Space = _initialSpace;
        _previous = position;
        _accumulated = Vector2.Zero;
        _angle = 0;
        Numeric.Reset();
        UpdateFieldCount();
    }

    private void UpdateFieldCount()
    {
        Numeric.FieldCount = Kind switch
        {
            TransformKind.Trackball => 2,
            TransformKind.Rotate => 1,
            _ when Constraint.Plane => 2,
            _ when Constraint.Axis == GizmoAxis.None => 3,
            _ => 1
        };
    }

    public void MovePointer(Vector2 position, Vector2 wrappedDelta, bool fine)
    {
        if (Kind == TransformKind.Rotate)
        {
            var before = _previous - ScreenPivot;
            var after = position - ScreenPivot;
            if (before.LengthSquared() >= 1 && after.LengthSquared() >= 1)
                _angle += Math.Atan2((double)before.X * after.Y - (double)before.Y * after.X,
                    (double)before.X * after.X + (double)before.Y * after.Y) * (fine ? 1.0 / 30 : 1);
        }
        else if (Kind == TransformKind.Trackball)
            _accumulated += (position - _previous) * (fine ? 1f / 30 : 1);
        else
            _accumulated += wrappedDelta * (fine ? 0.1f : 1);
        _previous = position;
    }

    public bool TryGetDelta(ViewportModifiers modifiers, out KitbashTransformDelta delta)
    {
        ErrorKey = null;
        delta = KitbashTransformDelta.Identity;
        var numeric = Numeric.Active;
        var neutral = Kind == TransformKind.Scale ? 1 : 0;
        if (!Numeric.TryGetValues(neutral, out var values, out var multiple))
        {
            ErrorKey = "InvalidExpression";
            return false;
        }

        var snap = !numeric && modifiers.HasFlag(ViewportModifiers.Control);
        var fine = modifiers.HasFlag(ViewportModifiers.Shift);
        var axis = AxisDirection(Constraint.Axis, Orientation);
        switch (Kind)
        {
            case TransformKind.Move:
                var local = numeric
                    ? MapNumeric(values, multiple, 0)
                    : Vector3.TransformNormal(PointerTranslation(axis), Matrix.Transpose(Orientation));
                if (snap)
                    local = Snap(local, fine ? 0.1f : 1);
                delta = delta with { Translation = Vector3.TransformNormal(local, Orientation) };
                break;
            case TransformKind.Rotate:
                var angle = numeric ? values.X : MathHelper.ToDegrees((float)_angle) * _screenSign;
                if (!numeric && Constraint.Axis != GizmoAxis.None && Vector3.Dot(axis, _camera.Forward) < 0)
                    angle = -angle;
                if (snap)
                    angle = Snap(angle, fine ? 1 : 5);
                delta = delta with { Rotation = Quaternion.CreateFromAxisAngle(
                    Constraint.Axis == GizmoAxis.None ? _camera.Forward : axis, MathHelper.ToRadians(angle)) };
                break;
            case TransformKind.Trackball:
                var angles = numeric ? new Vector2(values.X, values.Y) :
                    new Vector2(_accumulated.Y, _accumulated.X * _screenSign) * MathHelper.ToDegrees(0.01f);
                if (snap)
                    angles = new(Snap(angles.X, fine ? 1 : 5), Snap(angles.Y, fine ? 1 : 5));
                var angular = _camera.Right * MathHelper.ToRadians(angles.X) + _camera.Up * MathHelper.ToRadians(angles.Y);
                var length = angular.Length();
                if (!float.IsFinite(length))
                {
                    ErrorKey = "InvalidTransform";
                    return false;
                }
                if (length > 1e-7f)
                    delta = delta with { Rotation = Quaternion.CreateFromAxisAngle(angular / length, length) };
                break;
            case TransformKind.Scale:
                var vector = _scaleStart + _accumulated;
                var factor = vector.Length() / _scaleStart.Length();
                if (Vector2.Dot(vector, _scaleStart) < 0)
                    factor = -factor;
                if (snap)
                    factor = Snap(factor, fine ? 0.01f : 0.1f);
                // A pointer crossing the pivot must be able to continue through to a negative scale.
                if (!numeric && factor == 0)
                    factor = MathF.CopySign(0.0001f, factor);
                var factors = MapNumeric(numeric ? values : new Vector3(factor), numeric && multiple, 1);
                if (!TryEncodeScale(factors, out var scale))
                    return false;
                delta = delta with { Scale = scale };
                break;
        }
        return true;
    }

    private bool TryEncodeScale(Vector3 factors, out Vector3 scale)
    {
        scale = factors;
        if (factors.X == 0 || factors.Y == 0 || factors.Z == 0)
        {
            ErrorKey = "ZeroScale";
            return false;
        }
        if (Space == TransformSpace.World || factors.X == factors.Y && factors.Y == factors.Z)
            return true;

        // Conjugate the scale into world space. PR 2 can accept it when its world matrix is diagonal.
        var world = Matrix.Transpose(Orientation) * Matrix.CreateScale(factors) * Orientation;
        var tolerance = 1e-6f * Math.Max(1, Math.Max(Math.Abs(factors.X), Math.Max(Math.Abs(factors.Y), Math.Abs(factors.Z))));
        if (Math.Abs(world.M12) > tolerance || Math.Abs(world.M13) > tolerance ||
            Math.Abs(world.M23) > tolerance)
        {
            ErrorKey = "LocalScaleUnavailable";
            return false;
        }
        scale = new(world.M11, world.M22, world.M33);
        return true;
    }

    private Vector3 MapNumeric(Vector3 values, bool multiple, float neutral)
    {
        var first = values.X;
        var second = multiple ? values.Y : first;
        if (Constraint.Plane)
            return Constraint.Axis switch
            {
                GizmoAxis.X => new(neutral, first, second),
                GizmoAxis.Y => new(first, neutral, second),
                _ => new(first, second, neutral)
            };
        return Constraint.Axis switch
        {
            GizmoAxis.X => new(first, neutral, neutral),
            GizmoAxis.Y => new(neutral, first, neutral),
            GizmoAxis.Z => new(neutral, neutral, first),
            _ when multiple => values,
            _ => Kind == TransformKind.Scale ? new(first) : new(first, neutral, neutral)
        };
    }

    private Vector3 PointerTranslation(Vector3 axis)
    {
        var clip = Vector4.Transform(new Vector4(Pivot, 1), _viewProjection);
        var displacement = Vector4.Transform(new Vector4(2 * _accumulated.X / _size.X * clip.W,
            -2 * _accumulated.Y / _size.Y * clip.W, 0, 0), _inverseViewProjection);
        var free = new Vector3(displacement.X, displacement.Y, displacement.Z);
        if (Constraint.Axis == GizmoAxis.None)
            return free;

        var backward = -_camera.Forward;
        if (!Constraint.Plane && MathF.Abs(Vector3.Dot(axis, backward)) > MathF.Cos(MathHelper.ToRadians(5)))
        {
            var depth = Vector3.Dot(free, _camera.Up) * 2;
            return axis * (-depth * MathF.Abs(depth));
        }

        var center = Pivot;
        if (!Constraint.Plane)
        {
            var distance = MathF.Abs(Vector3.Dot(center - _camera.Position, backward));
            if (distance < 1)
                center -= backward * (1 - distance);
        }
        Vector3 ViewDirection(Vector3 point) => _camera.Projection.M44 == 0 &&
            Vector3.DistanceSquared(point, _camera.Position) > 1e-8f
                ? Vector3.Normalize(_camera.Position - point) : backward;

        var centerDirection = ViewDirection(center);
        var normal = Constraint.Plane ? axis : centerDirection - axis * Vector3.Dot(centerDirection, axis);
        var along = axis * Vector3.Dot(free, axis);
        var fallback = Constraint.Plane ? free - along : along;
        if (normal.LengthSquared() < 1e-6f ||
            (Constraint.Plane && MathF.Abs(Vector3.Dot(axis, centerDirection)) < 0.001f))
            return fallback;

        normal.Normalize();
        var direction = ViewDirection(center + free);
        var denominator = Vector3.Dot(normal, direction);
        if (MathF.Abs(denominator) < 1e-6f)
            return fallback;
        var constrained = free - direction * (Vector3.Dot(free, normal) / denominator);
        return Constraint.Plane ? constrained : axis * Vector3.Dot(constrained, axis);
    }

    private Vector2 ProjectPivot(Vector3 pivot, Vector2 fallback)
    {
        var clip = Vector4.Transform(new Vector4(pivot, 1), _viewProjection);
        return clip.W > 1e-6f ? new((clip.X / clip.W + 1) * _size.X / 2,
            (1 - clip.Y / clip.W) * _size.Y / 2) : fallback;
    }

    internal static Vector3 AxisDirection(GizmoAxis axis, Matrix orientation) => axis switch
    {
        GizmoAxis.X => orientation.Right,
        GizmoAxis.Y => orientation.Up,
        GizmoAxis.Z => orientation.Backward,
        _ => Vector3.Zero
    };

    private static float Snap(float value, float step) => MathF.Round(value / step) * step;
    private static Vector3 Snap(Vector3 value, float step) =>
        new(Snap(value.X, step), Snap(value.Y, step), Snap(value.Z, step));
}
