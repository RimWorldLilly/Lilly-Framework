using System.Collections.Generic;
using RimWorld;
using Verse;

namespace Lilly.Framework.Defs
{
    public sealed class EquipmentStatFactorsExtension : DefModExtension
    {
        public List<StatModifier> StatFactors = new List<StatModifier>();
    }
}