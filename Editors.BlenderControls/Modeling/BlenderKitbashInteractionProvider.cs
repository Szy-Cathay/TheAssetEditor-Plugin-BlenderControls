using System.Windows.Threading;
using Editors.BlenderControls.Settings;
using Editors.KitbasherEditor.Interactions;
using GameWorld.Core.Components.Gizmo;
using GameWorld.Core.Components.Rendering;
using GameWorld.Core.Components.Selection;
using GameWorld.Core.SceneNodes;
using GameWorld.Core.WpfWindow.Input;
using Shared.Core.Services;

namespace Editors.BlenderControls.Modeling;

internal sealed class BlenderKitbashInteractionProvider(
    BlenderControlsSettingsService settings, LocalizationManager strings) : IKitbashInteractionProvider
{
    private readonly BlenderViewportOptions _options = new();

    public string Id => BlenderControlsPlugin.Id;
    public bool IsEnabled => settings.Current.EnableKitbashModeling;

    public IKitbashInteraction Create(KitbashInteractionContext context)
    {
        var dispatcher = Dispatcher.CurrentDispatcher;
        return new BlenderKitbashInteraction(new BlenderKitbashViewport(context), _options,
            key => strings.Get(BlenderControlsPlugin.Strings + key),
            action => dispatcher.BeginInvoke(DispatcherPriority.Input, action));
    }
}

internal sealed class BlenderViewportOptions
{
    public TransformSpace Space { get; set; } = TransformSpace.World;
    public PivotType Pivot { get; set; } = PivotType.SelectionCenter;
    public bool XRay { get; set; }
    public bool Circle { get; set; }
    public float Radius { get; set; } = 25;
    public GeometrySelectionMode LastEditMode { get; set; } = GeometrySelectionMode.Vertex;
}

internal interface IBlenderKitbashViewport
{
    ViewportMetrics Metrics { get; }
    ViewportCameraFrame Camera { get; }
    KitbashSelectionDraft GetSelection();
    IReadOnlyList<Rmv2MeshNode> GetSelectableMeshes();
    bool TryGetMeshPose(Rmv2MeshNode mesh, out KitbashMeshPose pose);
    bool TryPickSelection(in KitbashSelectionQuery query, out KitbashSelectionDraft draft);
    bool TryBeginTransform(in KitbashTransformRequest request, out IKitbashTransformSession? session);
    bool TryBeginSelection(out IKitbashSelectionSession? session);
    bool FocusViewport();
    void SetViewportStatus(string? status);
    bool IsNativeGizmoSuppressed { get; }
    void SetNativeGizmoSuppressed(bool suppressed);
    bool TrySetSelectionMode(GeometrySelectionMode mode);
    bool TryUndo();
    bool TryRedo();
    bool TryAcquirePointer(ViewportPointerCaptureMode mode, out IDisposable? lease);
}

internal sealed class BlenderKitbashViewport(KitbashInteractionContext context) : IBlenderKitbashViewport
{
    public ViewportMetrics Metrics => context.Metrics;
    public ViewportCameraFrame Camera => context.Camera;
    public KitbashSelectionDraft GetSelection() => context.GetSelection();
    public IReadOnlyList<Rmv2MeshNode> GetSelectableMeshes() => context.GetSelectableMeshes();
    public bool TryGetMeshPose(Rmv2MeshNode mesh, out KitbashMeshPose pose) => context.TryGetMeshPose(mesh, out pose);
    public bool TryPickSelection(in KitbashSelectionQuery query, out KitbashSelectionDraft draft) =>
        context.TryPickSelection(query, out draft);
    public bool TryBeginTransform(in KitbashTransformRequest request, out IKitbashTransformSession? session) =>
        context.TryBeginTransform(request, out session);
    public bool TryBeginSelection(out IKitbashSelectionSession? session) => context.TryBeginSelection(out session);
    public bool FocusViewport() => context.FocusViewport();
    public void SetViewportStatus(string? status) => context.SetViewportStatus(status);
    public bool IsNativeGizmoSuppressed => context.IsNativeGizmoSuppressed;
    public void SetNativeGizmoSuppressed(bool suppressed) => context.SetNativeGizmoSuppressed(suppressed);
    public bool TrySetSelectionMode(GeometrySelectionMode mode) => context.TrySetSelectionMode(mode);
    public bool TryUndo() => context.TryUndo();
    public bool TryRedo() => context.TryRedo();
    public bool TryAcquirePointer(ViewportPointerCaptureMode mode, out IDisposable? lease) =>
        context.TryAcquirePointer(mode, out lease);
}
