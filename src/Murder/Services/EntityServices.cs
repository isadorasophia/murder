using Bang;
using Bang.Components;
using Bang.Entities;
using Bang.StateMachines;
using Murder.Assets;
using Murder.Assets.Graphics;
using Murder.Components;
using Murder.Components.Agents;
using Murder.Core;
using Murder.Core.Geometry;
using Murder.Core.Graphics;
using Murder.Core.Physics;
using Murder.Diagnostics;
using Murder.Helpers;
using Murder.Prefabs;
using Murder.Utilities;
using System.Collections.Immutable;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using System.Runtime.CompilerServices;

namespace Murder.Services;

public static class EntityServices
{
    public static Entity FetchRequiredChild(Entity e, string name, [CallerMemberName] string? caller = null)
    {
        Entity? result = e.TryFetchChild(name);
        if (result is null)
        {
            string error = $"Unable to find child named '{name}' at '{caller}'.";

            throw new InvalidStateMachineException(error);
        }

        return result;
    }

    public static bool TurnFaceTowards(this Entity entity, Entity otherEntity, float duration)
    {
        Direction targetFacing = DirectionHelper.LookAtEntity(entity, otherEntity);
        return TurnFaceTowards(entity, targetFacing, duration);
    }

    public static bool TurnFaceTowards(this Entity entity, Vector2 goal, float duration)
    {
        Direction targetFacing = DirectionHelper.LookAtPosition(entity, goal);
        return TurnFaceTowards(entity, targetFacing, duration);
    }

    /// <summary>
    /// Returns whether <paramref name="e"/> is still walking towards a path.
    /// </summary>
    /// <remarks>
    /// We can't rely on impulse.
    /// </remarks>
    public static bool IsMoving(Entity e) =>
         e.HasVelocity() || e.HasAgentImpulse() || e.HasMoveTo() || e.HasPathfind() || e.HasMoveToPerfect();

    public static bool TurnFaceTowards(this Entity entity, Direction targetDirection, float duration)
    {
        return TurnFaceTowardsAfter(entity, targetDirection, duration, delay: 0);
    }

    public static bool TurnFaceTowardsAfter(this Entity entity, Entity to, float duration, float delay)
    {
        Direction targetFacing = DirectionHelper.LookAtEntity(entity, to);
        return TurnFaceTowardsAfter(entity, targetFacing, duration, delay);
    }

    public static bool TurnFaceTowardsAfter(this Entity entity, Direction targetDirection, float duration, float delay)
    {
        Direction currentFacing = entity.TryGetFacing()?.Direction ?? Direction.Up;
        if (currentFacing == targetDirection)
        {
            return false;
        }

        if (duration == 0 && delay == 0)
        {
            entity.SetFacing(targetDirection);
            return true;
        }

        float startTime = Game.Now + delay;
        entity.SetFacingTurn(startTime, startTime + duration, currentFacing, targetDirection);

        return true;
    }

    public static void TurnFaceTowards(this Entity entity, Direction fromDirection, Direction targetDirection, float duration)
    {
        entity.SetFacing(fromDirection);

        Direction currentFacing = entity.TryGetFacing()?.Direction ?? Direction.Up;
        entity.SetFacingTurn(Game.Now, Game.Now + duration, currentFacing, targetDirection);
    }

    public static Vector2 FetchScale(this Entity entity)
    {
        return entity.TryGetScale()?.Scale ?? Vector2.One;
    }

    public static Vector2? GetGlobalPositionIfValid(this Entity? entity)
    {
        if (entity is null || !entity.IsActive || entity.IsDestroyed || !entity.HasPosition())
        {
            return null;
        }

        return entity.GetGlobalPosition();
    }

    public static void SubscribeToAnimationEvents(this Entity listener, Entity broadcaster)
    {
        if (broadcaster.TryGetAnimationEventBroadcaster() is not AnimationEventBroadcasterComponent broadcasterComponent)
        {
            broadcasterComponent = new();
        }

        broadcaster.SetAnimationEventBroadcaster(broadcasterComponent.Subscribe(listener.EntityId));
    }

