using System.Windows.Input;
using GameWorld.Core.Components.Rendering;
using Microsoft.Xna.Framework;
using Shared.Core.DependencyInjection;
using Shared.Core.ToolCreation;

namespace Editors.BlenderControls.Navigation;

// These editors keep their selection outside GameWorld's mesh selection. Their assemblies are
// optional plugins, so use only their public view-model bindings without adding plugin dependencies.
internal sealed class EditorSelectionFocus(IScopeRepository scopes, ScopeToken token, IEditorDatabase editors)
{
    internal const string Skeleton = "VisualSkeletonEditor";
    internal const string SuperView = "SuperView_Editor";
    internal const string Csc = "Csc_Editor";

    public void Focus(ArcBallCamera camera)
    {
        // The editor is added to the repository after its viewport is constructed.
        if (scopes.GetEditorFromToken(token) is not { } editor)
            return;

        var id = editors.GetEditorInfos().Find(info => info.ViewModel == editor.GetType())?.Id;
        Focus(id?.Value, editor, camera);
    }

    internal static void Focus(string? id, IEditorInterface editor, ArcBallCamera camera)
    {
        object? Read(string name) => editor.GetType().GetProperty(name)?.GetValue(editor);
        if (id == Skeleton)
        {
            if (Read("SelectedBoneDisplayPosition") is Vector3 position)
                camera.TryApplyNavigationState(camera.CaptureNavigationState() with { LookAt = position });
            return;
        }

        var command = id switch
        {
            SuperView => Read("FocusSelectedTagCommand"),
            Csc when Read("HasSelection") is true && Read("IsLookingThroughCamera") is false => Read("FocusSelectedCommand"),
            _ => null
        };
        if (command is ICommand focus && focus.CanExecute(null))
            focus.Execute(null);
    }
}
