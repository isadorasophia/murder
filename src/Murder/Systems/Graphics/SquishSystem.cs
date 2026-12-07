using Bang.Components;
using Bang.Contexts;
using Bang.Entities;
using Bang.Systems;
using Murder.Components;
using Murder.Core.Graphics;
using Murder.Diagnostics;
using Murder.Utilities;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace Murder.Systems
{
    [Filter(ContextAccessorFilter.AllOf, typeof(PositionComponent), typeof(SquishComponent))]
    internal class SquishSystem : IMonoPreRenderSystem
    {
        public void BeforeDraw(Context context)
        {
            foreach (var e in context.Entities)
            {
                var squish = e.GetSquish();
                float time = Calculator.ClampTime((squish.ScaledTime ? Game.Now : Game.NowUnscaled) - squish.Start, squish.Duration);

                if (squish.EaseIn is EaseKind easeIn)
                {
                    EaseKind easeOut = squish.EaseOut ?? EaseKind.Linear;
                    var ease = time > 0.5f ? easeOut : easeIn;
                    float rate = 1 - MathF.Abs(1 - time * 2);
                    float easedRate = Ease.Evaluate(rate, ease);
                    e.SetScale(Vector2Helper.Squish(easedRate * squish.Amount));

                    if (squish.Skew.HasValue())
                    {
                        float skewAmount = MathF.Sin(easedRate * MathF.PI);
                        e.SetSkew(squish.Skew.X * skewAmount, squish.Skew.Y * skewAmount);
                    }
                }
                else if (squish.EaseOut is EaseKind easeOut)
                {
                    float rate = 1 - time;
                    float easedRate = Ease.Evaluate(rate, easeOut);
                    e.SetScale(Vector2Helper.Squish(easedRate * squish.Amount));

                    if (squish.Skew.HasValue())
                    {
                        float skewAmount = MathF.Sin(easedRate * 2 * MathF.PI);
                        e.SetSkew(squish.Skew.X * skewAmount, squish.Skew.Y * skewAmount);
                    }
                }



                if (time >= 1)
                {
                    e.RemoveSquish();
                    e.RemoveScale();
                }
            }
        }
    }
}
