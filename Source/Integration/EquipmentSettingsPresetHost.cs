using System;
using System.Collections.Generic;
using Lilly.Framework.Settings;
using Verse;

namespace Lilly.Framework.Integration
{
    public interface IEquipmentSettingsPresetLibraryHost : IEquipmentSettingsHost
    {
        EquipmentPresetLibrary PresetLibrary { get; }
        string ActivePresetId { get; set; }
    }

    /// <summary>
    /// Optional host base that resolves a different settings profile for each target Def.
    /// The host remains responsible for storing PresetLibrary in its own ModSettings.
    /// </summary>
    public abstract class EquipmentSettingsPresetHostBase : EquipmentSettingsHostBase, IEquipmentSettingsPresetLibraryHost
    {
        private readonly EquipmentSettingsProfile fallbackProfile = new EquipmentSettingsProfile();

        public abstract EquipmentPresetLibrary PresetLibrary { get; }

        public string ActivePresetId
        {
            get => PresetLibrary?.ActivePresetId;
            set
            {
                if (PresetLibrary == null)
                    return;
                PresetLibrary.ActivePresetId = value;
                PresetLibrary.EnsureDefaults();
            }
        }

        public override EquipmentSettingsProfile Profile
        {
            get
            {
                if (PresetLibrary == null)
                    return fallbackProfile;
                PresetLibrary.EnsureDefaults();
                return PresetLibrary.GetActivePreset()?.Profile ?? fallbackProfile;
            }
        }

        protected override EquipmentSettingsProfile GetProfileForTarget(ThingDef target)
        {
            if (PresetLibrary == null)
                return Profile;
            PresetLibrary.EnsureDefaults();
            return PresetLibrary.GetProfileForTarget(target) ?? Profile;
        }
    }
}
