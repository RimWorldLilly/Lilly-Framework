using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using RimWorld;
using Verse;

namespace Lilly.Framework.Storytellers
{
    /// <summary>
    /// One editable scalar field discovered on a StorytellerDef or one of its component properties.
    /// </summary>
    public sealed class StorytellerEditableField
    {
        public string Path { get; }
        public string Name => Field.Name;
        public Type FieldType => Field.FieldType;
        public FieldInfo Field { get; }
        public object Target { get; }
        public object Value => Field.GetValue(Target);

        internal StorytellerEditableField(string path, FieldInfo field, object target)
        {
            Path = path;
            Field = field;
            Target = target;
        }
    }

    /// <summary>
    /// Discovers, formats, parses, persists, and applies scalar overrides for storyteller fields.
    /// Supported value types are bool, int, long, float, double, string, enum, and Def references.
    /// </summary>
    public static class StorytellerFieldOverrideUtility
    {
        private const BindingFlags InstanceFieldFlags =
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

        /// <summary>
        /// Discovers editable fields on the StorytellerDef and every current component.
        /// Component paths retain the def:Field and comp:Index:Field format used by existing profiles.
        /// </summary>
        public static IReadOnlyList<StorytellerEditableField> GetEditableFields(StorytellerDef def)
        {
            List<StorytellerEditableField> result = new List<StorytellerEditableField>();
            if (def == null)
                return result.AsReadOnly();

            AddFields(result, def, typeof(StorytellerDef), "def:");
            if (def.comps != null)
            {
                for (int i = 0; i < def.comps.Count; i++)
                {
                    StorytellerCompProperties component = def.comps[i];
                    if (component != null)
                        AddFields(result, component, component.GetType(), "comp:" + i + ":");
                }
            }

            return result.AsReadOnly();
        }

        /// <summary>
        /// Finds a field by name on the supplied type or one of its base types.
        /// </summary>
        public static FieldInfo FindField(Type type, string fieldName)
        {
            for (Type current = type;
                current != null && current != typeof(object) && current != typeof(Def);
                current = current.BaseType)
            {
                FieldInfo field = current.GetField(fieldName, InstanceFieldFlags);
                if (field != null)
                    return field;
            }

            return null;
        }

        /// <summary>
        /// Tests whether a field is safe for the built-in scalar override editor.
        /// Complex collections, curves, nested objects, readonly fields, and compClass are excluded.
        /// </summary>
        public static bool IsEditable(FieldInfo field)
        {
            if (field == null
                || field.IsStatic
                || field.IsInitOnly
                || Attribute.IsDefined(field, typeof(NonSerializedAttribute), true)
                || field.FieldType.IsPointer
                || Attribute.IsDefined(field, typeof(UnsavedAttribute), true)
                || field.Name == "compClass")
            {
                return false;
            }

            Type type = field.FieldType;
            return type == typeof(bool)
                || type == typeof(int)
                || type == typeof(long)
                || type == typeof(float)
                || type == typeof(double)
                || type == typeof(string)
                || type.IsEnum
                || typeof(Def).IsAssignableFrom(type);
        }

        /// <summary>
        /// Converts a field value to a culture-invariant string suitable for persisted overrides.
        /// </summary>
        public static string FormatValue(object value)
        {
            if (value == null)
                return string.Empty;

            if (value is Def def)
                return def.defName ?? string.Empty;

            if (value is IFormattable formattable)
                return formattable.ToString(null, CultureInfo.InvariantCulture);

            return value.ToString() ?? string.Empty;
        }

        /// <summary>
        /// Parses a persisted value for a supported field type.
        /// Empty Def values are parsed as null so a Def reference can be cleared.
        /// </summary>
        public static bool TryParseValue(Type type, string value, out object parsedValue)
        {
            parsedValue = null;
            if (type == null)
                return false;

            string text = value ?? string.Empty;
            if (type == typeof(string))
            {
                parsedValue = text;
                return true;
            }

            if (type == typeof(bool))
            {
                if (!bool.TryParse(text, out bool parsed))
                    return false;
                parsedValue = parsed;
                return true;
            }

            if (type == typeof(int))
            {
                if (!int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed))
                    return false;
                parsedValue = parsed;
                return true;
            }

            if (type == typeof(long))
            {
                if (!long.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out long parsed))
                    return false;
                parsedValue = parsed;
                return true;
            }