    public static void RotateChildPositions(World world, Entity entity, float angle)
    {
        foreach (var id in entity.Children)
        {
            if (world.TryGetEntity(id) is Entity child)
            {
                Vector2 localPosition = child.GetPosition().Vector2;
                child.SetPosition(localPosition.Rotate(angle));
            }
        }
    }

    public static void RotatePositionAround(Entity entity, Vector2 center, float angle)
    {
        Vector2 localPosition = entity.GetPosition().Vector2 - center;
        entity.SetPosition(center + localPosition.Rotate(angle));
    }

    public static void RotatePosition(Entity entity, float angle)
    {
        Vector2 localPosition = entity.GetPosition().Vector2;
        entity.SetPosition(localPosition.Rotate(angle));
    }

    public static bool IsChildOf(World world, Entity parent, Entity child)
    {
        if (child.Parent.HasValue)
        {
            if (child.Parent.Value == parent.EntityId)
            {
                return true;
            }
            else
            {
                if (world.TryGetEntity(child.Parent.Value) is Entity parentEntity)
                {
                    return IsChildOf(world, parent, parentEntity);
                }
            }
        }

        return false;
    }

    /// <summary>
    /// Recursivelly get all children of this entity, including itself.
    /// </summary>
    /// <param name="world">World that this entity belongs.</param>
    /// <param name="entity">Entity target.</param>
    internal static IEnumerable<int> GetAllTreeOfEntities(World world, Entity entity)
    {
        // First, return ourselves.
        yield return entity.EntityId;

        foreach (int child in GetAllChildren(world, entity))
        {
            yield return child;
        }
    }

    internal static IEnumerable<int> GetAllChildren(World world, Entity entity)
    {
        foreach (int childId in entity.Children)
        {
            if (world.TryGetEntity(childId) is not Entity child)
            {
                // Child died...?
                continue;
            }

            // Return the child and its children
            foreach (int entityIdInTree in GetAllTreeOfEntities(world, child))
            {
                yield return entityIdInTree;
            }
        }
    }

    internal static void GetAllChildren(World world, Entity entity, HashSet<int> list)
    {
        foreach (int childId in entity.Children)
        {
            if (world.TryGetEntity(childId) is not Entity child)
            {
                // Child died...?
                continue;
            }

            // Return the child and its children
            foreach (int entityIdInTree in GetAllTreeOfEntities(world, child))
            {
                list.Add(entityIdInTree);
                GetAllChildren(world, child, list); // recursive call to get the children of the child of the child of the child
            }
        }
    }

    public static Entity FindRootEntity(Entity e)
    {
        if (e.Parent is null || e.TryFetchParent() is not Entity parent)
        {
            return e;
        }

        return FindRootEntity(parent);
    }

    public static Entity FindRootEntityWithSprite(Entity e)
    {
        if (e.HasSprite())
        {
            return e;
        }

        // give up!
        if (e.Parent is null || e.TryFetchParent() is not Entity parent)
        {
            return e;
        }

        return FindRootEntityWithSprite(parent);
    }

    public static bool TryPlayAfterWhenDifferent(this Entity e, string id)
    {
        if (e.TryGetSprite() is not SpriteComponent sprite)
        {
            return false;
        }

        if (id == sprite.CurrentAnimation)
        {
            return false;
        }

        if (sprite.NextAnimations.Length != 0 && sprite.NextAnimations[^1] == id)
        {
            return false;
        }

        e.SetSprite(sprite with { NextAnimations = sprite.NextAnimations.Add(id) });
        return true;
    }

    public static bool PlaySpriteAnimationNext(this Entity entity, string animationName)
    {
        if (TryPlayAfterWhenDifferent(entity, animationName))
        {
            entity.RemoveAnimationComplete();
            entity.RemoveAnimationCompleteMessage();

            return true;
        }

        return false;
    }

    public static bool PlaySpriteAnimationNext(this Entity entity, params string[] nextAnimations)
    {
        return PlaySpriteAnimationNext(entity, animations: [.. nextAnimations]) is not null;
    }

