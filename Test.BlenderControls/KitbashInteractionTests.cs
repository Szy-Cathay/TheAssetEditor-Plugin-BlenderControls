using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Windows.Controls;
using Editors.BlenderControls.Modeling;
using Editors.KitbasherEditor.Interactions;
using GameWorld.Core.Components.Gizmo;
using GameWorld.Core.Components.Rendering;
using GameWorld.Core.Components.Selection;
using GameWorld.Core.SceneNodes;
using GameWorld.Core.WpfWindow.Input;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Test.BlenderControls;

public partial class KitbashInteractionTests
{
    private static readonly Vector2 Origin = new(50, 50);

    [TestCase(Keys.G, ViewportPointerCaptureMode.ContinuousWrap)]
    [TestCase(Keys.R, ViewportPointerCaptureMode.UntilRelease)]
    [TestCase(Keys.S, ViewportPointerCaptureMode.ContinuousWrap)]
    public void HotkeyUsesEventPositionAndCommitsExactlyOnePreview(Keys key, ViewportPointerCaptureMode capture)
    {
        var viewport = new Viewport();
        using var interaction = Create(viewport);
        var origin = Origin + new Vector2(10, 0);
        Assert.That(Key(interaction, key, position: origin), Is.True);
        Assert.That(viewport.Capture, Is.EqualTo(capture));
        Frame(interaction, viewport, origin);
        Assert.That(viewport.Transform.Preview, Is.EqualTo(KitbashTransformDelta.Identity));
        Assert.That(Text(interaction, key == Keys.R ? "45" : "2"), Is.True);
        Frame(interaction, viewport);
        var preview = viewport.Transform.Preview;
        Assert.That(preview, Is.Not.EqualTo(KitbashTransformDelta.Identity));
        Assert.That(Key(interaction, Keys.Enter), Is.True);
        Frame(interaction, viewport);
        Assert.That(viewport.Transform.Preview, Is.EqualTo(preview));
        Assert.That(viewport.Transform.Commits, Is.EqualTo(1));
        Assert.That(viewport.LeaseDisposed, Is.True);
    }

    [Test]
    public void InvalidExpressionLeavesLastPreviewAndBlocksEnterAndClick()
    {
        var viewport = new Viewport();
        using var interaction = Create(viewport);
        Key(interaction, Keys.G);
        Text(interaction, "2");
        Frame(interaction, viewport);
        var preview = viewport.Transform.Preview;
        Key(interaction, Keys.A, ViewportModifiers.Control);
        Text(interaction, "sqrt(", paste: true);
        Key(interaction, Keys.Enter);
        Frame(interaction, viewport);
        Pointer(interaction, KitbashInputKind.PointerDown, MouseButton.Left, Origin);
        Frame(interaction, viewport);
        Assert.That(viewport.Transform.Preview, Is.EqualTo(preview));
        Assert.That(viewport.Transform.Commits, Is.Zero);
        Text(interaction, "9)");
        Pointer(interaction, KitbashInputKind.PointerDown, MouseButton.Left, Origin);
        Frame(interaction, viewport);
        Assert.That(viewport.Transform.Preview.Translation, Is.EqualTo(new Vector3(3, 0, 0)));
        Assert.That(viewport.Transform.Commits, Is.EqualTo(1));
    }

    [Test]
    public void HandleConfirmsOnReleaseAndReusesPreview()
    {
        var viewport = new Viewport();
        using var interaction = Create(viewport);
        Assert.That(interaction.TryBeginHandleDrag(new(GizmoAxis.Y, GizmoMode.Translate, Vector3.Zero, Origin,
            ViewportModifiers.None)), Is.True);
        Text(interaction, "12");
        Pointer(interaction, KitbashInputKind.PointerDown, MouseButton.Left, Origin);
        Frame(interaction, viewport);
        Assert.That(viewport.Transform.Commits, Is.Zero);
        Assert.That(viewport.Transform.Preview.Translation, Is.EqualTo(new Vector3(0, 12, 0)));
        Pointer(interaction, KitbashInputKind.PointerUp, MouseButton.Left, Origin);
        Frame(interaction, viewport);
        Assert.That(viewport.Transform.Commits, Is.EqualTo(1));
    }

