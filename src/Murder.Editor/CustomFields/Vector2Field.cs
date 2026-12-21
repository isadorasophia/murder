using ImGuiNET;
using Murder.Attributes;
using Murder.Editor.ImGuiExtended;
using Murder.Editor.Reflection;
using Murder.Utilities;
using System.Numerics;

namespace Murder.Editor.CustomFields
{
    [CustomFieldOf(typeof(Vector2))]
    internal class Vector2SysField : CustomField
    {
        public override (bool modified, object? result) ProcessInput(EditorMember member, object? fieldValue)
        {
            Vector2 vector2 = (Vector2)fieldValue!;

            return ProcessInputImpl(member, vector2);
        }

        internal static (bool modified, Vector2 result) ProcessInputImpl(EditorMember member, Vector2 value)
        {
            if (member.IsReadOnly)
            {
                DrawReadOnly(value);
                return (false, value);
            }

            Vector2 original = value;

            AttributeExtensions.TryGetAttribute(member, out SliderAttribute? sliderAttribute);
            int buttonsCount = sliderAttribute != null ? 2 : 1;

            const char topLeftIcon = '\uf111';
            const char centerIcon = '';

            float availableWidth = ImGui.GetContentRegionAvail().X;
            float inputWidth = availableWidth;
            bool inlinePresets = false;

            // Measure the width of the buttons
            var style = ImGui.GetStyle();

            float buttonsWidth =
                ImGui.CalcTextSize(topLeftIcon.ToString()).X +
                ImGui.CalcTextSize(centerIcon.ToString()).X +
                style.FramePadding.X * 2 * buttonsCount +
                style.ItemSpacing.X * buttonsCount;

            inlinePresets = availableWidth - buttonsWidth >= ImGui.GetFrameHeight() * 4;

            if (inlinePresets)
            {
                inputWidth -= buttonsWidth;
            }

            ImGui.SetNextItemWidth(MathF.Max(1f, inputWidth));

            if (sliderAttribute != null)
            {
                ImGui.SliderFloat2(
                    "##value", ref value, sliderAttribute.Minimum, sliderAttribute.Maximum);
            }
            else
            {
                ImGui.DragFloat2("##value", ref value, 0.1f);
            }

            if (inlinePresets)
                ImGui.SameLine();

            if (ImGuiHelpers.IconButton(
                topLeftIcon, "Zero", tooltip: "Zero"))
            {
                value = Vector2.Zero;
            }

            ImGui.SameLine();

            if (sliderAttribute != null)
            {
                if (ImGuiHelpers.IconButton(
                    centerIcon, "Center", tooltip: "Center"))
                {
                    value = Calculator.Lerp(sliderAttribute.Minimum, sliderAttribute.Maximum, 0.5f) * Vector2.One;
                }
            }

            return (value != original, value);
        }
    }

    [CustomFieldOf(typeof(Microsoft.Xna.Framework.Vector2))]
    internal class Vector2XnaField : CustomField
    {
        public override (bool modified, object? result) ProcessInput(EditorMember member, object? fieldValue)
        {
            var vector2 = (Microsoft.Xna.Framework.Vector2)fieldValue!;

            var (fileChanged, sysVector2) = Vector2SysField.ProcessInputImpl(member, vector2.ToSysVector2());

            return (fileChanged, sysVector2.ToXnaVector2());
        }
    }

    // Old Core.Vector2 Editor
    //[CustomFieldOf(typeof(Vector2))]
    //internal class Vector2CoreField : CustomField
    //{
    //    public override (bool modified, object? result) ProcessInput(EditorMember member, object? fieldValue)
    //    {
    //        var vector2 = (Vector2)fieldValue!;

    //        var (fileChanged, sysVector2) = Vector2SysField.ProcessInputImpl(member, vector2);

    //        return (fileChanged, sysVector2.ToXnaVector2());
    //    }
    //}
}