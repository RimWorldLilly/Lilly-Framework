using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Verse;

namespace Lilly.Framework.Application
{
    /// <summary>
    /// XML backup storage for any host-owned IExposable settings model.
    /// Paths are isolated by host PackageId under Config/LillyFramework.
    /// </summary>
    public static class EquipmentSettingsBackupManager
    {
        private static string GetDirectory(string packageId)
        {
            string safePackageId = SanitizeName(packageId);
            return Path.Combine(GenFilePaths.ConfigFolderPath, "LillyFramework", safePackageId);
        }

        public static List<string> GetBackupNames(string packageId)
        {
            string directory = GetDirectory(packageId);
            if (!Directory.Exists(directory))
                return new List<string>();
            return Directory.GetFiles(directory, "*.xml")
                .Select(Path.GetFileNameWithoutExtension)
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        public static string Save<T>(string packageId, string requestedName, T settings)
            where T : class, IExposable
        {
            if (settings == null)
                throw new ArgumentNullException(nameof(settings));
            string name = SanitizeName(requestedName);
            string directory = GetDirectory(packageId);
            Directory.CreateDirectory(directory);
            string path = Path.Combine(directory, name + ".xml");

            Scribe.saver.InitSaving(path, "SettingsBlock");
            try
            {
                T value = settings;
                Scribe_Deep.Look(ref value, "ModSettings", Array.Empty<object>());
            }
            finally
            {
                Scribe.saver.FinalizeSaving();
            }
            return name;
        }

        public static T Load<T>(string packageId, string name)
            where T : class, IExposable, new()
        {
            string safeName = SanitizeName(name);
            string path = Path.Combine(GetDirectory(packageId), safeName + ".xml");
            if (!File.Exists(path))
                throw new FileNotFoundException("Settings backup file was not found.", path);

            T settings = null;
            Scribe.loader.InitLoading(path);
            try
            {
                Scribe_Deep.Look(ref settings, "ModSettings", Array.Empty<object>());
            }
            finally
            {
                Scribe.loader.FinalizeLoading();
            }
            if (settings == null)
                throw new InvalidDataException("The settings backup did not contain a readable settings object.");
            return settings;
        }

        private static string SanitizeName(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("A backup name or PackageId is required.", nameof(value));
            string safe = GenText.SanitizeFilename(value.Trim());
            if (string.IsNullOrWhiteSpace(safe) || safe == "." || safe == "..")
                throw new ArgumentException("The backup name contains no valid filename characters.", nameof(value));
            return safe;
        }
    }
}
