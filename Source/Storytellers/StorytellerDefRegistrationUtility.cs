using System;
using System.Reflection;
using RimWorld;
using Verse;

namespace Lilly.Framework.Storytellers
{
    /// <summary>
    /// Registers and unregisters runtime StorytellerDef clones in DefDatabase.
    /// The host remains responsible for clone data, profile persistence, naming, and ordering.
    /// </summary>
    public static class StorytellerDefRegistrationUtility
    {
        private static readonly MethodInfo RemoveMethod =
            typeof(DefDatabase<StorytellerDef>).GetMethod(
                "Remove",
                BindingFlags.NonPublic | BindingFlags.Static,
                null,
                new[] { typeof(StorytellerDef) },
                null);

        /// <summary>
        /// Applies metadata to an already registered storyteller definition.
        /// Null label/description values leave the current values unchanged.
        /// </summary>
        public static void ApplyMetadata(
            StorytellerDef def,
            string label,
            string description,
            bool visible,
            int? listOrder = null)
        {
            if (def == null)
                return;

            if (label != null)
                def.label = label;
            if (description != null)
                def.description = description;

            def.listVisible = visible;
            if (listOrder.HasValue)
                def.listOrder = listOrder.Value;

            def.ClearCachedData();
        }

        /// <summary>
        /// Registers a fully configured clone under a new DefName and resolves its references.
        /// Does not clone the source or generate a name for the caller.
        /// </summary>
        public static bool TryRegisterClone(
            StorytellerDef clone,
            string customDefName,
            string label,
            string description,
            bool visible,
            int listOrder,
            out string error)
        {
            error = null;
            if (clone == null || string.IsNullOrWhiteSpace(customDefName))
            {
                error = "A storyteller clone and a non-empty custom DefName are required.";
                return false;
            }

            if (DefDatabase<StorytellerDef>.GetNamedSilentFail(customDefName) != null)
            {
                error = "A StorytellerDef with this DefName is already registered: " + customDefName;
                return false;
            }

            clone.defName = customDefName;
            ApplyMetadata(clone, label, description, visible, listOrder);
            clone.ResolveDefNameHash();
            clone.ClearCachedData();

            bool added = false;
            try
            {
                DefDatabase<StorytellerDef>.Add(clone);
                added = true;
                clone.ResolveReferences();
                return true;
            }
            catch (Exception exception)
            {
                error = "Could not register StorytellerDef '" + customDefName + "': "
                    + exception.Message;

                if (added && RemoveMethod != null)
                {
                    try
                    {
                        clone.ClearCachedData();
                        RemoveMethod.Invoke(null, new object[] { clone });
                    }
                    catch (Exception cleanupException)
                    {
                        error += " Cleanup also failed: " + cleanupException.Message;
                    }
                }

                return false;
            }
        }

        /// <summary>
        /// Removes a previously registered runtime storyteller clone.
        /// </summary>
        public static bool TryUnregisterClone(
            StorytellerDef clone,
            out string error)
        {
            error = null;
            if (clone == null)
            {
                error = "The StorytellerDef clone is null.";
                return false;
            }

            if (RemoveMethod == null)
            {
                error = "DefDatabase<StorytellerDef>.Remove is unavailable in this game version.";
                return false;
            }

            try
            {
                clone.ClearCachedData();
                RemoveMethod.Invoke(null, new object[] { clone });
                return true;
            }
            catch (Exception exception)
            {
                error = "Could not unregister StorytellerDef '" + clone.defName + "': "
                    + exception.Message;
                return false;
            }
        }

        /// <summary>
        /// Finds and removes a registered runtime storyteller clone by DefName.
        /// Missing names are treated as already unregistered.
        /// </summary>
        public static bool TryUnregisterClone(string customDefName, out string error)
        {
            StorytellerDef clone = string.IsNullOrWhiteSpace(customDefName)
                ? null
                : DefDatabase<StorytellerDef>.GetNamedSilentFail(customDefName);

            if (clone == null)
            {
                error = null;
                return true;
            }

            return TryUnregisterClone(clone, out error);
        }
    }
}
