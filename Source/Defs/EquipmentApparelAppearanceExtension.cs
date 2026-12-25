using Verse;

namespace Lilly.Framework.Defs
{
    /// <summary>
    /// Per-apparel rendering policy consumed by the framework body-render patch.
    /// </summary>
    public sealed class EquipmentApparelAppearanceExtension : DefModExtension
    {
        public bool HideBaseBodyWhenWorn;
    }
}
