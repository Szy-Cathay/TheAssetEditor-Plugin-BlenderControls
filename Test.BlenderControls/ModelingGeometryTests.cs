using Editors.BlenderControls.Modeling;
using Editors.KitbasherEditor.Interactions;
using GameWorld.Core.Components.Gizmo;
using GameWorld.Core.Components.Rendering;
using GameWorld.Core.Components.Selection;
using GameWorld.Core.WpfWindow.Input;
using Microsoft.Xna.Framework;

namespace Test.BlenderControls;

public class ModelingGeometryTests
{
    private static readonly MeshEdge AB = new(0, 1);
    private static readonly MeshEdge AC = new(0, 2);
    private static readonly MeshEdge BC = new(1, 2);
    private static readonly MeshEdge BD = new(1, 3);
    private static readonly MeshEdge CD = new(2, 3);
    private static readonly MeshEdge AE = new(0, 4);
    private static readonly MeshEdge AF = new(0, 5);
    private static readonly MeshEdge EF = new(4, 5);

    [Test]
    public void ConvertsOnlyCompleteEdgesAndFacesAndKeepsTriangleBoundaryEdges()
    {
        var topology = Topology();
        var points = new KitbashSelectionDraft(GeometrySelectionMode.Vertex, Indices: [0, 1, 2]);
        var edges = topology.Convert(points, GeometrySelectionMode.Edge);
        Assert.That(edges.Edges, Is.EquivalentTo(new[] { AB, AC, BC }));
        Assert.That(topology.Convert(edges, GeometrySelectionMode.Vertex).Indices, Is.EquivalentTo(new[] { 0, 1, 2 }));
        Assert.That(topology.Convert(edges, GeometrySelectionMode.Face).Indices, Is.EqualTo(new[] { 0 }));
        var twoTriangles = new KitbashSelectionDraft(GeometrySelectionMode.Face, Indices: [0, 3]);
        Assert.That(topology.Convert(twoTriangles, GeometrySelectionMode.Edge).Edges,
            Is.EquivalentTo(new[] { AB, AC, BC, BD, CD }));
        Assert.That(topology.Convert(edges with { Edges = [AB, AC] }, GeometrySelectionMode.Face).Indices, Is.Empty);
    }

    [Test]
    public void LinkedFacesCrossEdgesWhileLinkedVerticesAndEdgesCrossASharedVertex()
    {
        var topology = Topology();
        Assert.That(topology.Linked(new(GeometrySelectionMode.Face, Indices: [0])).Indices,
            Is.EquivalentTo(new[] { 0, 3 }));
        Assert.That(topology.Linked(new(GeometrySelectionMode.Vertex, Indices: [0])).Indices,
            Is.EquivalentTo(Enumerable.Range(0, 6)));
        Assert.That(topology.Linked(new(GeometrySelectionMode.Edge, Edges: [AB])).Edges,
            Is.EquivalentTo(new[] { AB, AC, BC, BD, CD, AE, AF, EF }));
        Assert.That(topology.Bulk(new(GeometrySelectionMode.Vertex, Indices: [0]), invert: true).Indices,
            Is.EqualTo(Enumerable.Range(1, 6)));
        Assert.That(topology.Bulk(new(GeometrySelectionMode.Face), invert: false).Indices,
            Is.EqualTo(new[] { 0, 3, 6 }));
    }

    [Test]
    public void SweptCircleCoversTheGapAndPreservesXRay()
    {
        var query = BlenderSelection.CircleSweep(new Vector2(100, 0), Vector2.Zero, 20, true);
        Assert.That(query.Shape, Is.EqualTo(KitbashSelectionShape.Lasso));
        Assert.That(query.XRay, Is.True);
        Assert.That(query.Polygon!.Min(p => p.X), Is.EqualTo(-20).Within(0.01));
        Assert.That(query.Polygon!.Max(p => p.X), Is.EqualTo(120).Within(0.01));
        Assert.That(query.Polygon!.Max(p => p.Y), Is.EqualTo(20).Within(0.01));
        Assert.That(BlenderSelection.ChangeRadius(25, 1), Is.EqualTo(29));
        Assert.That(BlenderSelection.ChangeRadius(1, -1), Is.EqualTo(1));
    }