            if (type == typeof(float))
            {
                if (!float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out float parsed))
                    return false;
                parsedValue = parsed;
                return true;
            }

            if (type == typeof(double))
            {
                if (!double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double parsed))
                    return false;
                parsedValue = parsed;
                return true;
            }

            if (type.IsEnum)
            {
                try
                {
                    parsedValue = Enum.Parse(type, text, true);
                    return true;
                }
                catch
                {
                    return false;
                }
            }

            if (typeof(Def).IsAssignableFrom(type))
            {
                if (string.IsNullOrEmpty(text))
                {
                    parsedValue = null;
                    return true;
                }

                try
                {
                    MethodInfo method = typeof(DefDatabase<>).MakeGenericType(type).GetMethod(
                        "GetNamedSilentFail",
                        BindingFlags.Public | BindingFlags.Static,
                        null,
                        new[] { typeof(string) },
                        null);
                    if (method == null)
                        return false;

                    parsedValue = method.Invoke(null, new object[] { text });
                    return parsedValue != null;
                }
                catch
                {
                    parsedValue = null;
                    return false;
                }
            }

            return false;
        }

        /// <summary>
        /// Applies one saved def:Field or comp:Index:Field override to a cloned storyteller.
        /// </summary>
        public static bool TryApplyOverride(
            StorytellerDef def,
            string path,
            string value,
            out string error)
        {
            error = null;
            if (!TryResolveTargetAndField(def, path, out object target, out FieldInfo field, out error))
                return false;

            if (!IsEditable(field))
            {
                error = "The target field is not supported by the scalar storyteller editor.";
                return false;
            }

            if (!TryParseValue(field.FieldType, value, out object parsedValue))
            {
                error = "The saved value could not be parsed as " + field.FieldType.FullName + ".";
                return false;
            }

            try
            {
                field.SetValue(target, parsedValue);
                def.ClearCachedData();
                return true;
            }
            catch (Exception exception)
            {
                error = exception.Message;
                return false;
            }
        }

        /// <summary>
        /// Applies all overrides and returns a warning for each missing field or invalid value.
        /// </summary>
        public static IReadOnlyList<string> ApplyOverrides(
            StorytellerDef def,
            IEnumerable<StorytellerFieldOverride> overrides)
        {
            List<string> warnings = new List<string>();
            foreach (StorytellerFieldOverride item in overrides ?? Enumerable.Empty<StorytellerFieldOverride>())
            {
                if (item == null)
                    continue;

                if (!TryApplyOverride(def, item.path, item.value, out string error))
                    warnings.Add("Could not apply storyteller override '" + item.path + "': " + error);
            }

            return warnings.AsReadOnly();
        }

        /// <summary>
        /// Adds or updates an override without changing the host's surrounding profile object.
        /// </summary>
        public static bool SaveOverride(
            IList<StorytellerFieldOverride> overrides,
            string path,
            string value)
        {
            if (overrides == null || string.IsNullOrWhiteSpace(path))
                return false;

            StorytellerFieldOverride existing = overrides.FirstOrDefault(
                item => item != null && string.Equals(item.path, path, StringComparison.Ordinal));
            if (existing == null)
                overrides.Add(new StorytellerFieldOverride(path, value));
            else
                existing.value = value;

            return true;
        }

        private static void AddFields(
            List<StorytellerEditableField> destination,
            object target,
            Type targetType,
            string pathPrefix)
        {
            for (Type current = targetType;
                current != null && current != typeof(object) && current != typeof(Def);
                current = current.BaseType)
            {
                FieldInfo[] fields = current.GetFields(InstanceFieldFlags);
                Array.Sort(fields, (left, right) =>
                    string.Compare(left.Name, right.Name, StringComparison.Ordinal));

                foreach (FieldInfo field in fields)
                {
                    if (IsEditable(field))
                        destination.Add(new StorytellerEditableField(
                            pathPrefix + field.Name, field, target));
                }
            }
        }

        private static bool TryResolveTargetAndField(
            StorytellerDef def,
            string path,
            out object target,
            out FieldInfo field,
            out string error)
        {
            target = null;
            field = null;
            error = null;

            if (def == null || string.IsNullOrWhiteSpace(path))
            {
                error = "A storyteller definition and field path are required.";
                return false;
            }

            if (path.StartsWith("def:", StringComparison.Ordinal))
            {
                target = def;
                field = FindField(typeof(StorytellerDef), path.Substring(4));
            }
            else if (path.StartsWith("comp:", StringComparison.Ordinal))
            {
                string[] parts = path.Split(':');
                if (parts.Length != 3
                    || !int.TryParse(parts[1], out int index)
                    || def.comps == null
                    || index < 0
                    || index >= def.comps.Count
                    || def.comps[index] == null)
                {
                    error = "The component path is invalid or the component no longer exists.";
                    return false;
                }

                target = def.comps[index];
                field = FindField(target.GetType(), parts[2]);
            }
            else
            {
                error = "The field path must start with def: or comp:.";
                return false;
            }

            if (field == null)
            {
                error = "The requested field was not found.";
                return false;
            }

            return true;
        }
    }
}
