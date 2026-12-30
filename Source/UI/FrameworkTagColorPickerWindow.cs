using System;
using Lilly.Framework.Tags;

namespace Lilly.Framework.UI
{
    /// <summary>
    /// Backward-compatible tag color picker API. The shared Framework color
    /// picker provides the HSV wheel, brightness slider, presets, and hex input.
    /// </summary>
    public sealed class FrameworkTagColorPickerWindow : FrameworkColorPickerWindow
    {
        public FrameworkTagColorPickerWindow(
            string initialColorHex,
            Action<string> onColorSelected)
            : base(
                initialColorHex,
                onColorSelected,
                FrameworkTagColorUtility.Palette,
                "LillyFramework_TagColorPickerTitle")
        {
        }
    }
}