using Bang.Components;
using Murder.Attributes;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;

namespace Murder.Components.Graphics;

public readonly struct SkewComponent : IComponent
{
    [Slider(-1, 1)]
    public readonly Vector2 Skew;

    public SkewComponent(float x, float y)
    {
        Skew = new Vector2(x, y);
    }
}
