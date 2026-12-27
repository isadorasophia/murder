using Bang.Components;
using Bang.Entities;
using Murder.Attributes;
using Murder.Core.Geometry;
using Murder.Utilities.Attributes;
using System.Numerics;
using System.Text.Json.Serialization;

namespace Murder.Components;

public enum CameraStyle
{
    DeadZone,
    Center,
    Perfect,
    KeepPosition
}

/// <summary>
/// Component used by the camera for tracking its target position.
/// </summary>
[Unique]
[DoNotPersistEntityOnSave]
public readonly struct CameraFollowComponent : IComponent
{
    public readonly bool Enabled = true;

    [JsonIgnore]
    public readonly Entity? SecondaryTarget;

    [JsonIgnore]
    public readonly Vector2? TargetPosition;

    /// <summary>
    /// Force to centralize the camera without a dead zone.
    /// </summary>
    [JsonIgnore]
    public readonly CameraStyle Style = CameraStyle.DeadZone;

    [HideInEditor]
    public readonly float Speed { get; init; } = 1;

    public CameraFollowComponent() { }

    public CameraFollowComponent(bool enabled)
    {
        Enabled = enabled;
    }
    public CameraFollowComponent(bool enabled, Entity secondaryTarget)
    {
        Enabled = enabled;
        SecondaryTarget = secondaryTarget;
    }

    public CameraFollowComponent(bool enabled, CameraStyle style)
    {
        Enabled = enabled;
        Style = style;
    }

    public CameraFollowComponent(Vector2 targetPosition)
    {
        Enabled = true;
        Style = CameraStyle.Center;

        TargetPosition = targetPosition;
    }
}