using Editors.KitbasherEditor.Interactions;
using GameWorld.Core.Components.Selection;
using GameWorld.Core.WpfWindow.Input;
using Microsoft.Xna.Framework;

namespace Editors.BlenderControls.Modeling;

internal static class BlenderSelection
{
    public static bool IsEdit(GeometrySelectionMode mode) =>
        mode is GeometrySelectionMode.Vertex or GeometrySelectionMode.Edge or GeometrySelectionMode.Face;

    public static KitbashSelectionDraft Clear(KitbashSelectionDraft selection) => selection with
    {
        Meshes = selection.Mode == GeometrySelectionMode.Object ? [] : selection.Meshes,
        Indices = [],
        Edges = [],
        ActiveEdge = null
    };

    public static bool IsEmpty(KitbashSelectionDraft selection) => selection.Mode switch
    {
        GeometrySelectionMode.Object => (selection.Meshes?.Count ?? 0) == 0,
        GeometrySelectionMode.Edge => (selection.Edges?.Count ?? 0) == 0,
        _ => (selection.Indices?.Count ?? 0) == 0
    };

    public static bool Same(KitbashSelectionDraft a, KitbashSelectionDraft b) =>
        a.Mode == b.Mode && a.ActiveEdge == b.ActiveEdge &&
        (a.Meshes ?? []).ToHashSet().SetEquals(b.Meshes ?? []) &&
        (a.Indices ?? []).ToHashSet().SetEquals(b.Indices ?? []) &&
        (a.Edges ?? []).ToHashSet().SetEquals(b.Edges ?? []);

    public static KitbashSelectionDraft Merge(KitbashSelectionDraft current, KitbashSelectionDraft hits,
        bool add, bool remove, bool toggle = false)
    {
        if (!add && !remove)
            return hits;

        if (current.Mode == GeometrySelectionMode.Object)
            return hits with { Meshes = Combine(current.Meshes, hits.Meshes, remove, toggle) };
        if (current.Mode != GeometrySelectionMode.Edge)
            return hits with { Indices = Combine(current.Indices, hits.Indices, remove, toggle) };

        var edges = Combine(current.Edges, hits.Edges, remove, toggle);
        var active = !remove && hits.ActiveEdge is { } hit && edges.Contains(hit) ? hit : current.ActiveEdge;
        return hits with { Edges = edges, ActiveEdge = active is { } edge && edges.Contains(edge) ? edge : null };
    }

    private static T[] Combine<T>(IReadOnlyList<T>? current, IReadOnlyList<T>? hits, bool remove, bool toggle)
    {
        var set = (current ?? []).ToHashSet();
        if (remove)
            set.ExceptWith(hits ?? []);
        else if (toggle)
            set.SymmetricExceptWith(hits ?? []);
        else
            set.UnionWith(hits ?? []);
        return set.ToArray();
    }

    public static float ChangeRadius(float radius, int direction) =>
        Math.Clamp(radius + direction * (2 + MathF.Floor(radius / 10)), 1, 100000);

    public static KitbashSelectionQuery CircleSweep(Vector2 current, Vector2? previous, float radius, bool xray)
    {
        if (previous is not { } start || Vector2.DistanceSquared(start, current) < 0.01f)
            return new(KitbashSelectionShape.Circle, current, Radius: radius, XRay: xray);

        var direction = current - start;
        var heading = MathF.Atan2(direction.Y, direction.X);
        const int divisions = 16;
        var capsule = new Vector2[(divisions + 1) * 2];
        for (var i = 0; i <= divisions; i++)
        {
            var angle = heading - MathF.PI / 2 + MathF.PI * i / divisions;
            var radial = new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * radius;
            capsule[i] = current + radial;
            capsule[divisions + 1 + i] = start - radial;
        }
        return new(KitbashSelectionShape.Lasso, current, Polygon: capsule, XRay: xray);
    }
}

internal sealed class SelectionTopology(int vertexCount, IReadOnlyList<ushort> indices, IReadOnlyList<MeshEdge> edges)
{
    public SelectionTopology(KitbashMeshPose pose) : this(pose.WorldVertices.Count, pose.Indices, pose.Edges) { }

    private IEnumerable<int> Faces => Enumerable.Range(0, indices.Count / 3).Select(face => face * 3)
        .Where(offset => indices[offset] < vertexCount && indices[offset + 1] < vertexCount && indices[offset + 2] < vertexCount);

    private int[] VerticesAt(int offset) => [indices[offset], indices[offset + 1], indices[offset + 2]];

    private static int[] Endpoints(MeshEdge edge) => [edge.MinVertexIndex, edge.MaxVertexIndex];

    private MeshEdge[] EdgesAt(int offset)
    {
        var a = indices[offset];
        var b = indices[offset + 1];
        var c = indices[offset + 2];
        return [new(a, b), new(b, c), new(c, a)];
    }

    public IEnumerable<int> SelectedVertices(KitbashSelectionDraft selection) => selection.Mode switch
    {
        GeometrySelectionMode.Object => Enumerable.Range(0, vertexCount),
        GeometrySelectionMode.Vertex => selection.Indices ?? [],
        GeometrySelectionMode.Edge => (selection.Edges ?? []).SelectMany(Endpoints).Distinct(),
        GeometrySelectionMode.Face => (selection.Indices ?? []).Where(offset => offset >= 0 && offset % 3 == 0 &&
            offset + 2 < indices.Count).SelectMany(VerticesAt).Distinct(),
        _ => []
    };