    public static SpriteComponent? PlaySpriteAnimationNext(this Entity entity, ImmutableArray<string> animations)
    {
        if (entity.TryGetSprite() is SpriteComponent aseprite)
        {
            SpriteComponent result = aseprite.PlayAfter(animations);
            entity.SetSprite(result);

            entity.RemoveAnimationComplete();
            entity.RemoveAnimationCompleteMessage();

            return result;
        }

        return null;
    }

    public static SpriteComponent? TryPlaySpriteAnimation(this Entity entity, params string[] nextAnimations) =>
        TryPlaySpriteAnimation(entity, nextAnimations.ToImmutableArray());

    public static SpriteComponent? TryPlaySpriteAnimation(this Entity entity, ImmutableArray<string> nextAnimations, Guid? replaceSpriteGuid = null)
    {
        if (entity.TryGetSprite() is SpriteComponent sprite)
        {
            entity.RemoveDoNotLoop();
            entity.RemoveAnimationStarted();
            entity.RemoveAnimationComplete();
            entity.RemoveAnimationCompleteMessage();
            RenderServices.FlagRenderedSpriteCacheAsDirty(entity);

            if (sprite.IsPlaying(nextAnimations))
            {
                return sprite;
            }

            SpriteComponent result;
            if (nextAnimations.Length == 0)
            {
                result = sprite.Play(sprite.NextAnimations, replaceSpriteGuid);
            }
            else
            {
                result = sprite.Play(nextAnimations, replaceSpriteGuid);
            }

            entity.SetSprite(result);

            float startedTime = result.UseUnscaledTime ? Game.NowUnscaled : Game.Now;

            // I don't think we want this when we're just playing an animation? We might pass a flag if we can find an example
            // where we actually need this.
            //if (entity.TryGetRandomizeSprite() is RandomizeSpriteComponent randomize && randomize.RandomizeAnimationStart)
            //{
            //    startedTime = Game.Random.NextFloat(1f, 32f);
            //}

            entity.SetAnimationStarted(startedTime);
            return result;
        }

        return null;
    }

    /// <summary>
    /// Plays an animation or animation sequence. Loops the last animation. If the animation is already playing, continue it.
    /// </summary>
    public static SpriteComponent? PlayOrContinueAnimation(this Entity entity, string animation)
    {
        if (entity.TryGetSprite() is SpriteComponent sprite)
        {
            // Check if we are already playing this animation.
            if (sprite.CurrentAnimation == animation)
            {
                return sprite;
            }
        }
        return PlaySpriteAnimation(entity, animation);
    }

    /// <summary>
    /// Plays an animation or animation sequence. Loops the last animation.
    /// </summary>
    public static SpriteComponent? PlaySpriteAnimation(this Entity entity, ImmutableArray<string> nextAnimations, Guid? replaceSpriteGuid = null)
    {
        SpriteComponent? sprite = TryPlaySpriteAnimation(entity, nextAnimations, replaceSpriteGuid);

        GameLogger.Verify(sprite is not null,
            $"Entity {entity.EntityId} doesn't have a sprite component ({entity.Components.Length} components, trying to play '{string.Join(',', nextAnimations)}')");
        return sprite;
    }

    /// <summary>
    /// Plays an animation and loops.
    /// </summary>
    public static void PlaySpriteAnimationWithOffsetAndBatch(this Entity entity, string animation, int sortOffset, int batch)
    {
        if (TryPlaySpriteAnimation(entity, animation) is SpriteComponent sprite)
        {
            entity.SetSprite(sprite.WithSort(sortOffset).WithBatch(batch));
        }
    }

    /// <summary>
    /// Plays an animation and loops.
    /// </summary>
    public static void PlaySpriteAnimationWithOffset(this Entity entity, string animation, float sortOffset)
    {
        if (TryPlaySpriteAnimation(entity, animation) is SpriteComponent sprite)
        {
            entity.SetSprite(sprite.WithSort(sortOffset));
        }
    }