    [Test]
    public void FirstHandleFrameIncludesMovementSinceTheButtonPress()
    {
        var viewport = new Viewport();
        using var interaction = Create(viewport, new BlenderViewportOptions { Pivot = PivotType.WorldOrigin });
        Assert.That(interaction.TryBeginHandleDrag(new(GizmoAxis.X, GizmoMode.Translate, Vector3.Zero, Origin,
            ViewportModifiers.None)), Is.True);
        Frame(interaction, viewport, Origin + new Vector2(25, 0));
        Assert.That(viewport.Transform.Preview.Translation.X, Is.EqualTo(0.5f).Within(0.0001));
    }

    [TestCase("Escape")]
    [TestCase("RightClick")]
    [TestCase("FocusLost")]
    [TestCase("CaptureLost")]
    [TestCase("SelectionChanged")]
    [TestCase("MeshRemoved")]
    [TestCase("Disabled")]
    public void CancelAndInterruptionRollbackAndReleaseCapture(string interruption)
    {
        var viewport = new Viewport();
        using var interaction = Create(viewport);
        Key(interaction, Keys.G);
        Text(interaction, "2");
        Frame(interaction, viewport);
        Assert.That(viewport.Transform.Preview.Translation.X, Is.EqualTo(2));
        switch (interruption)
        {
            case "Escape": Key(interaction, Keys.Escape); break;
            case "RightClick": Pointer(interaction, KitbashInputKind.PointerDown, MouseButton.Right, Origin); break;
            default: interaction.OnInterrupted(Enum.Parse<KitbashInterruption>(interruption)); break;
        }
        Assert.That(viewport.Transform.Preview, Is.EqualTo(KitbashTransformDelta.Identity));
        Assert.That(viewport.Transform.Commits, Is.Zero);
        Assert.That(viewport.LeaseDisposed, Is.True);
    }

    [Test]
    public void SecondRStartsTrackballAndAxesNoLongerChangeIt()
    {
        var viewport = new Viewport();
        using var interaction = Create(viewport);
        Key(interaction, Keys.R);
        Key(interaction, Keys.R);
        Key(interaction, Keys.Z);
        Text(interaction, "90");
        Key(interaction, Keys.Tab);
        Text(interaction, "0");
        Frame(interaction, viewport);
        Assert.That(Vector3.Distance(Vector3.Transform(Vector3.Up, viewport.Transform.Preview.Rotation),
            Vector3.Backward), Is.LessThan(0.00001));
    }

    [Test]
    public void SelectionModesPersistAndOnlyMainNumberKeysSwitchModes()
    {
        var viewport = new Viewport();
        using var interaction = Create(viewport);
        Assert.That(Key(interaction, Keys.D2), Is.False);
        Key(interaction, Keys.Tab);
        Assert.That(viewport.Current.Mode, Is.EqualTo(GeometrySelectionMode.Vertex));
        viewport.Current = viewport.Current with { Indices = [0, 1, 2] };
        Assert.That(Key(interaction, Keys.NumPad2), Is.False);
        Key(interaction, Keys.D2);
        Assert.That(viewport.Current.Mode, Is.EqualTo(GeometrySelectionMode.Edge));
        Assert.That(viewport.Current.Edges, Has.Count.EqualTo(3));
        Key(interaction, Keys.D3);
        Assert.That(viewport.Current.Indices, Is.EqualTo(new[] { 0 }));
        Key(interaction, Keys.Tab);
        Assert.That(viewport.Current.Mode, Is.EqualTo(GeometrySelectionMode.Object));
        Key(interaction, Keys.Tab);
        Assert.That(viewport.Current.Mode, Is.EqualTo(GeometrySelectionMode.Face));
    }

    [Test]
    public void BulkHotkeysAndUndoRedoRouteToSelectionTransactions()
    {
        var viewport = new Viewport();
        using var interaction = Create(viewport);
        Key(interaction, Keys.Tab);
        Key(interaction, Keys.A);
        Assert.That(viewport.Current.Indices, Has.Count.EqualTo(5));
        Key(interaction, Keys.A, ViewportModifiers.Alt);
        Assert.That(viewport.Current.Indices, Is.Empty);
        viewport.Current = viewport.Current with { Indices = [0] };
        Key(interaction, Keys.I, ViewportModifiers.Control);
        Assert.That(viewport.Current.Indices, Is.EquivalentTo(new[] { 1, 2, 3, 4 }));
        viewport.Current = viewport.Current with { Indices = [0] };
        Key(interaction, Keys.L, ViewportModifiers.Control);
        Assert.That(viewport.Current.Indices, Is.EquivalentTo(new[] { 0, 1, 2, 3 }));
        Key(interaction, Keys.Z, ViewportModifiers.Control);
        Key(interaction, Keys.Z, ViewportModifiers.Control | ViewportModifiers.Shift);
        Assert.That(viewport.Undos, Is.EqualTo(1));
        Assert.That(viewport.Redos, Is.EqualTo(1));
    }

