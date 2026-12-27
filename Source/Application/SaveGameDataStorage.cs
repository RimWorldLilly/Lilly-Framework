using System;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace Lilly.Framework.Application
{
    /// <summary>One host-owned IExposable value stored inside the active game save.</summary>
    public sealed class FrameworkSaveGameDataEntry : IExposable
    {
        public string PackageId;
        public string CollectionName;
        public string Key;
        public IExposable Data;

        public FrameworkSaveGameDataEntry() { }

        public FrameworkSaveGameDataEntry(string packageId, string collectionName, string key, IExposable data)
        {
            PackageId = packageId;
            CollectionName = collectionName;
            Key = key;
            Data = data;
        }

        public void ExposeData()
        {
            Scribe_Values.Look(ref PackageId, "packageId", string.Empty);
            Scribe_Values.Look(ref CollectionName, "collectionName", string.Empty);
            Scribe_Values.Look(ref Key, "key", string.Empty);
            Scribe_Deep.Look(ref Data, "data");
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                PackageId ??= string.Empty;
                CollectionName ??= string.Empty;
                Key ??= string.Empty;
            }
        }
    }

    /// <summary>
    /// GameComponent-backed data store. RimWorld serializes this component with its owning .rws save.
    /// </summary>
    public sealed class FrameworkSaveGameDataComponent : GameComponent
    {
        private List<FrameworkSaveGameDataEntry> entries = new List<FrameworkSaveGameDataEntry>();

        public FrameworkSaveGameDataComponent(Game game) { }

        internal List<FrameworkSaveGameDataEntry> Entries => entries;

        internal FrameworkSaveGameDataEntry FindEntry(string packageId, string collectionName, string key)
        {
            return entries.FirstOrDefault(entry => entry != null
                && string.Equals(entry.PackageId, packageId, StringComparison.Ordinal)
                && string.Equals(entry.CollectionName, collectionName, StringComparison.Ordinal)
                && string.Equals(entry.Key, key, StringComparison.Ordinal));
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref entries, "lillyFrameworkSaveGameData", LookMode.Deep);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
                EnsureDefaults();
        }

        private void EnsureDefaults()
        {
            entries ??= new List<FrameworkSaveGameDataEntry>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            for (int i = entries.Count - 1; i >= 0; i--)
            {
                FrameworkSaveGameDataEntry entry = entries[i];
                if (entry == null)
                {
                    entries.RemoveAt(i);
                    continue;
                }

                entry.PackageId = (entry.PackageId ?? string.Empty).Trim();
                entry.CollectionName = (entry.CollectionName ?? string.Empty).Trim();
                entry.Key = (entry.Key ?? string.Empty).Trim();
                if (entry.PackageId.Length == 0 || entry.CollectionName.Length == 0
                    || entry.Key.Length == 0 || entry.Data == null)
                {
                    entries.RemoveAt(i);
                    continue;
                }

                string identity = entry.PackageId.Length + ":" + entry.PackageId
                    + entry.CollectionName.Length + ":" + entry.CollectionName
                    + entry.Key.Length + ":" + entry.Key;
                if (!seen.Add(identity))
                    entries.RemoveAt(i);
            }
        }
    }

    /// <summary>
    /// Stores named IExposable values in the active game's save, not in the user's Config folder.
    /// Changes are written to disk by the next normal save or autosave.
    /// </summary>
    public static class SaveGameDataStorage
    {
        public static bool HasActiveGame => Current.Game != null;

        public static void Save<T>(string packageId, string collectionName, string key, T data)
            where T : class, IExposable
        {
            Save(CurrentGame(), packageId, collectionName, key, data);
        }

        public static void Save<T>(Game game, string packageId, string collectionName, string key, T data)
            where T : class, IExposable
        {
            if (data == null)
                throw new ArgumentNullException(nameof(data));

            string package = ValidateIdentity(packageId, nameof(packageId));
            string collection = ValidateIdentity(collectionName, nameof(collectionName));
            string entryKey = ValidateIdentity(key, nameof(key));
            FrameworkSaveGameDataComponent component = GetComponent(game);
            FrameworkSaveGameDataEntry entry = component.FindEntry(package, collection, entryKey);
            if (entry == null)
                component.Entries.Add(new FrameworkSaveGameDataEntry(package, collection, entryKey, data));
            else
                entry.Data = data;
        }

        public static bool TryLoad<T>(string packageId, string collectionName, string key, out T data)
            where T : class, IExposable
        {
            return TryLoad(CurrentGame(), packageId, collectionName, key, out data);
        }

        public static bool TryLoad<T>(Game game, string packageId, string collectionName, string key, out T data)
            where T : class, IExposable
        {
            string package = ValidateIdentity(packageId, nameof(packageId));
            string collection = ValidateIdentity(collectionName, nameof(collectionName));
            string entryKey = ValidateIdentity(key, nameof(key));
            FrameworkSaveGameDataEntry entry = GetComponent(game).FindEntry(package, collection, entryKey);
            if (entry == null)
            {
                data = null;
                return false;
            }

            data = entry.Data as T;
            if (data == null)
            {
                string storedType = entry.Data?.GetType().FullName ?? "null";
                throw new InvalidOperationException("Save-game data type mismatch for "
                    + package + "/" + collection + "/" + entryKey
                    + ". Stored type: " + storedType + "; requested type: " + typeof(T).FullName + ".");
            }
            return true;
        }

        public static T Load<T>(string packageId, string collectionName, string key)
            where T : class, IExposable
        {
            if (TryLoad(packageId, collectionName, key, out T data))
                return data;
            throw new KeyNotFoundException("Save-game data was not found: "
                + packageId + "/" + collectionName + "/" + key);
        }

        public static bool Delete(string packageId, string collectionName, string key)
        {
            string package = ValidateIdentity(packageId, nameof(packageId));
            string collection = ValidateIdentity(collectionName, nameof(collectionName));
            string entryKey = ValidateIdentity(key, nameof(key));
            FrameworkSaveGameDataComponent component = GetComponent(CurrentGame());
            FrameworkSaveGameDataEntry entry = component.FindEntry(package, collection, entryKey);
            return entry != null && component.Entries.Remove(entry);
        }

        public static List<string> GetKeys(string packageId, string collectionName)
        {
            string package = ValidateIdentity(packageId, nameof(packageId));
            string collection = ValidateIdentity(collectionName, nameof(collectionName));
            return GetComponent(CurrentGame()).Entries
                .Where(entry => entry != null
                    && string.Equals(entry.PackageId, package, StringComparison.Ordinal)
                    && string.Equals(entry.CollectionName, collection, StringComparison.Ordinal))
                .Select(entry => entry.Key)
                .Where(key => !string.IsNullOrWhiteSpace(key))
                .OrderBy(key => key, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        /// <summary>
        /// Lists PackageIds that own the specified collection/key in the active save.
        /// This supports discovery of shared framework data stored by other mods.
        /// </summary>
        public static List<string> GetPackageIds(string collectionName, string key)
        {
            string collection = ValidateIdentity(collectionName, nameof(collectionName));
            string entryKey = ValidateIdentity(key, nameof(key));
            return GetComponent(CurrentGame()).Entries
                .Where(entry => entry != null
                    && string.Equals(entry.CollectionName, collection, StringComparison.Ordinal)
                    && string.Equals(entry.Key, entryKey, StringComparison.Ordinal))
                .Select(entry => entry.PackageId)
                .Where(package => !string.IsNullOrWhiteSpace(package))
                .Distinct(StringComparer.Ordinal)
                .OrderBy(package => package, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        private static Game CurrentGame()
        {
            if (Current.Game == null)
                throw new InvalidOperationException(
                    "SaveGameDataStorage requires an active game. Use PresetStorageUtility for Config storage.");
            return Current.Game;
        }

        private static FrameworkSaveGameDataComponent GetComponent(Game game)
        {
            if (game == null)
                throw new ArgumentNullException(nameof(game));
            FrameworkSaveGameDataComponent component = game.GetComponent<FrameworkSaveGameDataComponent>();
            if (component == null)
                throw new InvalidOperationException("FrameworkSaveGameDataComponent was not created for this game.");
            return component;
        }

        private static string ValidateIdentity(string value, string parameterName)
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("A non-empty PackageId, collection name, and key are required.", parameterName);
            return value.Trim();
        }
    }
}
