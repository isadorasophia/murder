using Bang.Contexts;
using Bang.Entities;
using Bang.Systems;
using Microsoft.Xna.Framework.Graphics;
using Murder.Assets.Graphics;
using Murder.Attributes;
using Murder.Components;
using Murder.Core;
using Murder.Core.Geometry;
using Murder.Core.Graphics;
using Murder.Core.Particles;
using Murder.Diagnostics;
using Murder.Services;
using Murder.Utilities;
using System.Diagnostics;
using System.Numerics;

namespace Murder.Systems
{
    [EditorSystem]
    [Filter(typeof(ParticleSystemWorldTrackerComponent))]
    [Filter(ContextAccessorFilter.NoneOf, typeof(InvisibleComponent))]
    public class ParticleRendererSystem : IStartupSystem, IMurderRenderSystem, IUpdateSystem
    {
        Rectangle _cameraArea = Rectangle.Empty;
        public void Start(Context context)
        {
            if (context.HasAnyEntity)
            {
                // Somehow, someone already added a component for the tracker...?
                return;
            }

            context.World.AddEntity(new ParticleSystemWorldTrackerComponent());
        }

        public void Update(Context context)
        {
            context.Entity.GetParticleSystemWorldTracker().Tracker.Step(context.World, _cameraArea);
        }

        public void Draw(RenderContext render, Context context)
        {
            _cameraArea = render.Camera.SafeBounds;
            WorldParticleSystemTracker worldTracker = context.Entity.GetParticleSystemWorldTracker().Tracker;

            foreach (ParticleSystemTracker tracker in worldTracker.FetchActiveParticleTrackers())
            {
                ParticleTexture texture = tracker.Particle.Texture;
                Batch2D batch = render.GetBatch((int)tracker.Particle.SpriteBatch);

                // If this particle is an asset, preload it!
                SpriteAsset? asset = default;
                Texture2D? simpleTexture = null;
                string? animationId = default;

                if (texture.Kind == ParticleTextureKind.Texture && !string.IsNullOrEmpty(texture.Texture))
                {
                    simpleTexture = Game.Data.FetchTexture(texture.Texture);
                }
                else if (texture.Kind == ParticleTextureKind.Asset)
                {
                    asset = Game.Data.TryGetAsset<SpriteAsset>(texture.Asset);
                    if (asset is null)
                    {
                        GameLogger.Warning($"Unable to find {texture.Asset} texture!");
                        continue;
                    }

                    animationId = asset.Animations.First().Key;
                }

                foreach (ParticleRuntime particle in tracker.Particles)
                {
                    float delta = particle.Delta;

                    Color color = tracker.Particle.CalculateColor(delta) * particle.Alpha;
                    Vector2 scale = tracker.Particle.CalculateScale(delta);
                    float ySort = RenderServices.YSort(particle.Position.Y + tracker.Particle.SortOffset);
                    float rotation = particle.StartRotation + particle.Rotation;
                    if (tracker.Particle.RotateWithVelocity)
                    {
                        rotation = particle.CurrentVelocity.Angle();
                    }
                    rotation += particle.VisualRotation * Calculator.TO_RAD;

                    switch (texture.Kind)
                    {
                        case ParticleTextureKind.Point:
                            RenderServices.DrawPoint(
                                batch,
                                particle.Position.Point(),
                                color,
                                sorting: ySort);

                            break;

                        case ParticleTextureKind.Rectangle:
                            Rectangle rectangle = texture.Rectangle.AddPosition(particle.Position);

                            RenderServices.DrawRectangle(
                                batch,
                                new Rectangle(rectangle.TopLeft, rectangle.Size * scale),
                                new DrawInfo(ySort)
                                {
                                    Color = color,
                                    BlendState = tracker.Particle.BlendState,
                                    Rotation = rotation,
                                    Origin = Vector2.One * 0.5f
                                }
                                );
                            break;

                        case ParticleTextureKind.Circle:
                            {
                                var size = new Vector2(texture.Circle.Radius * scale.X, texture.Circle.Radius * scale.Y);
                                var halfSize = size / 2f;
                                RenderServices.DrawFilledCircle(
                                    batch,
                                    new Rectangle(particle.Position.X - halfSize.X, particle.Position.Y - halfSize.Y,
                                    size.X, size.Y),
                                    Circle.EstipulateSidesFromRadius(Math.Max(size.X, size.Y)),
                                    new DrawInfo(ySort) { Color = color, BlendState = tracker.Particle.BlendState });
                            }
                            break;

                        case ParticleTextureKind.CircleOutline:
                            {
                                var size = new Vector2(texture.Circle.Radius * scale.X, texture.Circle.Radius * scale.Y);
                                var halfSize = size / 2f;
                                RenderServices.DrawCircleOutline(
                                    batch,
                                    new Rectangle(particle.Position, size),
                                    Circle.EstipulateSidesFromRadius(Math.Max(size.X, size.Y)),
                                    color);
                            }
                            break;

                        case ParticleTextureKind.Asset:
                            Debug.Assert(asset is not null && animationId is not null);

                            DrawSprite(
                                batch,
                                particle.Position,
                                Rectangle.Empty,
                                animationId,
                                asset,
                                animationStartedTime: Game.Now - particle.Lifetime * delta,
                                animationDuration: -1,
                                animationLoop: true,
                                origin: Vector2.Zero,
                                imageFlip: ImageFlip.None,
                                rotation: rotation,
                                scale: scale,
                                color,
                                blend: RenderServices.BLEND_NORMAL,
                                blendState: tracker.Particle.BlendState,
                                sort: ySort,
                                currentTime: Game.Now);

                            break;

                        case ParticleTextureKind.Texture:

                            if (simpleTexture != null)
                            {
                                batch.Draw(simpleTexture,
                                    particle.Position.ToXnaVector2(),
                                    new Microsoft.Xna.Framework.Vector2(simpleTexture.Bounds.Width, simpleTexture.Bounds.Height),
                                    simpleTexture.Bounds,
                                    ySort,
                                    rotation,
                                    scale.ToXnaVector2(),
                                    Microsoft.Xna.Framework.Vector2.Zero,
                                    ImageFlip.None,
                                    color,
                                    Vector2Helper.Center.ToXnaVector2() * simpleTexture.Bounds.XnaSize(),
                                    RenderServices.BLEND_NORMAL,
                                    tracker.Particle.BlendState
                                    );
                            }
                            else
                            {
                                Vector2 defaultSize = new Vector2(32, 32);
                                RenderServices.DrawRectangle(
                                batch,
                                new Rectangle(particle.Position - defaultSize * scale * 0.5f, defaultSize * scale),
                                color,
                                sorting: ySort);
                            }
                            break;
                    }
                }
            }
        }