    [TestCase(Keys.G, false)]
    [TestCase(Keys.R, false)]
    [TestCase(Keys.R, true)]
    [TestCase(Keys.S, false)]
    public void HistoryShortcutsLeaveTransformPreviewIntactUntilCommit(Keys key, bool trackball)
    {
        var viewport = new Viewport();
        using var interaction = Create(viewport);
        Key(interaction, key);
        if (trackball)
            Key(interaction, Keys.R);
        Text(interaction, "2");
        Frame(interaction, viewport);
        var preview = viewport.Transform.Preview;
        Assert.That(preview, Is.Not.EqualTo(KitbashTransformDelta.Identity));

        Assert.That(Key(interaction, Keys.Z, ViewportModifiers.Control), Is.True);
        Assert.That(Key(interaction, Keys.Z, ViewportModifiers.Control | ViewportModifiers.Shift), Is.True);
        Frame(interaction, viewport);
        Assert.That((viewport.Undos, viewport.Redos, viewport.Transform.Commits), Is.EqualTo((0, 0, 0)));
        Assert.That(viewport.LeaseDisposed, Is.False);
        Assert.That(viewport.Transform.Preview, Is.EqualTo(preview));

        Key(interaction, Keys.Enter);
        Frame(interaction, viewport);
        Assert.That(viewport.Transform.Commits, Is.EqualTo(1));
        AssertHistoryResumes(interaction, viewport);
    }

    [TestCase(false)]
    [TestCase(true)]
    public void HistoryShortcutsLeaveBoxAndCircleSelectionInOneTransaction(bool circle)
    {
        var viewport = new Viewport { HitIndices = [1] };
        using var interaction = Create(viewport);
        Key(interaction, Keys.Tab);
        if (circle)
            Key(interaction, Keys.W);
        Pointer(interaction, KitbashInputKind.PointerDown, MouseButton.Left, Origin);
        var end = Origin + new Vector2(20, 20);
        Frame(interaction, viewport, end);
        Assert.That(viewport.CaptureAttempts, Is.EqualTo(1));
        Assert.That(viewport.ActiveSelection != null, Is.EqualTo(circle));

        // Kitbash consumes unclaimed history keys while the selection holds the pointer.
        Key(interaction, Keys.Z, ViewportModifiers.Control);
        Key(interaction, Keys.Z, ViewportModifiers.Control | ViewportModifiers.Shift);
        Assert.That((viewport.Undos, viewport.Redos, viewport.SelectionCommits), Is.EqualTo((0, 0, 0)));
        Assert.That(viewport.LeaseDisposed, Is.False);

        Pointer(interaction, KitbashInputKind.PointerUp, MouseButton.Left, end);
        Assert.That(viewport.Current.Indices, Is.EqualTo(new[] { 1 }));
        Assert.That(viewport.SelectionCommits, Is.EqualTo(1));
        AssertHistoryResumes(interaction, viewport);
    }

    private static void AssertHistoryResumes(BlenderKitbashInteraction interaction, Viewport viewport)
    {
        Assert.That(viewport.LeaseDisposed, Is.True);
        Assert.That(Key(interaction, Keys.Z, ViewportModifiers.Control), Is.True);
        Assert.That(Key(interaction, Keys.Z, ViewportModifiers.Control | ViewportModifiers.Shift), Is.True);
        Assert.That((viewport.Undos, viewport.Redos), Is.EqualTo((1, 1)));
    }

    [TestCase(Keys.Q)]
    [TestCase(Keys.W)]
    [TestCase(Keys.E)]
    [TestCase(Keys.R)]
    public void ModelingClaimsNativeToolKeyOnInitialDown(Keys key)
    {
        using var interaction = Create(new Viewport());
        Assert.That(Key(interaction, key), Is.True);
    }