    /// <summary>
    /// Plays an animation and loops.
    /// </summary>
    public static void PlaySpriteAnimationWithOffset(this Entity entity, float sortOffset, params string[] nextAnimations)
    {
        if (TryPlaySpriteAnimation(entity, nextAnimations) is SpriteComponent sprite)
        {
            entity.SetSprite(sprite.WithSort(sortOffset));
        }
    }

    /// <summary>
    /// Plays an animation or animation sequence. Loops the last animation.
    /// </summary>
    public static SpriteComponent? PlaySpriteAnimation(this Entity entity, params string[] nextAnimations)
    {
        SpriteComponent? sprite = TryPlaySpriteAnimation(entity, nextAnimations);

        GameLogger.Verify(sprite is not null,
            $"Entity {entity.EntityId} doesn't have a sprite component ({entity.Components.Length} components, trying to play '{string.Join(',', nextAnimations)}')");
        return sprite;
    }

    public static void RestartSpriteAnimation(this Entity entity)
    {
        entity.SetAnimationStarted(Game.Now);
    }

    public static bool AnimationAvailable(this Entity entity, string id)
    {
        if (entity.TryGetAgentSprite() is AgentSpriteComponent agentSprite)
        {
            var sprite = Game.Data.TryGetAsset<SpriteAsset>(agentSprite.AnimationGuid);
            if (sprite != null)
            {
                if (sprite.Animations.ContainsKey(id))
                {
                    return true;
                }
                else if (entity.TryGetFacing() is FacingComponent facing)
                {
                    (string suffix, bool flip) = DirectionHelper.GetSuffixFromAngle(entity, id, facing.Angle);
                    if (sprite.Animations.ContainsKey($"{id}_{suffix}"))
                        return true;
                }
            }
        }
        else if (entity.TryGetSprite() is SpriteComponent basicSprite)
        {
            var sprite = Game.Data.TryGetAsset<SpriteAsset>(basicSprite.AnimationGuid);
            if (sprite != null)
            {
                return sprite.Animations.ContainsKey(id);
            }
        }

        return false;
    }

    public static SpriteAsset? TryActiveSpriteAsset(this Entity entity)
    {
        if (entity.TryGetAgentSprite() is AgentSpriteComponent agentSprite)
        {
            return Game.Data.TryGetAsset<SpriteAsset>(agentSprite.AnimationGuid);
        }
        else if (entity.TryGetSprite() is SpriteComponent sprite)
        {
            return Game.Data.TryGetAsset<SpriteAsset>(sprite.AnimationGuid);
        }

        return null;
    }

    public static void Spawn(World world, Vector2 spawnerPosition, Guid entityToSpawn, int count, float radius, params IComponent[] addComponents)
    {
        Vector2 tentativePosition = Calculator.RandomPointInCircleEdge() * radius;

        for (int i = 0; i < count; i++)
        {
            if (AssetServices.TryCreate(world, entityToSpawn) is Entity spawned)
            {
                Vector2 position = Point.Zero;
                if (PhysicsServices.FindNextAvailablePosition(world, spawned, spawnerPosition, spawnerPosition + tentativePosition, CollisionLayersBase.SOLID | CollisionLayersBase.HOLE | CollisionLayersBase.ACTOR) is Vector2 targetGlobalPosition)
                {
                    position = targetGlobalPosition;
                }

                spawned.SetPosition(position);
                foreach (var c in addComponents)
                {
                    spawned.AddComponent(c);
                }
            }
        }
    }

    /// <summary>
    /// Plays an animation or animation sequence. Do not loop.
    /// </summary>
    /// <param name="entity"></param>
    /// <param name="animation"></param>
    /// <returns></returns>
    public static SpriteComponent? PlaySpriteAnimationOnce(this Entity entity, string animation)
    {
        if (entity.TryGetSprite() is SpriteComponent sprite)
        {
            SpriteComponent result = sprite.Play(animation);
            entity.SetSprite(result);

            entity.SetDoNotLoop();

            entity.RemoveAnimationCompleteMessage();
            entity.RemoveAnimationComplete();
            entity.RemoveAnimationStarted();

            return result;
        }

        GameLogger.Error($"Entity {entity.EntityId} doesn't have a sprite component");
        return null;
    }

