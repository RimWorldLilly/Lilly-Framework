using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Verse;

namespace Lilly.Framework.Application
{
    /// <summary>
    /// Stores individual host-owned IExposable presets as named XML files.
    /// Presets are scoped by PackageId and collection name and do not require a target Def.
    /// </summary>
    public static class PresetStorageUtility
    {
        private const string RootFolderName = "LillyFramework";
        private const string PresetsFolderName = "Presets";
        private const string DefaultCollectionName = "General";
        private const string SaveRootName = "PresetBlock";
        private const string ValueNodeName = "Preset";

        /// <summary>
        /// Lists preset names in a host-owned collection.
        /// </summary>
        public static List<string> GetPresetNames(
            string packageId,
            string collectionName = DefaultCollectionName)
        {
            string directory = GetCollectionDirectory(packageId, collectionName);
            if (!Directory.Exists(directory))
                return new List<string>();

            return Directory.GetFiles(directory, "*.xml", SearchOption.TopDirectoryOnly)
                .Select(Path.GetFileNameWithoutExtension)
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        /// <summary>
        /// Checks whether a named preset exists in the specified host collection.
        /// </summary>
        public static bool Exists(
            string packageId,
            string collectionName,
            string presetName)
        {
            return File.Exists(GetPresetPath(packageId, collectionName, presetName));
        }

        /// <summary>
        /// Saves an individual IExposable preset. Existing files are protected unless overwrite is true.
        /// The temporary file is written in the same directory and moved into place after serialization.
        /// </summary>
        /// <returns>The sanitized preset name used as the file name.</returns>
        public static string Save<T>(
            string packageId,
            string collectionName,
            string requestedName,
            T preset,
            bool overwrite = false)
            where T : class, IExposable
        {
            if (preset == null)
                throw new ArgumentNullException(nameof(preset));

            string safeName = SanitizeName(requestedName, nameof(requestedName));
            string directory = GetCollectionDirectory(packageId, collectionName);
            Directory.CreateDirectory(directory);

            string destinationPath = Path.Combine(directory, safeName + ".xml");
            if (!overwrite && File.Exists(destinationPath))
                throw new IOException("A preset with the requested name already exists.");

            string temporaryPath = Path.Combine(
                directory,
                "." + safeName + "." + Guid.NewGuid().ToString("N") + ".tmp");

            try
            {
                Scribe.saver.InitSaving(temporaryPath, SaveRootName);
                try
                {
                    T value = preset;
                    Scribe_Deep.Look(ref value, ValueNodeName, Array.Empty<object>());
                }
                finally
                {
                    Scribe.saver.FinalizeSaving();
                }

                File.Move(temporaryPath, destinationPath, overwrite);
                return safeName;
            }
            finally
            {
                try
                {
                    if (File.Exists(temporaryPath))
                        File.Delete(temporaryPath);
                }
                catch
                {
                    // Preserve the serialization or move exception if temporary cleanup fails.
                }
            }
        }

        /// <summary>
        /// Loads a named preset into a new instance. The model's ExposeData / PostLoadInit
        /// implementation remains responsible for its own schema defaults and migrations.
        /// </summary>
        public static T Load<T>(
            string packageId,
            string collectionName,
            string presetName)
            where T : class, IExposable, new()
        {
            string path = GetPresetPath(packageId, collectionName, presetName);
            if (!File.Exists(path))
                throw new FileNotFoundException("Preset file was not found.", path);

            T preset = null;
            Scribe.loader.InitLoading(path);
            try
            {
                Scribe_Deep.Look(ref preset, ValueNodeName, Array.Empty<object>());
            }
            finally
            {
                Scribe.loader.FinalizeLoading();
            }

            if (preset == null)
                throw new InvalidDataException("The preset file did not contain a readable preset object.");

            return preset;
        }

        /// <summary>
        /// Deletes a named preset. Returns false when the file does not exist.
        /// </summary>
        public static bool Delete(
            string packageId,
            string collectionName,
            string presetName)
        {
            string path = GetPresetPath(packageId, collectionName, presetName);
            if (!File.Exists(path))
                return false;

            File.Delete(path);
            return true;
        }

        /// <summary>
        /// Renames a preset within the same collection.
        /// If overwrite is true, an existing destination preset is replaced.
        /// Returns false when the source preset does not exist.
        /// </summary>
        public static bool Rename(
            string packageId,
            string collectionName,
            string currentName,
            string requestedNewName,
            bool overwrite = false)
        {
            string sourcePath = GetPresetPath(packageId, collectionName, currentName);
            if (!File.Exists(sourcePath))
                return false;

            string newName = SanitizeName(requestedNewName, nameof(requestedNewName));
            string destinationPath = GetPresetPath(packageId, collectionName, newName);

            StringComparison pathComparison = OperatingSystem.IsWindows()
                ? StringComparison.OrdinalIgnoreCase
                : StringComparison.Ordinal;
            if (string.Equals(
                Path.GetFullPath(sourcePath),
                Path.GetFullPath(destinationPath),
                pathComparison))
            {
                return true;
            }

            if (!overwrite && File.Exists(destinationPath))
                throw new IOException("A preset with the requested name already exists.");

            File.Move(sourcePath, destinationPath, overwrite);
            return true;
        }

        private static string GetPresetPath(
            string packageId,
            string collectionName,
            string presetName)
        {
            string directory = GetCollectionDirectory(packageId, collectionName);
            string safeName = SanitizeName(presetName, nameof(presetName));
            return Path.Combine(directory, safeName + ".xml");
        }

        private static string GetCollectionDirectory(string packageId, string collectionName)
        {
            string safePackageId = SanitizeName(packageId, nameof(packageId));
            string safeCollectionName = SanitizeName(collectionName, nameof(collectionName));
            return Path.Combine(
                GenFilePaths.ConfigFolderPath,
                RootFolderName,
                safePackageId,
                PresetsFolderName,
                safeCollectionName);
        }

        private static string SanitizeName(string value, string parameterName)
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("A PackageId, collection name, or preset name is required.",
                    parameterName);

            string safe = GenText.SanitizeFilename(value.Trim());
            if (string.IsNullOrWhiteSpace(safe) || safe == "." || safe == "..")
                throw new ArgumentException("The value contains no valid filename characters.",
                    parameterName);

            return safe;
        }
    }
}