    [Test]
    public void BoxAndPointQueriesCarryXRayAndDifferentSelectionShapes()
    {
        var viewport = new Viewport();
        var options = new BlenderViewportOptions { XRay = true };
        using var interaction = Create(viewport, options);
        Key(interaction, Keys.Tab);
        Key(interaction, Keys.D2);
        Pointer(interaction, KitbashInputKind.PointerDown, MouseButton.Left, Origin);
        Pointer(interaction, KitbashInputKind.PointerUp, MouseButton.Left, Origin + new Vector2(20, 20));
        Assert.That(viewport.LastQuery.Shape, Is.EqualTo(KitbashSelectionShape.Box));
        Assert.That(viewport.LastQuery.XRay, Is.True);
        Pointer(interaction, KitbashInputKind.PointerDown, MouseButton.Left, Origin);
        Pointer(interaction, KitbashInputKind.PointerUp, MouseButton.Left, Origin);
        Assert.That(viewport.LastQuery.Shape, Is.EqualTo(KitbashSelectionShape.Point));
    }

    [Test]
    public void CirclePaintSweepsAndSubtractsInOneUndoEntry()
    {
        var viewport = new Viewport();
        var options = new BlenderViewportOptions();
        using var interaction = Create(viewport, options);
        Key(interaction, Keys.Tab);
        Key(interaction, Keys.W);
        Assert.That(options.Circle, Is.True);
        Key(interaction, Keys.Add);
        Assert.That(options.Radius, Is.EqualTo(29));
        viewport.HitIndices = [0];
        Pointer(interaction, KitbashInputKind.PointerDown, MouseButton.Left, Origin);
        Assert.That(viewport.Current.Indices, Is.EqualTo(new[] { 0 }));
        viewport.HitIndices = [2];
        Frame(interaction, viewport, Origin + new Vector2(100, 0));
        Assert.That(viewport.LastQuery.Shape, Is.EqualTo(KitbashSelectionShape.Lasso));
        viewport.HitIndices = [0];
        Pointer(interaction, KitbashInputKind.PointerUp, MouseButton.Left, Origin + new Vector2(120, 0), ViewportModifiers.Control);
        Assert.That(viewport.Current.Indices, Is.EqualTo(new[] { 2 }));
        Assert.That(viewport.SelectionCommits, Is.EqualTo(1));
        Assert.That(viewport.LeaseDisposed, Is.True);
    }

    [TestCase(0, true)]
    [TestCase(20, false)]
    public void BlankCircleClickClearsButAnEmptyDragKeepsTheSelection(float distance, bool clear)
    {
        var viewport = new Viewport();
        using var interaction = Create(viewport);
        Key(interaction, Keys.Tab);
        Key(interaction, Keys.W);
        viewport.Current = viewport.Current with { Indices = [0] };
        Pointer(interaction, KitbashInputKind.PointerDown, MouseButton.Left, Origin);
        Pointer(interaction, KitbashInputKind.PointerUp, MouseButton.Left, Origin + new Vector2(distance, 0));
        Assert.That(viewport.Current.Indices, Has.Count.EqualTo(clear ? 0 : 1));
        Assert.That(viewport.SelectionCommits, Is.EqualTo(clear ? 1 : 0));
    }

    [TestCase("Escape")]
    [TestCase("RightClick")]
    [TestCase("FocusLost")]
    [TestCase("CaptureLost")]
    [TestCase("ViewportHidden")]
    public void CircleSettlesPaintWhenInterrupted(string interruption)
    {
        var viewport = new Viewport();
        var deferred = new Queue<Action>();
        using var interaction = Create(viewport, defer: deferred.Enqueue);
        Key(interaction, Keys.Tab);
        Key(interaction, Keys.W);
        viewport.HitIndices = [1];
        Pointer(interaction, KitbashInputKind.PointerDown, MouseButton.Left, Origin);
        switch (interruption)
        {
            case "Escape": Key(interaction, Keys.Escape); break;
            case "RightClick": Pointer(interaction, KitbashInputKind.PointerDown, MouseButton.Right, Origin); break;
            default:
                viewport.ActiveSelection?.Cancel(); // PR 2 cleans up before the interruption callback.
                interaction.OnInterrupted(Enum.Parse<KitbashInterruption>(interruption));
                Assert.That(deferred, Has.Count.EqualTo(1));
                deferred.Dequeue()();
                break;
        }
        Assert.That(viewport.Current.Indices, Is.EqualTo(new[] { 1 }));
        Assert.That(viewport.SelectionCommits, Is.EqualTo(1));
    }

