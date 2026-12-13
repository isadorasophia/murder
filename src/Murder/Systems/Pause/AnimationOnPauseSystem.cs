using Bang.Contexts;
using Bang.Entities;
using Bang.Systems;
using Murder.Components;
using Murder.Core;
using Murder.Services;
using Murder.Utilities;
using System.Numerics;

namespace Murder.Systems
{
    /// <summary>
    /// System that will automatically completes aseprites on a freeze cutscene.
    /// </summary>
    [Filter(typeof(FreezeWorldComponent))]
    public class AnimationOnPauseSystem : IUpdateSystem
    {
        public void Update(Context context)
        {
            if (context.Entities.Length == 0)
            {
                return;
            }

            if (!Game.Instance.IsSkippingDeltaTimeOnUpdate)
            {
                return;
            }

            foreach (Entity e in context.World.GetEntitiesWith(typeof(SpriteComponent)))
            {
                Complete(e);
            }

            foreach (Entity e in context.World.GetEntitiesWith(typeof(AgentSpriteComponent)))
            {
                Complete(e);
            }
        }

        private void Complete(Entity e)
        {
            RenderServices.MessageCompleteAnimations(e);

            // some cutscenes depend on this to proceed
            e.SendAnimationEventMessage(string.Empty);

            if (e.TryGetAnimationOverload() is AnimationOverloadComponent overload)
            {
                RenderServices.CompleteAnimationOverload(e, overload, frameInfo: null, speedOverload: null);
            }
            else if (e.TryGetSprite() is SpriteComponent sprite)
            {
                RenderServices.DealWithCompleteAnimations(e, sprite);
            }
        }
    }
}