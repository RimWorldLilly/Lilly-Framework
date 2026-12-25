using System.Collections.Generic;
using Verse;

namespace Lilly.Framework.Defs
{
    public sealed class EquipmentApparelLayerDrawOrderOverride
    {
        public string ApparelLayerDefName;
        public int DrawOrder;
    }

    public sealed class EquipmentApparelLayerDrawOrderExtension : DefModExtension
    {
        public List<EquipmentApparelLayerDrawOrderOverride> Overrides =
            new List<EquipmentApparelLayerDrawOrderOverride>();
    }
}