        /// <summary>
        /// The Renders a sprite on the screen. This is the most basic rendering method with all parameters exposed, avoid using this if possible.
        /// </summary>
        /// <param name="spriteBatch">Sprite batch.</param>
        /// <param name="pos">Position in the render.</param>
        /// <param name="clip">Clipping rectangle. Rectangle.Empty for the whole sprite</param>
        /// <param name="animationId">Animation string id.</param>
        /// <param name="asset">Sprite asset.</param>
        /// <param name="animationStartedTime">When the animation started.</param>
        /// <param name="animationDuration">The total duration of the animation. Use -1 to use the duration from the aseprite file.</param>
        /// <param name="animationLoop">If the animation should loop or if it's clamped.</param>
        /// <param name="origin">Offset from <paramref name="pos"/>. From 0 to 1.</param>
        /// <param name="imageFlip">Whether the image is flipped.</param>
        /// <param name="rotation">Rotation of the image, in radians.</param>
        /// <param name="scale">Scale applied to the sprite.</param>
        /// <param name="color">Color.</param>
        /// <param name="blend">Blend.</param>
        /// <param name="blendState">Blend state type.</param>
        /// <param name="sort">Sort layer. 0 is in front, 1 is behind</param>
        /// <param name="currentTime">Current time of the game used to render this sprite.</param>
        /// <returns>If the animation is complete or not</returns>
        public static FrameInfo DrawSprite(
            Batch2D spriteBatch,
            Vector2 pos,
            Rectangle clip,
            string animationId,
            SpriteAsset asset,
            float animationStartedTime,
            float animationDuration,
            bool animationLoop,
            Vector2 origin,
            ImageFlip imageFlip,
            float rotation,
            Vector2 scale,
            Color color,
            Microsoft.Xna.Framework.Vector3 blend,
            MurderBlendState blendState,
            float sort,
            float currentTime)
        {
            if (animationId == null || !asset.Animations.TryGetValue(animationId, out var animation))
            {
                GameLogger.Log($"Couldn't find animation {animationId} for {asset.Guid}.");
                return FrameInfo.Fail;
            }

            float time = currentTime - animationStartedTime;

            var frameInfo = animation.Evaluate(time, animationLoop, animationDuration) with
            {
                Animation = animation
            };

            var image = asset.GetFrame(frameInfo.Frame);
            Vector2 offset = (asset.Origin + origin * image.Size).Round();
            Vector2 position = pos.Round();

            image.Draw(
                spriteBatch: spriteBatch,
                position: position,
                clip: clip,
                color: color,
                offset: offset,
                scale: scale,
                skew: Vector2.Zero,
                taper: Vector2.Zero,
                rotation: rotation,
                imageFlip: imageFlip,
                blend: blend,
                blendState: blendState,
                sort: sort);

            return frameInfo;
        }

    }
}