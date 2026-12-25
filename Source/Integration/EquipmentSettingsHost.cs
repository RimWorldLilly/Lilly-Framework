using System;
using System.Collections.Generic;
using System.Linq;
using Lilly.Framework.Application;
using Lilly.Framework.Settings;
using Lilly.Framework.UI;
using Verse;

namespace Lilly.Framework.Integration
{
    public interface IEquipmentSettingsHost
    {
        string WindowTitle { get; }
        ModContentPack Content { get; }
        EquipmentSettingsProfile Profile { get; }
        EquipmentSettingsFeatures EnabledFeatures { get; }
        IEnumerable<ThingDef> GetTargets();
        IEnumerable<EquipmentSettingsTab> GetCustomTabs();
        void ApplyTargets(IReadOnlyList<ThingDef> targets);
        void WriteSettings();
    }

    /// <summary>
    /// Base for in-place modification hosts. It restores the original Def snapshot before every apply.
    /// Override ApplyTargets for cloned Defs or custom recipe-generation workflows.
    /// </summary>
    public abstract class EquipmentSettingsHostBase : IEquipmentSettingsHost
    {
        private readonly HashSet<ThingDef> previouslyAppliedTargets = new HashSet<ThingDef>();

        public abstract string WindowTitle { get; }
        public abstract ModContentPack Content { get; }
        public abstract EquipmentSettingsProfile Profile { get; }
        public abstract EquipmentSettingsFeatures EnabledFeatures { get; }
        public abstract IEnumerable<ThingDef> GetTargets();

        public virtual IEnumerable<EquipmentSettingsTab> GetCustomTabs()
        {
            return Enumerable.Empty<EquipmentSettingsTab>();
        }

        public virtual void ApplyTargets(IReadOnlyList<ThingDef> targets)
        {
            if (targets == null || Profile == null)
                return;

            Profile.EnsureDefaults();

            List<ThingDef> currentTargets = targets.Where(item => item != null).Distinct().ToList();
            var currentSet = new HashSet<ThingDef>(currentTargets);
            List<ThingDef> removedTargets = previouslyAppliedTargets
                .Where(target => !currentSet.Contains(target)).ToList();

            foreach (ThingDef removed in removedTargets)
            {
                if (EquipmentDefSnapshotManager.Restore(removed))
                    EquipmentSettingsApplier.SynchronizeImpliedRecipes(removed);
                previouslyAppliedTargets.Remove(removed);
            }

            var results = new List<EquipmentSettingsApplyResult>();
            foreach (ThingDef target in currentTargets)
            {
                EquipmentSettingsProfile targetProfile = GetProfileForTarget(target) ?? Profile;
                if (targetProfile == null)
                    continue;
                targetProfile.EnsureDefaults();
                if ((EnabledFeatures & EquipmentSettingsFeatures.ApparelLayers) != 0)
                    EquipmentApparelLayerManager.RegisterAll(targetProfile.CustomApparelLayers, Content);
                EquipmentDefSnapshotManager.Capture(target);
                EquipmentDefSnapshotManager.Restore(target);
                results.Add(EquipmentSettingsApplier.Apply(target, targetProfile, Content, true, EnabledFeatures));
                previouslyAppliedTargets.Add(target);
            }

            EquipmentSettingsApplier.RefreshSharedCaches(currentTargets.Concat(removedTargets));
            OnApplied(results);
        }

        /// <summary>Override to resolve target-specific profiles. The default uses the host's single Profile.</summary>
        protected virtual EquipmentSettingsProfile GetProfileForTarget(ThingDef target) => Profile;

        protected virtual void OnApplied(IReadOnlyList<EquipmentSettingsApplyResult> results) { }

        public abstract void WriteSettings();
    }
}