    [Test]
    public void InterruptedCircleDoesNotReplaceANewerSelection()
    {
        var viewport = new Viewport();
        var deferred = new Queue<Action>();
        using var interaction = Create(viewport, defer: deferred.Enqueue);
        Key(interaction, Keys.Tab);
        Key(interaction, Keys.W);
        viewport.HitIndices = [1];
        Pointer(interaction, KitbashInputKind.PointerDown, MouseButton.Left, Origin);
        viewport.ActiveSelection?.Cancel();
        interaction.OnInterrupted(KitbashInterruption.FocusLost);
        viewport.Current = viewport.Current with { Indices = [2] };
        deferred.Dequeue()();
        Assert.That(viewport.Current.Indices, Is.EqualTo(new[] { 2 }));
        Assert.That(viewport.SelectionCommits, Is.Zero);
    }

    [TestCase(Keys.G, false, "Kitbash Move")]
    [TestCase(Keys.R, false, "Kitbash Rotate")]
    [TestCase(Keys.R, true, "Kitbash Rotate")]
    [TestCase(Keys.S, false, "Kitbash Scale")]
    public void TransformHistoryHintIsAsciiInAChineseSession(Keys key, bool trackball, string expected)
    {
        var viewport = new Viewport();
        using var interaction = Create(viewport, localize: value => value == "TransformStatus"
            ? "{0} · {1} · {2}" : "中文" + value);
        Key(interaction, key);
        if (trackball)
            Key(interaction, Keys.R);
        Text(interaction, "2");
        Key(interaction, Keys.Enter);
        Frame(interaction, viewport);
        Assert.That(viewport.Transform.Commits, Is.EqualTo(1));
        Assert.That(viewport.LastTransformRequest.HintText, Is.EqualTo(expected));
        Assert.That(viewport.LastTransformRequest.HintText.All(c => c is >= ' ' and <= '~'), Is.True);
    }

    [TestCase(Keys.G)]
    [TestCase(Keys.R)]
    [TestCase(Keys.S)]
    public void PointerDrivenTransformKeepsOnlyGraphicsAndNeverSetsWpfText(Keys key)
    {
        var viewport = new Viewport();
        using var interaction = Create(viewport);
        Key(interaction, key);
        Key(interaction, Keys.X);
        Frame(interaction, viewport, Origin + new Vector2(8, 15));
        var overlay = new KitbashOverlayBuilder();
        interaction.BuildOverlay(overlay);
        Assert.That(CountPrimitives(overlay, "ForegroundLines"), Is.GreaterThan(0));
        Assert.That(CountPrimitives(overlay, "ScreenText"), Is.Zero);
        Assert.That(viewport.StatusUpdates, Is.Empty);
    }

    [TestCase("Confirm")]
    [TestCase("Cancel")]
    [TestCase("Interruption")]
    [TestCase("Dispose")]
    public void ActiveExpressionUsesWpfStatusAndClearsOnExit(string exit)
    {
        var viewport = new Viewport();
        using var interaction = Create(viewport, localize: key => key switch
        {
            "TransformStatus" => "{0} · {1} · {2}",
            "Move" => "移动",
            "InvalidExpression" => "请补全表达式",
            _ => key
        });
        Key(interaction, Keys.G);
        Text(interaction, "=2*");
        Frame(interaction, viewport);
        Assert.That(viewport.StatusUpdates.Last(), Does.Contain("移动").And.Contain("2*").And.Contain("请补全表达式"));

        Text(interaction, "3");
        Frame(interaction, viewport);
        Assert.That(viewport.StatusUpdates.Last(), Does.Contain("2*3").And.Not.Contain("请补全表达式"));
        var overlay = new KitbashOverlayBuilder();
        interaction.BuildOverlay(overlay);
        Assert.That(CountPrimitives(overlay, "ScreenText"), Is.Zero);
        var statusWrites = viewport.StatusUpdates.Count;
        Frame(interaction, viewport);
        Assert.That(viewport.StatusUpdates, Has.Count.EqualTo(statusWrites));

        switch (exit)
        {
            case "Confirm":
                Key(interaction, Keys.Enter);
                Frame(interaction, viewport);
                break;
            case "Cancel": Key(interaction, Keys.Escape); break;
            case "Interruption": interaction.OnInterrupted(KitbashInterruption.FocusLost); break;
            default: interaction.Dispose(); break;
        }
        Assert.That(viewport.StatusUpdates.Last(), Is.Null);
    }

    [Test]
    public void LeavingNumericModeClearsStatusDuringTheSameTransform()
    {
        var viewport = new Viewport();
        using var interaction = Create(viewport);
        Key(interaction, Keys.G);
        Text(interaction, "=");
        Frame(interaction, viewport);
        Assert.That(viewport.StatusUpdates.Last(), Is.Not.Null);
        Key(interaction, Keys.Back);
        Frame(interaction, viewport);
        Assert.That(viewport.StatusUpdates.Last(), Is.Null);
        Assert.That(viewport.LeaseDisposed, Is.False);
    }