    /// <summary>
    /// Try to find the target of a <see cref="GuidToIdTargetComponent"/>.
    /// </summary>
    public static Entity? TryFindTarget(this Entity entity, World world)
    {
        if (entity.TryGetIdTarget()?.Target is not int id)
        {
            return default;
        }

        return world.TryGetEntity(id);
    }

    /// <summary>
    /// Try to find the target of a <see cref="GuidToIdTargetCollectionComponent"/>.
    /// </summary>
    public static Entity? TryFindTarget(this Entity entity, World world, string name)
    {
        if (entity.TryGetIdTargetCollection()?.Targets is not ImmutableDictionary<string, int> targets
            || !targets.TryGetValue(name, out int id))
        {
            return default;
        }

        return world.TryGetEntity(id);
    }

    /// <summary>
    /// Return all targets of entity that start with <paramref name="prefix"/>.
    /// This will first check for a target id. If none, it will check for a target
    /// collection with <paramref name="prefix"/>.
    /// </summary>
    public static IEnumerable<int> FindAllTargets(this Entity e, string prefix)
    {
        if (e.TryGetIdTarget()?.Target is int targetId)
        {
            yield return targetId;
        }

        if (e.TryGetIdTargetCollection()?.Targets is ImmutableDictionary<string, int> targets)
        {
            foreach (var (key, id) in targets)
            {
                if (key.StartsWith(prefix, StringComparison.InvariantCultureIgnoreCase))
                {
                    yield return id;
                }
            }
        }
    }

    public static bool IsInCamera(this Entity e, World world)
    {
        if (!e.HasPosition())
        {
            // No transform? Assume it's ~*everywhere~*.
            return true;
        }

        Vector2 p = e.GetCenterPosition();
        return ((MonoWorld)world).Camera.Bounds.Contains(p);
    }

    public static void RemoveSpeedMultiplier(Entity entity, int slot)
    {
        SetAgentSpeedMultiplier(entity, slot, 1f);
    }

    public static void SetAgentSpeedMultiplier(Entity entity, int slot, float speedMultiplier)
    {
        if (entity.TryGetAgentSpeedMultiplier() is AgentSpeedMultiplierComponent agentSpeedMultiplier)
        {
            entity.SetAgentSpeedMultiplier(new AgentSpeedMultiplierComponent()
            {
                SpeedMultiplier = agentSpeedMultiplier.SpeedMultiplier.SetItem(slot, speedMultiplier)
            });
        }
        else
        {
            entity.SetAgentSpeedMultiplier(slot, speedMultiplier);
        }
    }
    public static string? TryGetEntityName(Entity entity)
    {
        if (entity.TryGetComponent<PrefabRefComponent>(out var assetComponent))
        {
            if (Game.Data.TryGetAsset<PrefabAsset>(assetComponent.AssetGuid) is PrefabAsset asset)
            {
                return asset.Name;
            }
        }

        return null;
    }

    public static Entity? FetchTarget(this Entity e, World world)
    {
        if (e.TryGetIdTarget()?.Target is int targetId)
        {
            return world.TryGetEntity(targetId);
        }

        return null;
    }

    /// <summary>
    /// Return target of entity with <paramref name="name"/>.
    /// This will first check for a target id. If none, it will check for a target
    /// collection with <paramref name="name"/>.
    /// </summary>
    public static int? FindTarget(this Entity e, string name)
    {
        if (!string.IsNullOrEmpty(name) &&
            (e.TryGetIdTargetCollection()?.Targets?.TryGetValue(name, out int id) ?? false))
        {
            return id;
        }

        if (e.TryGetIdTarget()?.Target is int targetId)
        {
            return targetId;
        }

        return null;
    }

