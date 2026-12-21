using Bang.Components;
using Murder.Attributes;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;

namespace Murder.Components.Graphics;

public readonly struct TaperComponent : IComponent
{
    [Slider(-1, 1)]
    public readonly Vector2 Taper = Vector2.Zero;

    public TaperComponent(Vector2 taper)
    {
        Taper = taper;
    }
}