    [Test]
    public void AxisCycleStartsInChosenSpaceAndShiftPlaneUsesTwoFields()
    {
        var transform = Transform(TransformKind.Move, TransformSpace.Local);
        transform.CycleAxis(GizmoAxis.X, plane: false);
        Assert.That(transform.Space, Is.EqualTo(TransformSpace.Local));
        Assert.That(transform.Numeric.FieldCount, Is.EqualTo(1));
        transform.CycleAxis(GizmoAxis.X, plane: false);
        Assert.That(transform.Space, Is.EqualTo(TransformSpace.World));
        transform.CycleAxis(GizmoAxis.X, plane: false);
        Assert.That(transform.Constraint, Is.EqualTo(TransformConstraint.Free));
        Assert.That(transform.Numeric.FieldCount, Is.EqualTo(3));
        transform.CycleAxis(GizmoAxis.X, plane: true);
        Assert.That(transform.Numeric.FieldCount, Is.EqualTo(2));
        transform.Numeric.InsertText("2");
        Assert.That(transform.TryGetDelta(ViewportModifiers.None, out var delta), Is.True);
        Assert.That(delta.Translation, Is.EqualTo(new Vector3(0, 2, 2)));
    }

    [Test]
    public void RotateForcesAxisAndTrackballUsesTwoNumericAngles()
    {
        var transform = Transform(TransformKind.Rotate);
        transform.CycleAxis(GizmoAxis.Z, plane: true);
        Assert.That(transform.Constraint, Is.EqualTo(new TransformConstraint(GizmoAxis.Z)));
        transform.Numeric.InsertText("90");
        Assert.That(transform.TryGetDelta(ViewportModifiers.None, out var delta), Is.True);
        Assert.That(Vector3.Distance(Vector3.Transform(Vector3.UnitX, delta.Rotation), Vector3.UnitY), Is.LessThan(0.00001));

        transform.ToggleTrackball(new Vector2(60, 50));
        transform.CycleAxis(GizmoAxis.X, plane: false);
        Assert.That(transform.Constraint, Is.EqualTo(TransformConstraint.Free));
        Assert.That(transform.Numeric.FieldCount, Is.EqualTo(2));
        transform.Numeric.InsertText("90");
        Assert.That(transform.TryGetDelta(ViewportModifiers.None, out delta), Is.True);
        Assert.That(Vector3.Distance(Vector3.Transform(Vector3.UnitY, delta.Rotation), Vector3.UnitZ), Is.LessThan(0.00001));
    }

    [TestCase(false, ViewportModifiers.None, 0.66f)]
    [TestCase(false, ViewportModifiers.Control, 1f)]
    [TestCase(true, ViewportModifiers.Shift, 0.066f)]
    [TestCase(true, ViewportModifiers.Shift | ViewportModifiers.Control, 0.1f)]
    public void MoveUsesWrappedMotionAndPrecisionBeforeSnapping(bool fine, ViewportModifiers modifiers, float expected)
    {
        var transform = Transform(TransformKind.Move);
        transform.MovePointer(new Vector2(2, 50), new Vector2(33, 0), fine);
        Assert.That(transform.TryGetDelta(modifiers, out var delta), Is.True);
        Assert.That(delta.Translation.X, Is.EqualTo(expected).Within(0.00001));
    }