    [Test]
    public void PassiveCircleHoverDrawsWithoutFocusOrCaptureAndClearsWhenPointerLeaves()
    {
        var viewport = new Viewport();
        using var interaction = Create(viewport);
        Key(interaction, Keys.Tab);
        Key(interaction, Keys.W);
        interaction.OnInterrupted(KitbashInterruption.FocusLost);
        Frame(interaction, viewport, hasFocus: false, pointerAvailable: false, pointerOver: true);
        var overlay = new KitbashOverlayBuilder();
        interaction.BuildOverlay(overlay);
        Assert.That(CountPrimitives(overlay, "ScreenCircles"), Is.EqualTo(1));
        Assert.That(viewport.CaptureAttempts, Is.Zero);
        Assert.That(viewport.PickCount, Is.Zero);

        Frame(interaction, viewport, hasFocus: true, pointerAvailable: true, pointerOver: false);
        var leftViewport = new KitbashOverlayBuilder();
        interaction.BuildOverlay(leftViewport);
        Assert.That(CountPrimitives(leftViewport, "ScreenCircles"), Is.Zero);
    }

    [Test]
    public void HoverAloneDoesNotAdvanceAnActivePaintStrokeWithoutPointerAccess()
    {
        var viewport = new Viewport();
        using var interaction = Create(viewport);
        Key(interaction, Keys.Tab);
        Key(interaction, Keys.W);
        Pointer(interaction, KitbashInputKind.PointerDown, MouseButton.Left, Origin);
        Assert.That(viewport.PickCount, Is.EqualTo(1));
        Frame(interaction, viewport, Origin + Vector2.One * 12, pointerAvailable: false, pointerOver: true);
        Assert.That(viewport.PickCount, Is.EqualTo(1));
        Frame(interaction, viewport, Origin + Vector2.One * 12, pointerAvailable: true);
        Assert.That(viewport.PickCount, Is.EqualTo(2));
    }

    [TestCase("Box")]
    [TestCase("ObjectMode")]
    [TestCase("ExternalModeChange")]
    [TestCase("NativeToolSelected")]
    [TestCase("Disabled")]
    [TestCase("Dispose")]
    public void CircleSuppressesNativeHandlesUntilToolOrInteractionExits(string exit)
    {
        var viewport = new Viewport();
        var options = new BlenderViewportOptions();
        using var interaction = Create(viewport, options);
        Key(interaction, Keys.Tab);
        Key(interaction, Keys.W);
        Assert.That(viewport.IsNativeGizmoSuppressed, Is.True);
        Assert.That(interaction.TryBeginHandleDrag(new(GizmoAxis.X, GizmoMode.Translate, Vector3.Zero, Origin,
            ViewportModifiers.None)), Is.False);
        switch (exit)
        {
            case "Box": Key(interaction, Keys.W); break;
            case "ObjectMode": Key(interaction, Keys.Tab); break;
            case "ExternalModeChange":
                viewport.TrySetSelectionMode(GeometrySelectionMode.Object);
                interaction.BuildOverlay(new KitbashOverlayBuilder());
                break;
            case "Dispose": interaction.Dispose(); break;
            default: interaction.OnInterrupted(Enum.Parse<KitbashInterruption>(exit)); break;
        }
        Assert.That(options.Circle, Is.False);
        Assert.That(viewport.IsNativeGizmoSuppressed, Is.False);
    }

    [Test]
    [Apartment(ApartmentState.STA)]
    public void ToolbarControlsReturnFocusAndCircleDropdownSharesGizmoSuppression()
    {
        var viewport = new Viewport();
        var options = new BlenderViewportOptions();
        using var interaction = Create(viewport, options);
        Key(interaction, Keys.Tab);
        var widget = (BlenderViewportWidget)interaction.CreateViewportWidget();
        var tool = (ComboBox)widget.Children[3];
        tool.SelectedIndex = 1;
        Assert.That(viewport.IsNativeGizmoSuppressed, Is.True);
        Assert.That(viewport.FocusRequests, Is.Zero);

        var close = typeof(ComboBox).GetMethod("OnDropDownClosed", BindingFlags.Instance | BindingFlags.NonPublic)!;
        foreach (var index in new[] { 0, 1, 3 })
            close.Invoke(widget.Children[index], [EventArgs.Empty]);
        Assert.That(viewport.FocusRequests, Is.EqualTo(3));
        ((CheckBox)widget.Children[2]).IsChecked = true;
        Assert.That(options.XRay, Is.True);
        Assert.That(viewport.FocusRequests, Is.EqualTo(4));

        interaction.OnInterrupted(KitbashInterruption.NativeToolSelected);
        Assert.That(tool.SelectedIndex, Is.Zero);
        Assert.That(viewport.IsNativeGizmoSuppressed, Is.False);
    }

