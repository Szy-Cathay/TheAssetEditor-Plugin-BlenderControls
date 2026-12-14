using System.Reflection;
using Editors.KitbasherEditor.Commands;
using Editors.KitbasherEditor.Interactions;
using GameWorld.Core.Components.Selection;
using GameWorld.Core.Rendering;
using GameWorld.Core.Rendering.Geometry;
using GameWorld.Core.SceneNodes;
using GameWorld.Core.WpfWindow.Input;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Shared.Core.DependencyInjection;
using Shared.Core.ErrorHandling;
using Shared.Core.Events;
using Shared.Core.Settings;
using Shared.GameFormats.RigidModel.MaterialHeaders;

namespace Test.BlenderControls;

public partial class KitbashInteractionTests
{
    [TestCase(Keys.G, "3")]
    [TestCase(Keys.R, "45")]
    [TestCase(Keys.S, "2")]
    public void HostHistoryInterleavesTransformAndNativeGrouping(Keys key, string value)
    {
        var events = new HistoryEvents();
        var history = new CommandManager(events, new ScopedLogger(new ScopeToken()), null!);
        var selection = new SelectionManager(events, null!, null!, null!, null!, new ApplicationSettingsService());
        var root = new GroupNode();
        var mesh = root.AddObject(new Rmv2MeshNode(new MeshObject(new HeadlessGeometry(), "")
        {
            VertexArray = [Vertex(0, 0), Vertex(1, 0), Vertex(0, 1)],
            IndexArray = [0, 1, 2]
        }, new WeightedMaterial(), null!, null!));
        var objects = new ObjectSelectionState();
        objects.ModifySelection([mesh], onlyRemove: false);
        selection.SetState(objects);
        var viewport = new HistoryViewport(mesh, selection, history);
        using var interaction = Create(viewport);
        var original = mesh.Geometry.VertexArray.ToArray();

        void Preview()
        {
            var before = mesh.Geometry.VertexArray.ToArray();
            Assert.That(Key(interaction, key), Is.True);
            Assert.That(Text(interaction, value), Is.True);
            Frame(interaction, viewport);
            Assert.That(mesh.Geometry.VertexArray, Is.Not.EqualTo(before));
        }
        void Undo() => Assert.That(Key(interaction, Keys.Z, ViewportModifiers.Control), Is.True);
        void Redo() => Assert.That(Key(interaction, Keys.Z, ViewportModifiers.Control | ViewportModifiers.Shift), Is.True);

        Preview();
        Assert.That(history.CanUndo(), Is.False);
        Key(interaction, Keys.Enter);
        Frame(interaction, viewport);
        var committed = mesh.Geometry.VertexArray.ToArray();
        Assert.That(events.Changes, Is.EqualTo(new[] { true }));

        var group = new GroupObjectsCommand(selection);
        group.Configure(root, [mesh]);
        history.ExecuteCommand(group);
        Assert.That(mesh.Parent, Is.Not.SameAs(root));
        Preview();
        Undo();
        Redo();
        Assert.That(mesh.Parent, Is.Not.SameAs(root));
        Key(interaction, Keys.Escape);
        Assert.That(mesh.Geometry.VertexArray, Is.EqualTo(committed));
        Assert.That(events.Changes, Has.Count.EqualTo(2));
        Assert.That(events.Undos, Is.Empty);

        Undo();
        Assert.That(mesh.Parent, Is.SameAs(root));
        Assert.That(history.CanRedo, Is.False, "Native grouping is an undo-only command.");
        Undo();
        Assert.That(mesh.Geometry.VertexArray, Is.EqualTo(original));
        Assert.That(history.CanUndo(), Is.False);
        Assert.That(events.Undos, Is.EqualTo(new[] { true, true }));

        Preview();
        interaction.OnInterrupted(KitbashInterruption.Disabled);
        Assert.That(viewport.LeaseDisposed, Is.True);
        Assert.That(mesh.Geometry.VertexArray, Is.EqualTo(original));
        Assert.That(history.CanRedo, Is.True, "Cancelling a preview must preserve redo.");
        Redo();
        Assert.That(mesh.Geometry.VertexArray, Is.EqualTo(committed));
        Assert.That(events.Changes, Is.EqualTo(new[] { true, true, true }));
    }

    private static VertexPositionNormalTextureCustom Vertex(float x, float y) => new()
    {
        Position = new Vector4(x, y, 0, 1), Normal = Vector3.UnitZ, Tangent = Vector3.UnitX, BiNormal = Vector3.UnitY
    };

    // Use AE's internal session factory so the actual geometry, replay commands and mutation flags are exercised.
    private sealed class HistoryViewport(Rmv2MeshNode mesh, SelectionManager selection, CommandManager history) : Viewport(mesh)
    {
        private static readonly MethodInfo Begin = typeof(IKitbashTransformSession).Assembly
            .GetType("Editors.KitbasherEditor.Interactions.KitbashTransformSession", throwOnError: true)!
            .GetMethod("Begin", BindingFlags.Static | BindingFlags.NonPublic)!;

        public override bool TryBeginTransform(in KitbashTransformRequest request, out IKitbashTransformSession? session)
        {
            Func<Rmv2MeshNode, bool> attached = node => node.Parent != null;
            session = (IKitbashTransformSession?)Begin.Invoke(null,
                [history, attached, (Action)(() => { }), selection.GetState(), request]);
            return session != null;
        }

        public override bool TryUndo() => history.TryUndo();
        public override bool TryRedo() => history.TryRedo();
    }

    private sealed class HistoryEvents : IEventHub
    {
        public List<bool> Changes { get; } = [];
        public List<bool> Undos { get; } = [];

        public void Publish<T>(T e)
        {
            if (e is CommandStackChangedEvent change) Changes.Add(change.IsMutation);
            if (e is CommandStackUndoEvent undo) Undos.Add(undo.IsMutation);
        }

        public void Register<T>(object owner, Action<T> action) { }
        public void UnRegister(object owner) { }
        public void PublishGlobalEvent<T>(T e) { }
    }

    private sealed class HeadlessGeometry : IGraphicsCardGeometry
    {
        public IndexBuffer? IndexBuffer => null;
        public VertexBuffer? VertexBuffer => null;
        public void RebuildIndexBuffer(ushort[] indexList) { }
        public void RebuildVertexBuffer(VertexPositionNormalTextureCustom[] vertices, VertexDeclaration declaration) { }
        public IGraphicsCardGeometry Clone() => new HeadlessGeometry();
        public void DeleteResources() { }
    }
}
