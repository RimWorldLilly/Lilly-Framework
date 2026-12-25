using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using RimWorld;

namespace Lilly.Framework.Storytellers
{
    /// <summary>
    /// Discovers, validates, resolves, and creates StorytellerCompProperties implementations.
    /// </summary>
    public static class StorytellerComponentUtility
    {
        private static List<Type> cachedPropertiesTypes;
        private static int cachedAssemblyCount = -1;

        /// <summary>
        /// Gets loadable StorytellerCompProperties types whose properties and compClass
        /// both have public parameterless constructors. Refresh after loading additional assemblies.
        /// </summary>
        public static IReadOnlyList<Type> GetAvailablePropertiesTypes(bool refresh = false)
        {
            Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
            if (!refresh
                && cachedPropertiesTypes != null
                && cachedAssemblyCount == assemblies.Length)
            {
                return cachedPropertiesTypes.AsReadOnly();
            }

            List<Type> result = new List<Type>();
            foreach (Assembly assembly in assemblies)
            {
                Type[] types;
                try
                {
                    types = assembly.GetTypes();
                }
                catch (ReflectionTypeLoadException exception)
                {
                    types = exception.Types;
                }
                catch
                {
                    continue;
                }

                if (types == null)
                    continue;

                foreach (Type type in types)
                {
                    if (type == null || !TryCreateProperties(type, out _, out _))
                        continue;

                    result.Add(type);
                }
            }

            cachedPropertiesTypes = result
                .Distinct()
                .OrderBy(GetDisplayName, StringComparer.OrdinalIgnoreCase)
                .ThenBy(type => type.AssemblyQualifiedName, StringComparer.Ordinal)
                .ToList();
            cachedAssemblyCount = assemblies.Length;
            return cachedPropertiesTypes.AsReadOnly();
        }

        /// <summary>
        /// Clears the discovered type cache. Call this after a host loads additional assemblies.
        /// </summary>
        public static void InvalidateCache()
        {
            cachedPropertiesTypes = null;
            cachedAssemblyCount = -1;
        }

        /// <summary>
        /// Validates a StorytellerCompProperties type and creates a default instance.
        /// </summary>
        public static bool TryCreateProperties(
            Type propertiesType,
            out StorytellerCompProperties properties,
            out string error)
        {
            properties = null;
            error = null;

            if (propertiesType == null
                || propertiesType == typeof(StorytellerCompProperties)
                || !typeof(StorytellerCompProperties).IsAssignableFrom(propertiesType)
                || propertiesType.IsAbstract
                || propertiesType.ContainsGenericParameters)
            {
                error = "The selected type is not a concrete StorytellerCompProperties type.";
                return false;
            }

            if (propertiesType.GetConstructor(Type.EmptyTypes) == null)
            {
                error = "The StorytellerCompProperties type has no public parameterless constructor.";
                return false;
            }

            try
            {
                properties = (StorytellerCompProperties)Activator.CreateInstance(propertiesType);
            }
            catch (Exception exception)
            {
                error = "Could not create " + propertiesType.FullName + ": " + exception.Message;
                return false;
            }

            Type compType = properties.compClass;
            if (compType == null
                || !typeof(StorytellerComp).IsAssignableFrom(compType)
                || compType.IsAbstract
                || compType.ContainsGenericParameters
                || compType.GetConstructor(Type.EmptyTypes) == null)
            {
                properties = null;
                error = "The properties type does not reference a concrete StorytellerComp with a public parameterless constructor.";
                return false;
            }

            return true;
        }

        /// <summary>
        /// Resolves an assembly-qualified type name, with a fallback search by full type name.
        /// </summary>
        public static bool TryResolvePropertiesType(string typeName, out Type propertiesType)
        {
            propertiesType = null;
            if (string.IsNullOrWhiteSpace(typeName))
                return false;

            Type resolved = Type.GetType(typeName, false);
            if (resolved == null)
            {
                string fullName = typeName.Split(',')[0].Trim();
                foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
                {
                    resolved = assembly.GetType(fullName, false);
                    if (resolved != null)
                        break;
                }
            }

            if (resolved == null
                || !typeof(StorytellerCompProperties).IsAssignableFrom(resolved)
                || resolved.IsAbstract
                || resolved.GetConstructor(Type.EmptyTypes) == null)
            {
                return false;
            }

            propertiesType = resolved;
            return true;
        }

        /// <summary>
        /// Creates a display label from a StorytellerCompProperties class name.
        /// </summary>
        public static string GetDisplayName(Type propertiesType)
        {
            if (propertiesType == null)
                return "Unknown storyteller component";

            string name = propertiesType.Name;
            const string prefix = "StorytellerCompProperties_";
            if (name.StartsWith(prefix, StringComparison.Ordinal))
                name = name.Substring(prefix.Length);
            else if (name.StartsWith("StorytellerCompProperties", StringComparison.Ordinal))
                name = name.Substring("StorytellerCompProperties".Length).TrimStart('_');

            return string.Join(" ",
                name.Split(new[] { '_' }, StringSplitOptions.RemoveEmptyEntries));
        }

        /// <summary>
        /// Returns an assembly-qualified type name suitable for persistence.
        /// </summary>
        public static string GetPersistentTypeName(Type propertiesType)
        {
            return propertiesType?.AssemblyQualifiedName ?? propertiesType?.FullName;
        }
    }
}