    /// <summary>
    /// Return target of entity with <paramref name="name"/>.
    /// This will first check for a target id. If none, it will check for a target
    /// collection with <paramref name="name"/>.
    /// Returns the entity in the world.
    /// </summary>
    public static Entity? FetchTarget(this Entity e, World world, string name)
    {
        int? id = FindTarget(e, name);
        if (id is null)
        {
            return null;
        }

        return world.TryGetEntity(id.Value);
    }

    public static void AddDisableAgent(Entity e)
    {
        if (e.TryGetDisableAgent() is DisableAgentComponent disableAgent)
        {
            disableAgent = disableAgent.Add();
        }
        else
        {
            disableAgent = new();
        }

        e.SetDisableAgent(disableAgent);
    }

    public static void RemoveDisableAgent(Entity e)
    {
        if (e.TryGetDisableAgent() is not DisableAgentComponent disableAgent)
        {
            return;
        }

        disableAgent = disableAgent.Remove();
        if (disableAgent.Count == 0)
        {
            e.RemoveDisableAgent();
        }
        else
        {
            e.SetDisableAgent(disableAgent);
        }
    }

    public static void PauseAgent(Entity e)
    {
        if (e.TryGetAgentPauseRuntime() is AgentPauseRuntimeComponent agentPause)
        {
            agentPause = agentPause.Add();
        }
        else
        {
            agentPause = new();
        }

        e.SetAgentPauseRuntime(agentPause);
    }

    public static void UnpauseAgent(Entity e)
    {
        if (e.TryGetAgentPauseRuntime() is not AgentPauseRuntimeComponent agentPause)
        {
            return;
        }

        agentPause = agentPause.Remove();
        if (agentPause.Count == 0)
        {
            e.RemoveAgentPauseRuntime();
        }
        else
        {
            e.SetAgentPauseRuntime(agentPause);
        }
    }

    public static void PlayAnimationOverload(
        this Entity e,
        string animation,
        AnimationOverloadProperties properties = AnimationOverloadProperties.Loop | AnimationOverloadProperties.IgnoreFacing,
        float offset = 0,
        Guid? customSprite = null)
    {
        PlayAnimationOverload(e, [animation], properties, offset, customSprite);
    }

    public static void PlayAnimationOverload(
        this Entity e,
        ImmutableArray<string> animations,
        AnimationOverloadProperties properties = AnimationOverloadProperties.Loop | AnimationOverloadProperties.IgnoreFacing,
        float offset = 0,
        Guid? customSprite = null)
    {
        if (properties.HasFlag(AnimationOverloadProperties.Disappear))
        {
            animations = animations.Add("_");

            // we will loop at the end
            properties |= AnimationOverloadProperties.Loop;
        }

        AnimationOverloadComponent overload =
            new AnimationOverloadComponent(
                animations,
                customSprite: customSprite ?? Guid.Empty,
                loop: properties.HasFlag(AnimationOverloadProperties.Loop),
                ignoreFacing: properties.HasFlag(AnimationOverloadProperties.IgnoreFacing))
            with
            {
                SortOffset = offset,
                Flip = properties.HasFlag(AnimationOverloadProperties.FlipHorizontal) ?
                        ImageFlip.Horizontal : ImageFlip.None,
                SupportedDirections = properties.HasFlag(AnimationOverloadProperties.LockTo4Directions) ?
                        4 : null,
                SupportedOrientation = properties.HasFlag(AnimationOverloadProperties.LockHorizontal) ? Orientation.Horizontal :
                    properties.HasFlag(AnimationOverloadProperties.LockVertical) ? Orientation.Vertical : null
            };
        e.SetAnimationOverload(overload);
        e.RemoveAnimationComplete();
        e.RemoveAnimationCompleteMessage();

        RenderServices.FlagRenderedSpriteCacheAsDirty(e);
    }

    public static void AddVerticalVelocity(Entity entity, float zVelocity)
    {
        if (entity.TryGetVerticalPosition() is VerticalPositionComponent verticalPosition)
        {
            entity.SetVerticalPosition(verticalPosition with { ZVelocity = verticalPosition.ZVelocity + zVelocity });
        }
        else
        {
            entity.SetVerticalPosition(new VerticalPositionComponent(1, zVelocity, true));
        }
    }

