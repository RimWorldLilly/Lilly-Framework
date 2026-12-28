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
    /// Optional separate candidate set for the common TargetPicker.
    /// Implement this when preset assignments target definitions different from those edited by settings tabs.
    /// </summary>
    public interface IEquipmentSettingsTargetPickerProvider
    {
        IEnumerable<ThingDef> GetTargetPickerTargets();

        /// <summary>
        /// Whether new picker candidates are selected automatically on first use
        /// and when a new Def becomes available.
        /// </summary>
        bool SelectAllTargetsByDefault { get; }
    }

    /// <summary>
    /// Optional provider for TargetPicker candidates that must remain selected.
    /// Use this for definitions whose existing components must stay enabled.
    /// </summary>
    public interface IEquipmentSettingsTargetPickerRequiredSelectionProvider
    {
        IEnumerable<ThingDef> GetRequiredTargetPickerTargets();
    }

    /// <summary>
    /// Optional host-owned worktables to include in the common Recipe Worktables list.
    /// </summary>
    public interface IEquipmentSettingsWorktableProvider
    {
        IEnumerable<ThingDef> GetAdditionalWorktables();
    }

    /// <summary>Optional callbacks for host-owned editor state tied to one settings-window session.</summary>
    public interface IEquipmentSettingsWindowLifecycleHost
    {
        void OnEquipmentSettingsWindowOpened();
        void OnEquipmentSettingsWindowClosing();
    }

    /// <summary>Optional interface for hosts that can restore original runtime Def snapshots.</summary>
    public interface IEquipmentSettingsApplyCancellationHost
    {
        bool HasAppliedChanges { get; }
        int CancelAppliedChanges();
    }

    /// <summary>Optional interface for hosts that support per-tab application.</summary>
    public interface IEquipmentSettingsTabApplyHost
    {
        void ApplyTargetsForTab(IReadOnlyList<ThingDef> targets, string tabId);
        void ApplyTargetsForEnabledTabs(IReadOnlyList<ThingDef> targets);
    }

    /// <summary>
    /// Base for in-place modification hosts. It restores the original Def snapshot before every apply.
    /// Override ApplyTargets for cloned Defs or custom recipe-generation workflows.
    /// </summary>
    public abstract class EquipmentSettingsHostBase : IEquipmentSettingsHost, IEquipmentSettingsTabApplyHost, IEquipmentSettingsApplyCancellationHost
    {
        private readonly HashSet<ThingDef> previouslyAppliedTargets = new HashSet<ThingDef>();
        private readonly Dictionary<ThingDef, EquipmentSettingsFeatures> appliedFeaturesByTarget =
            new Dictionary<ThingDef, EquipmentSettingsFeatures>();
        private string applyingSingleTabId;

        public abstract string WindowTitle { get; }
        public abstract ModContentPack Content { get; }
        public abstract EquipmentSettingsProfile Profile { get; }
        public abstract EquipmentSettingsFeatures EnabledFeatures { get; }
        public abstract IEnumerable<ThingDef> GetTargets();

        public virtual IEnumerable<EquipmentSettingsTab> GetCustomTabs()
        {
            return Enumerable.Empty<EquipmentSettingsTab>();
        }

        public bool HasAppliedChanges => previouslyAppliedTargets.Count > 0;

        /// <summary>
        /// Restores every target modified through this base host to its original runtime snapshot.
        /// The settings profile is deliberately left unchanged so the user can edit and re-apply it.
        /// </summary>
        public virtual int CancelAppliedChanges()
        {
            List<ThingDef> targets = previouslyAppliedTargets
                .Where(target => target != null).ToList();
            int restoredCount = 0;

            foreach (ThingDef target in targets)
            {
                if (EquipmentDefSnapshotManager.Restore(target))
                {
                    EquipmentSettingsApplier.SynchronizeImpliedRecipes(target);
                    restoredCount++;
                }

                previouslyAppliedTargets.Remove(target);
                appliedFeaturesByTarget.Remove(target);
            }

            EquipmentSettingsApplier.RefreshSharedCaches(targets);
            return restoredCount;
        }

        public void ApplyTargetsForTab(IReadOnlyList<ThingDef> targets, string tabId)
        {
            if (EquipmentSettingsFeatureUtility.GetFeatureForTab(tabId) == EquipmentSettingsFeatures.None)
                return;

            string previousTabId = applyingSingleTabId;
            applyingSingleTabId = tabId;
            try
            {
                // Route through the virtual method so consumer hosts' existing ApplyTargets
                // overrides and their extra lifecycle work are preserved.
                ApplyTargets(targets);
            }
            finally
            {
                applyingSingleTabId = previousTabId;
            }
        }

        public void ApplyTargetsForEnabledTabs(IReadOnlyList<ThingDef> targets)
        {
            string previousTabId = applyingSingleTabId;
            applyingSingleTabId = null;
            try
            {
                ApplyTargets(targets);
            }
            finally
            {
                applyingSingleTabId = previousTabId;
            }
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
                appliedFeaturesByTarget.Remove(removed);
            }

            var results = new List<EquipmentSettingsApplyResult>();
            foreach (ThingDef target in currentTargets)
            {
                EquipmentSettingsProfile targetProfile = GetProfileForTarget(target) ?? Profile;
                if (targetProfile == null)
                    continue;
                targetProfile.EnsureDefaults();

                EquipmentSettingsFeatures applyFeatures;
                if (!string.IsNullOrWhiteSpace(applyingSingleTabId))
                {
                    appliedFeaturesByTarget.TryGetValue(
                        target, out EquipmentSettingsFeatures previouslyAppliedFeatures);
                    applyFeatures = previouslyAppliedFeatures
                        | EquipmentSettingsFeatureUtility.GetFeatureForTab(applyingSingleTabId);
                    applyFeatures &= EnabledFeatures;
                }
                else
                {
                    applyFeatures = targetProfile.GetEnabledFeatures(EnabledFeatures);
                }

                if ((applyFeatures & EquipmentSettingsFeatures.ApparelLayers) != 0)
                    EquipmentApparelLayerManager.RegisterAll(targetProfile.CustomApparelLayers, Content);
                EquipmentDefSnapshotManager.Capture(target);
                EquipmentDefSnapshotManager.Restore(target);
                results.Add(EquipmentSettingsApplier.Apply(
                    target, targetProfile, Content, true, applyFeatures));
                appliedFeaturesByTarget[target] = applyFeatures;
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