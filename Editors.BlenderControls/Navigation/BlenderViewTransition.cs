using GameWorld.Core.Components.Navigation;
using GameWorld.Core.Components.Rendering;
using Microsoft.Xna.Framework;

namespace Editors.BlenderControls.Navigation;

internal sealed class BlenderViewTransition
{
    private const float Duration = 0.25f;
    private ViewportCameraState _start;
    private ViewportCameraState _target;
    private ViewportCameraState _lastApplied;
    private float _elapsed;

    public bool IsActive { get; private set; }

    public static float PerspectiveHeight(float zoom) => zoom * (2 * MathF.Tan(MathHelper.PiOver4 / 2));
    public static float DistanceForHeight(float height) => height / PerspectiveHeight(1);

    public static (float Yaw, float Pitch) Angles(ViewPresetType view) => view switch
    {
        ViewPresetType.Front => (0, 0),
        ViewPresetType.Back => (MathHelper.Pi, 0),
        ViewPresetType.Right => (MathHelper.PiOver2, 0),
        ViewPresetType.Left => (-MathHelper.PiOver2, 0),
        ViewPresetType.Top => (0, -MathHelper.PiOver2),
        ViewPresetType.Bottom => (0, MathHelper.PiOver2),
        _ => (0.8f, 0.32f)
    };

    public void Start(ViewportCameraState state, ViewPresetType view)
    {
        var (yaw, pitch) = Angles(view);
        var height = state.ProjectionType == ProjectionType.Orthographic ? state.OrthoSize : PerspectiveHeight(state.Zoom);
        _start = _lastApplied = state;
        _target = state with
        {
            Yaw = yaw,
            Pitch = pitch,
            Zoom = DistanceForHeight(height),
            OrthoSize = height,
            ProjectionType = view == ViewPresetType.Perspective ? ProjectionType.Perspective : ProjectionType.Orthographic,
            UseOrbitUp = true
        };
        _elapsed = 0;
        IsActive = true;
    }

    public void Cancel() => IsActive = false;

    public void Advance(ArcBallCamera camera, TimeSpan elapsed)
    {
        if (!IsActive)
            return;
        if (camera.CaptureNavigationState() != _lastApplied)
        {
            Cancel();
            return;
        }

        _elapsed += Math.Max(0, (float)elapsed.TotalSeconds);
        var progress = Math.Min(1, _elapsed / Duration);
        var eased = progress * progress * (3 - 2 * progress);
        var state = progress >= 1 ? _target : _target with
        {
            Yaw = MathHelper.WrapAngle(_start.Yaw + MathHelper.WrapAngle(_target.Yaw - _start.Yaw) * eased),
            Pitch = MathHelper.WrapAngle(_start.Pitch + MathHelper.WrapAngle(_target.Pitch - _start.Pitch) * eased),
            Zoom = MathHelper.Lerp(_start.Zoom, _target.Zoom, eased),
            ProjectionType = progress < 0.5f ? _start.ProjectionType : _target.ProjectionType
        };
        var applied = camera.TryApplyNavigationState(state);
        IsActive = applied && progress < 1;
        _lastApplied = camera.CaptureNavigationState();
    }
}