    [TestCase(false, ViewportModifiers.None, 1.34f)]
    [TestCase(false, ViewportModifiers.Control, 1.3f)]
    [TestCase(true, ViewportModifiers.Shift, 1.034f)]
    [TestCase(true, ViewportModifiers.Shift | ViewportModifiers.Control, 1.03f)]
    public void ScaleUsesPivotRadiusAndFineSnap(bool fine, ViewportModifiers modifiers, float expected)
    {
        var transform = Transform(TransformKind.Scale);
        transform.MovePointer(new Vector2(63.4f, 50), new Vector2(3.4f, 0), fine);
        Assert.That(transform.TryGetDelta(modifiers, out var delta), Is.True);
        Assert.That(delta.Scale.X, Is.EqualTo(expected).Within(0.00001));
        Assert.That(delta.Scale.Y, Is.EqualTo(delta.Scale.X));
        Assert.That(delta.Scale.Z, Is.EqualTo(delta.Scale.X));
    }

    [TestCase(false, false, ViewportModifiers.Control, 25)]
    [TestCase(false, true, ViewportModifiers.Shift, 0.8)]
    [TestCase(false, true, ViewportModifiers.Control | ViewportModifiers.Shift, 1)]
    [TestCase(true, false, ViewportModifiers.Control, 25)]
    [TestCase(true, true, ViewportModifiers.Shift, 0.8)]
    [TestCase(true, true, ViewportModifiers.Control | ViewportModifiers.Shift, 1)]
    public void RotationUsesThirtyfoldPrecisionAndAngularSnap(bool trackball, bool fine, ViewportModifiers modifiers, double expected)
    {
        var transform = Transform(TransformKind.Rotate);
        var angle = MathHelper.ToRadians(24);
        if (trackball)
        {
            transform.ToggleTrackball(new Vector2(60, 50));
            transform.MovePointer(new Vector2(60, 50 + angle / 0.01f), Vector2.Zero, fine);
        }
        else
        {
            transform.MovePointer(new Vector2(50 + MathF.Cos(angle) * 10, 50 + MathF.Sin(angle) * 10), Vector2.Zero, fine);
        }

        Assert.That(transform.TryGetDelta(modifiers, out var delta), Is.True);
        var part = trackball ? delta.Rotation.X : delta.Rotation.Z;
        Assert.That(MathHelper.ToDegrees(2 * MathF.Asin(MathF.Abs(part))), Is.EqualTo(expected).Within(0.01));
    }

    [Test]
    public void WorldTrsRepresentsAlignedLocalScaleAndRejectsAChangeOfBasisWithShear()
    {
        var aligned = Transform(TransformKind.Scale, TransformSpace.Local, Matrix.CreateRotationZ(MathHelper.PiOver2));
        aligned.CycleAxis(GizmoAxis.X, plane: false);
        aligned.Numeric.InsertText("2");
        Assert.That(aligned.TryGetDelta(ViewportModifiers.None, out var delta), Is.True);
        Assert.That(Vector3.Distance(delta.Scale, new Vector3(1, 2, 1)), Is.LessThan(0.00001));

        var rotated = Transform(TransformKind.Scale, TransformSpace.Local, Matrix.CreateRotationZ(MathHelper.PiOver4));
        rotated.CycleAxis(GizmoAxis.X, plane: false);
        rotated.Numeric.InsertText("2");
        Assert.That(rotated.TryGetDelta(ViewportModifiers.None, out _), Is.False);
        Assert.That(rotated.ErrorKey, Is.EqualTo("LocalScaleUnavailable"));
    }

    private static BlenderTransform Transform(TransformKind kind, TransformSpace basis = TransformSpace.World, Matrix? local = null) =>
        new(kind, new Vector2(60, 50), Vector3.Zero, local ?? Matrix.Identity, basis,
            new ViewportCameraFrame(new Vector3(0, 0, 10), Vector3.Forward, Vector3.Right, Vector3.Up,
                Matrix.Identity, Matrix.Identity), new Vector2(100), TransformConstraint.Free);

    private static SelectionTopology Topology() =>
        new(7, [0, 1, 2, 1, 2, 3, 0, 4, 5], [AB, AC, BC, BD, CD, AE, AF, EF]);
}