    public KitbashSelectionDraft Convert(KitbashSelectionDraft selection, GeometrySelectionMode target)
    {
        var empty = BlenderSelection.Clear(selection with { Mode = target });
        if (!BlenderSelection.IsEdit(selection.Mode))
            return empty;
        var vertices = SelectedVertices(selection).ToHashSet();
        var selectedEdges = (selection.Edges ?? []).ToHashSet();
        var selectedFaces = (selection.Indices ?? []).ToHashSet();
        return target switch
        {
            GeometrySelectionMode.Vertex => empty with { Indices = vertices.Order().ToArray() },
            GeometrySelectionMode.Edge when selection.Mode == GeometrySelectionMode.Face => WithEdges(empty,
                Faces.Where(selectedFaces.Contains).SelectMany(EdgesAt).Where(edge => edge.MinVertexIndex != edge.MaxVertexIndex).Distinct()),
            GeometrySelectionMode.Edge => WithEdges(empty, edges.Where(edge => Endpoints(edge).All(vertices.Contains))),
            GeometrySelectionMode.Face when selection.Mode == GeometrySelectionMode.Edge => empty with
            {
                Indices = Faces.Where(offset => EdgesAt(offset).All(selectedEdges.Contains)).ToArray()
            },
            GeometrySelectionMode.Face => empty with { Indices = Faces.Where(offset => VerticesAt(offset).All(vertices.Contains)).ToArray() },
            _ => empty
        };
    }

    public KitbashSelectionDraft Bulk(KitbashSelectionDraft current, bool invert) => current.Mode switch
    {
        GeometrySelectionMode.Edge => WithEdges(current, invert ? edges.Except(current.Edges ?? []) : edges),
        GeometrySelectionMode.Vertex => current with
        {
            Indices = Filter(Enumerable.Range(0, vertexCount), current.Indices, invert)
        },
        GeometrySelectionMode.Face => current with { Indices = Filter(Faces, current.Indices, invert) },
        _ => current
    };

    private static int[] Filter(IEnumerable<int> all, IReadOnlyList<int>? selected, bool invert) =>
        (invert ? all.Except(selected ?? []) : all).ToArray();

    public KitbashSelectionDraft Linked(KitbashSelectionDraft current)
    {
        if (BlenderSelection.IsEmpty(current))
            return current;
        return current.Mode switch
        {
            GeometrySelectionMode.Vertex => current with
            {
                Indices = Traverse(current.Indices ?? [],
                    edges.SelectMany(edge => new[] { (edge.MinVertexIndex, edge), (edge.MaxVertexIndex, edge) }))
            },
            GeometrySelectionMode.Edge => WithEdges(current, Traverse(current.Edges ?? [],
                edges.SelectMany(edge => Endpoints(edge).Select(vertex => (edge, vertex))))),
            GeometrySelectionMode.Face => current with
            {
                Indices = Traverse(current.Indices ?? [], Faces.SelectMany(face => EdgesAt(face).Select(edge => (face, edge))))
            },
            _ => current
        };
    }

    // Visit each topology junction at most once, even on a non-manifold mesh.
    private static T[] Traverse<T, TJunction>(IEnumerable<T> seeds, IEnumerable<(T Item, TJunction Junction)> links)
    {
        var map = links.ToArray();
        var junctions = map.ToLookup(link => link.Item, link => link.Junction);
        var incident = map.ToLookup(link => link.Junction, link => link.Item);
        var visited = seeds.ToHashSet();
        var seenJunctions = new HashSet<TJunction>();
        var pending = new Queue<T>(visited);
        while (pending.TryDequeue(out var item))
        {
            foreach (var junction in junctions[item])
            {
                if (!seenJunctions.Add(junction))
                    continue;
                foreach (var next in incident[junction])
                    if (visited.Add(next))
                        pending.Enqueue(next);
            }
        }
        return visited.ToArray();
    }

    private static KitbashSelectionDraft WithEdges(KitbashSelectionDraft draft, IEnumerable<MeshEdge> values)
    {
        var edges = values.ToArray();
        return draft with { Edges = edges, ActiveEdge = draft.ActiveEdge is { } edge && edges.Contains(edge) ? edge : null };
    }
}

internal sealed class CircleStroke(KitbashSelectionDraft baseline, Vector2 origin, ViewportModifiers modifiers)
{
    private bool _canClear = (modifiers & (ViewportModifiers.Shift | ViewportModifiers.Control)) == 0;
    public KitbashSelectionDraft Baseline { get; } = baseline;
    public KitbashSelectionDraft Preview { get; private set; } = baseline;
    public Vector2? LastPaint { get; private set; }
    public bool LastRemove { get; private set; }

    public void Observe(Vector2 position, ViewportModifiers modifiers)
    {
        _canClear &= Vector2.DistanceSquared(origin, position) <= 16 &&
            (modifiers & (ViewportModifiers.Shift | ViewportModifiers.Control)) == 0;
    }

    public KitbashSelectionDraft Merge(KitbashSelectionDraft hits, bool remove)
    {
        _canClear &= BlenderSelection.IsEmpty(hits);
        return BlenderSelection.Merge(Preview, hits, add: !remove, remove);
    }

    public void Accept(KitbashSelectionDraft preview, Vector2 point, bool remove)
    {
        Preview = preview;
        LastPaint = point;
        LastRemove = remove;
    }

    public KitbashSelectionDraft Finish(bool released) =>
        released && _canClear && LastPaint.HasValue ? BlenderSelection.Clear(Preview) : Preview;
}
