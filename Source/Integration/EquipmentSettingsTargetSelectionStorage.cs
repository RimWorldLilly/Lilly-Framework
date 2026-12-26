using System;
using System.Collections.Generic;
using System.Linq;
using Lilly.Framework.Application;
using Verse;

namespace Lilly.Framework.Integration
{
    /// <summary>
    /// Persistent selection state for the common equipment-settings TargetPicker.
    /// Selected and known Def identities are stored independently so an empty selection
    /// remains intentional and newly added Defs can still inherit the initial select-all behavior.
    /// </summary>
    public sealed class EquipmentTargetSelectionSnapshot : IExposable
    {
        public List<string> SelectedDefKeys = new List<string>();
        public List<string> KnownDefKeys = new List<string>();

        public void EnsureDefaults()
        {
            SelectedDefKeys = Normalize(SelectedDefKeys);
            KnownDefKeys = Normalize(KnownDefKeys);
            foreach (string selectedKey in SelectedDefKeys)
            {
                if (!KnownDefKeys.Contains(selectedKey))
                    KnownDefKeys.Add(selectedKey);
            }
            KnownDefKeys = Normalize(KnownDefKeys);
        }

        public void ExposeData()
        {
            Scribe_Collections.Look(ref SelectedDefKeys, "selectedDefKeys", LookMode.Value);
            Scribe_Collections.Look(ref KnownDefKeys, "knownDefKeys", LookMode.Value);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
                EnsureDefaults();
        }

        private static List<string> Normalize(IEnumerable<string> values)
        {
            return (values ?? Enumerable.Empty<string>())
                .Where(value => !string.IsNullOrWhiteSpace(value))
                .Select(value => value.Trim())
                .Distinct(StringComparer.Ordinal)
                .OrderBy(value => value, StringComparer.Ordinal)
                .ToList();
        }
    }

    /// <summary>
    /// Saves TargetPicker selection per active game. When opened from the main menu,
    /// selection is retained for the current application session.
    /// </summary>
    public static class EquipmentSettingsTargetSelectionStorage
    {
        private const string CollectionName = "EquipmentSettings";
        private const string StorageKey = "TargetSelection";
        private static readonly Dictionary<string, EquipmentTargetSelectionSnapshot> SessionSnapshots =
            new Dictionary<string, EquipmentTargetSelectionSnapshot>(StringComparer.Ordinal);

        public static bool TryLoad(
            IEquipmentSettingsHost host,
            out EquipmentTargetSelectionSnapshot snapshot)
        {
            snapshot = null;
            string packageId = GetPackageId(host);
            if (packageId == null)
                return false;

            if (Current.Game != null)
            {
                if (!SaveGameDataStorage.TryLoad(
                    packageId, CollectionName, StorageKey, out snapshot))
                    return false;

                snapshot.EnsureDefaults();
                SessionSnapshots[packageId] = Clone(snapshot);
                return true;
            }

            if (!SessionSnapshots.TryGetValue(packageId, out EquipmentTargetSelectionSnapshot cached))
                return false;

            snapshot = Clone(cached);
            snapshot.EnsureDefaults();
            return true;
        }

        public static void Save(
            IEquipmentSettingsHost host,
            EquipmentTargetSelectionSnapshot snapshot)
        {
            string packageId = GetPackageId(host);
            if (packageId == null)
                return;
            if (snapshot == null)
                throw new ArgumentNullException(nameof(snapshot));

            snapshot.EnsureDefaults();
            if (Current.Game != null)
                SaveGameDataStorage.Save(packageId, CollectionName, StorageKey, snapshot);

            SessionSnapshots[packageId] = Clone(snapshot);
        }

        private static string GetPackageId(IEquipmentSettingsHost host)
        {
            string packageId = host?.Content?.PackageId;
            return string.IsNullOrWhiteSpace(packageId)
                ? null
                : packageId.Trim().ToLowerInvariant();
        }

        private static EquipmentTargetSelectionSnapshot Clone(
            EquipmentTargetSelectionSnapshot source)
        {
            return new EquipmentTargetSelectionSnapshot
            {
                SelectedDefKeys = new List<string>(source?.SelectedDefKeys ?? new List<string>()),
                KnownDefKeys = new List<string>(source?.KnownDefKeys ?? new List<string>())
            };
        }
    }
}