    [Test]
    [Apartment(ApartmentState.STA)]
    public void DetachingBeforeDispatcherRunsCannotStealFocusOrReplaySelection()
    {
        var viewport = new Viewport();
        var deferred = new Queue<Action>();
        var interaction = Create(viewport, defer: deferred.Enqueue);
        Key(interaction, Keys.Tab);
        var widget = (BlenderViewportWidget)interaction.CreateViewportWidget();
        ((CheckBox)widget.Children[2]).IsChecked = true;
        Key(interaction, Keys.W);
        viewport.HitIndices = [1];
        Pointer(interaction, KitbashInputKind.PointerDown, MouseButton.Left, Origin);
        viewport.ActiveSelection?.Cancel();
        interaction.OnInterrupted(KitbashInterruption.FocusLost);
        Assert.That(deferred, Has.Count.EqualTo(2));

        // KitbashInteractionHost.Detach interrupts and disposes the provider in the same call.
        interaction.OnInterrupted(KitbashInterruption.Disabled);
        interaction.Dispose();
        while (deferred.TryDequeue(out var action))
            action();
        Assert.That(viewport.FocusRequests, Is.Zero);
        Assert.That(viewport.SelectionCommits, Is.Zero);
        Assert.That(viewport.IsNativeGizmoSuppressed, Is.False);
        Assert.That(viewport.LeaseDisposed, Is.True);
    }

