using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using RimWorld;
using UnityEngine;
using Verse;

namespace Lilly.Framework.Storytellers
{
    /// <summary>
    /// Creates an independent StorytellerDef configuration graph while preserving references
    /// to game Defs, content packs, Types, delegates, and Unity objects.
    /// </summary>
    public static class StorytellerDefCloneUtility
    {
        private static readonly MethodInfo MemberwiseCloneMethod =
            typeof(object).GetMethod("MemberwiseClone", BindingFlags.Instance | BindingFlags.NonPublic);

        /// <summary>
        /// Deep-clones a StorytellerDef and its mutable configuration graph.
        /// Nested Def references and Unity objects remain shared references.
        /// Field assignment failures are reported through the optional callback and retain
        /// the memberwise-copied field value.
        /// </summary>
        public static StorytellerDef Clone(
            StorytellerDef source,
            Action<string> onFieldCloneWarning = null)
        {
            if (source == null)
                return null;

            if (MemberwiseCloneMethod == null)
                throw new InvalidOperationException("Could not access Object.MemberwiseClone.");

            Dictionary<object, object> visited =
                new Dictionary<object, object>(ReferenceComparer.Instance);

            return (StorytellerDef)CloneObject(source, visited, true, onFieldCloneWarning);
        }

        private static object CloneObject(
            object source,
            Dictionary<object, object> visited,
            bool root,
            Action<string> onFieldCloneWarning)
        {
            if (source == null)
                return null;

            Type type = source.GetType();
            if (type.IsValueType
                || type.IsPrimitive
                || type.IsEnum
                || type == typeof(string)
                || source is Type
                || source is Delegate
                || (source is Def && !root)
                || source is ModContentPack
                || source is UnityEngine.Object)
            {
                return source;
            }

            if (visited.TryGetValue(source, out object existing))
                return existing;

            if (type.IsArray)
            {
                Array original = (Array)source;
                Array copy = (Array)original.Clone();
                visited[source] = copy;
                int[] indices = new int[original.Rank];
                CloneArrayDimension(original, copy, indices, 0, visited, onFieldCloneWarning);
                return copy;
            }

            if (source is IList sourceList)
            {
                try
                {
                    IList listCopy = (IList)Activator.CreateInstance(type, true);
                    visited[source] = listCopy;
                    foreach (object item in sourceList)
                        listCopy.Add(CloneObject(item, visited, false, onFieldCloneWarning));
                    return listCopy;
                }
                catch
                {
                    visited.Remove(source);
                    // Collections without a writable default instance fall through to field cloning.
                }
            }

            object clone = MemberwiseCloneMethod.Invoke(source, null);
            visited[source] = clone;

            for (Type current = type; current != null && current != typeof(object); current = current.BaseType)
            {
                FieldInfo[] fields = current.GetFields(
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);

                foreach (FieldInfo field in fields)
                {
                    if (field.IsStatic
                        || Attribute.IsDefined(field, typeof(NonSerializedAttribute), true)
                        || field.FieldType.IsPointer
                        || Attribute.IsDefined(field, typeof(UnsavedAttribute), true))
                    {
                        continue;
                    }

                    try
                    {
                        object originalValue = field.GetValue(source);
                        object clonedValue = CloneObject(
                            originalValue, visited, false, onFieldCloneWarning);

                        if (!ReferenceEquals(originalValue, clonedValue))
                            field.SetValue(clone, clonedValue);
                    }
                    catch (Exception exception)
                    {
                        onFieldCloneWarning?.Invoke(
                            "Could not independently clone "
                            + (field.DeclaringType?.FullName ?? type.FullName)
                            + "." + field.Name + ": " + exception.Message);
                    }
                }
            }

            return clone;
        }

        private static void CloneArrayDimension(
            Array source,
            Array clone,
            int[] indices,
            int dimension,
            Dictionary<object, object> visited,
            Action<string> onFieldCloneWarning)
        {
            int lower = source.GetLowerBound(dimension);
            int upper = source.GetUpperBound(dimension);
            for (int index = lower; index <= upper; index++)
            {
                indices[dimension] = index;
                if (dimension == source.Rank - 1)
                {
                    object value = source.GetValue(indices);
                    clone.SetValue(
                        CloneObject(value, visited, false, onFieldCloneWarning),
                        indices);
                }
                else
                {
                    CloneArrayDimension(
                        source, clone, indices, dimension + 1, visited, onFieldCloneWarning);
                }
            }
        }

        private sealed class ReferenceComparer : IEqualityComparer<object>
        {
            public static readonly ReferenceComparer Instance = new ReferenceComparer();

            public new bool Equals(object x, object y)
            {
                return ReferenceEquals(x, y);
            }

            public int GetHashCode(object obj)
            {
                return RuntimeHelpers.GetHashCode(obj);
            }
        }
    }
}