    public static bool IsAnimatingStartingWith(this Entity e, string animation)
    {
        if (e.TryGetSprite()?.CurrentAnimation is string currentAnimation &&
            currentAnimation.StartsWith(animation, StringComparison.InvariantCultureIgnoreCase))
        {
            return true;
        }

        if (e.TryGetAnimationOverload() is not AnimationOverloadComponent animationOverload)
        {
            return false;
        }

        return animationOverload.CurrentAnimation.StartsWith(animation, StringComparison.InvariantCultureIgnoreCase);
    }

    public static SpriteFacingComponent MakeAutomaticSpriteFacing(int totalSlices)
    {
        var facingInfos = ImmutableArray.CreateBuilder<FacingInfo>(totalSlices);
        float angleSize = 2 * MathF.PI / totalSlices; // Divide 360 degrees by the number of slices

        for (int i = 0; i < totalSlices - 1; i++)
        {
            // Adding default FacingInfo for each slice
            (string name, bool flip) = DirectionHelper.GetName(i, totalSlices, true);
            facingInfos.Add(new FacingInfo
            {
                AngleSize = angleSize,
                Suffix = name, // Example suffix, you can customize this
                Flip = flip // DefaultInitialization flip setting
            });
        }

        // Final slice is the default one
        {
            (string name, bool flip) = DirectionHelper.GetName(totalSlices - 1, totalSlices, true);
            return new SpriteFacingComponent
            {
                AngleStart = totalSlices > 2 ? (-angleSize / 2f) : 0,
                DefaultSuffix = name,
                DefaultFlip = flip,
                FacingInfo = facingInfos.ToImmutable()
            };
        }
    }

    public static Entity? ChooseTargetEntity(World world, Entity interactor, Entity? interacted, TargetEntity target)
    {
        switch (target)
        {
            case TargetEntity.Self:
                return interacted;
            case TargetEntity.Parent:
                return interacted?.TryFetchParent() ?? interacted;
            case TargetEntity.Interactor:
                return interactor;
            case TargetEntity.Target:
                return interacted?.FetchTarget(world);
            case TargetEntity.CreateNewEntity:
                Entity e = world.AddEntity();
                return e;
            case TargetEntity.Child:
                return world.TryGetEntity(interacted?.Children.FirstOrDefault() ?? -1);
            case TargetEntity.Player:
                // return world.TryGetUniqueEntity<PlayerComponent>();
                GameLogger.Warning("PlayerComponent not implemented by Murder");
                return null;

            case TargetEntity.Other:
            default:
                return null;
        }
    }

    public static float GetDefaultSpeed(Entity e)
    {
        if (e.TryGetAgent() is not AgentComponent agent)
        {
            return 0;
        }

        float multiplier = 1f;
        if (e.TryGetAgentSpeedMultiplier() is AgentSpeedMultiplierComponent speedMultiplier)
        {
            for (int i = 0; i < speedMultiplier.SpeedMultiplier.Length; i++)
            {
                multiplier *= speedMultiplier.SpeedMultiplier[i];
            }
        }

        float speed = agent.Speed;

        if (e.TryGetOverrideAgentSpeed() is OverrideAgentSpeedComponent speedOverride)
        {
            speed = speedOverride.MaxSpeed;

            if (!speedOverride.AllowAgentSpeedMultipliers)
            {
                // reset any multipliers up to this point.
                multiplier = 1;
            }
        }

        return speed * multiplier;
    }
}

[Flags]
public enum AnimationOverloadProperties
{
    None = 0,
    Loop = 0x1,
    IgnoreFacing = 0x10,
    FlipHorizontal = 0x100,
    LockTo4Directions = 0x1000,
    /// <summary>
    /// Not implemented yet.
    /// </summary>
    Once = 0x10000,
    Disappear = Once | 0x100000,
    LockHorizontal = 0x1000000,
    LockVertical = 0x10000000
}