    private static int CountPrimitives(KitbashOverlayBuilder overlay, string field) =>
        ((System.Collections.ICollection)typeof(KitbashOverlayBuilder).GetField(field,
            BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(overlay)!).Count;

    private static BlenderKitbashInteraction Create(Viewport viewport, BlenderViewportOptions? options = null,
        Action<Action>? defer = null, Func<string, string>? localize = null) =>
        new(viewport, options ?? new(), localize ?? (key => key == "TransformStatus" ? "{0} · {1} · {2}" : key),
            defer ?? (action => action()));

    private static bool Key(BlenderKitbashInteraction interaction, Keys key, ViewportModifiers modifiers = default,
        Vector2? position = null) => interaction.TryHandleInput(new(KitbashInputKind.KeyDown, position ?? Origin, modifiers, key));

    private static bool Text(BlenderKitbashInteraction interaction, string text, bool paste = false) =>
        interaction.TryHandleInput(new(paste ? KitbashInputKind.Paste : KitbashInputKind.Text, Origin, default, Text: text));

    private static void Pointer(BlenderKitbashInteraction interaction, KitbashInputKind kind, MouseButton button,
        Vector2 position, ViewportModifiers modifiers = default) =>
        Assert.That(interaction.TryHandleInput(new(kind, position, modifiers, Button: button)), Is.True);

    private static void Frame(BlenderKitbashInteraction interaction, Viewport viewport, Vector2? point = null,
        bool hasFocus = true, bool pointerAvailable = true, bool pointerOver = true) =>
        interaction.Update(new(TimeSpan.FromMilliseconds(16), viewport.Metrics, viewport.Camera, point ?? Origin,
            Vector2.Zero, ViewportModifiers.None, hasFocus, pointerAvailable) { IsPointerOverViewport = pointerOver });

    private class Viewport : IBlenderKitbashViewport
    {
        private readonly Rmv2MeshNode _mesh;
        private readonly KitbashMeshPose _pose = (KitbashMeshPose)Activator.CreateInstance(typeof(KitbashMeshPose),
            BindingFlags.Instance | BindingFlags.NonPublic, null,
            [Matrix.Identity, new[] { Vector3.Zero, Vector3.Right, Vector3.Up, Vector3.One, Vector3.Backward },
             new ushort[] { 0, 1, 2, 1, 2, 3 }, new MeshEdge[] { new(0, 1), new(1, 2), new(0, 2), new(1, 3), new(2, 3) }],
            null)!;

        public Viewport(Rmv2MeshNode? mesh = null)
        {
            _mesh = mesh ?? (Rmv2MeshNode)RuntimeHelpers.GetUninitializedObject(typeof(Rmv2MeshNode));
            Current = new(GeometrySelectionMode.Object, [_mesh]);
        }

        public ViewportMetrics Metrics => new(new Vector2(100), new Microsoft.Xna.Framework.Graphics.Viewport(0, 0, 100, 100));
        public ViewportCameraFrame Camera => new(new Vector3(0, 0, 10), Vector3.Forward, Vector3.Right, Vector3.Up,
            Matrix.Identity, Matrix.Identity);

        internal KitbashSelectionDraft Current { get; set; }
        internal int[] HitIndices { get; set; } = [];
        internal KitbashSelectionQuery LastQuery { get; private set; }
        internal ViewportPointerCaptureMode Capture { get; private set; }
        internal TransformSession Transform { get; } = new();
        internal IKitbashSelectionSession? ActiveSelection { get; private set; }
        internal bool LeaseDisposed { get; private set; }
        internal int SelectionCommits { get; private set; }
        internal int Undos { get; private set; }
        internal int Redos { get; private set; }
        internal int CaptureAttempts { get; private set; }
        internal int PickCount { get; private set; }
        internal int FocusRequests { get; private set; }
        internal KitbashTransformRequest LastTransformRequest { get; private set; }
        internal List<string?> StatusUpdates { get; } = [];
        public bool IsNativeGizmoSuppressed { get; private set; }

        public bool FocusViewport() { FocusRequests++; return true; }
        public void SetViewportStatus(string? status) => StatusUpdates.Add(status);
        public void SetNativeGizmoSuppressed(bool suppressed) => IsNativeGizmoSuppressed = suppressed;

        public KitbashSelectionDraft GetSelection() => Current;
        public IReadOnlyList<Rmv2MeshNode> GetSelectableMeshes() => [_mesh];

        public bool TryGetMeshPose(Rmv2MeshNode mesh, out KitbashMeshPose pose)
        {
            pose = _pose;
            return ReferenceEquals(mesh, _mesh);
        }

        public bool TryPickSelection(in KitbashSelectionQuery query, out KitbashSelectionDraft draft)
        {
            PickCount++;
            LastQuery = query;
            draft = Current with { Indices = HitIndices };
            return true;
        }

        public virtual bool TryBeginTransform(in KitbashTransformRequest request, out IKitbashTransformSession? session)
        {
            LastTransformRequest = request;
            session = Transform;
            return true;
        }

        public bool TryBeginSelection(out IKitbashSelectionSession? session)
        {
            session = ActiveSelection = new SelectionSession(this, Current);
            return true;
        }

        public bool TrySetSelectionMode(GeometrySelectionMode mode)
        {
            Current = new(mode, [_mesh]);
            return true;
        }

        public virtual bool TryUndo() { Undos++; return true; }
        public virtual bool TryRedo() { Redos++; return true; }

        public bool TryAcquirePointer(ViewportPointerCaptureMode mode, out IDisposable? lease)
        {
            CaptureAttempts++;
            Capture = mode;
            LeaseDisposed = false;
            lease = new Lease(() => LeaseDisposed = true);
            return true;
        }

        private sealed class Lease(Action release) : IDisposable
        {
            public void Dispose() => release();
        }

        internal sealed class TransformSession : IKitbashTransformSession
        {
            public KitbashTransformDelta Preview { get; private set; } = KitbashTransformDelta.Identity;
            public int Commits { get; private set; }

            public bool TryReplacePreview(in KitbashTransformDelta delta) { Preview = delta; return true; }
            public bool TryCommit() { Commits++; return true; }
            public void Cancel() { if (Commits == 0) Preview = KitbashTransformDelta.Identity; }
            public void Dispose() => Cancel();
        }

        private sealed class SelectionSession(Viewport owner, KitbashSelectionDraft baseline) : IKitbashSelectionSession
        {
            private bool _closed;

            public bool TryReplacePreview(in KitbashSelectionDraft draft)
            {
                if (_closed)
                    return false;
                owner.Current = draft;
                return true;
            }

            public bool TryCommit()
            {
                _closed = true;
                owner.ActiveSelection = null;
                if (BlenderSelection.Same(baseline, owner.Current))
                    return false;
                owner.SelectionCommits++;
                return true;
            }

            public void Cancel()
            {
                if (_closed)
                    return;
                _closed = true;
                owner.ActiveSelection = null;
                owner.Current = baseline;
            }

            public void Dispose() => Cancel();
        }
    }
}
