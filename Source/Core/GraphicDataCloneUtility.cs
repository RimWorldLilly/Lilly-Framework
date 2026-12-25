using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using Verse;

namespace Lilly.Framework.Core
{
    /// <summary>
    /// Creates an independent GraphicData configuration graph while sharing immutable render resources.
    /// </summary>
    public static class GraphicDataCloneUtility
    {
        private static readonly MethodInfo MemberwiseCloneMethod =
            typeof(object).GetMethod("MemberwiseClone", BindingFlags.Instance | BindingFlags.NonPublic);

        private static readonly FieldInfo CachedGraphicField =
            typeof(GraphicData).GetField("cachedGraphic", BindingFlags.Instance | BindingFlags.NonPublic);

        /// <summary>
        /// Clones GraphicData and its mutable child configuration.
        /// The cached Graphic object is inherited from the memberwise clone by default.
        /// Set resolveAndShareGraphicCache to true to resolve source.Graphic and assign that same
        /// render resource to the clone and its attached GraphicData nodes.
        /// </summary>
        public static GraphicData Clone(
            GraphicData source,
            bool resolveAndShareGraphicCache = false)
        {
            if (source == null)
                return null;

            if (MemberwiseCloneMethod == null)
                throw new InvalidOperationException("Could not access Object.MemberwiseClone.");

            Dictionary<GraphicData, GraphicData> cache =
                new Dictionary<GraphicData, GraphicData>();
            return CloneInternal(source, cache, resolveAndShareGraphicCache);
        }

        private static GraphicData CloneInternal(
            GraphicData source,
            Dictionary<GraphicData, GraphicData> cache,
            bool resolveAndShareGraphicCache)
        {
            if (source == null)
                return null;

            if (cache.TryGetValue(source, out GraphicData existing))
                return existing;

            GraphicData clone = (GraphicData)MemberwiseCloneMethod.Invoke(source, null);
            cache.Add(source, clone);

            clone.shaderParameters = CloneMemberwiseList(source.shaderParameters);
            clone.attachPoints = CloneMemberwiseList(source.attachPoints);
            clone.attachments = source.attachments == null
                ? null
                : source.attachments
                    .Select(item => CloneInternal(item, cache, resolveAndShareGraphicCache))
                    .ToList();

            clone.shadowData = source.shadowData == null
                ? null
                : (ShadowData)MemberwiseCloneMethod.Invoke(source.shadowData, null);

            if (source.damageData != null)
            {
                clone.damageData = (DamageGraphicData)MemberwiseCloneMethod.Invoke(source.damageData, null);
                clone.damageData.scratches = source.damageData.scratches == null
                    ? null
                    : new List<string>(source.damageData.scratches);
                clone.damageData.scratchMats = source.damageData.scratchMats == null
                    ? null
                    : new List<Material>(source.damageData.scratchMats);
            }

            clone.asymmetricLink = source.asymmetricLink == null
                ? null
                : (AsymmetricLinkData)MemberwiseCloneMethod.Invoke(source.asymmetricLink, null);

            if (resolveAndShareGraphicCache && CachedGraphicField != null)
                CachedGraphicField.SetValue(clone, source.Graphic);

            return clone;
        }

        private static List<T> CloneMemberwiseList<T>(List<T> source) where T : class
        {
            if (source == null)
                return null;

            List<T> result = new List<T>(source.Count);
            foreach (T item in source)
            {
                result.Add(item == null
                    ? null
                    : (T)MemberwiseCloneMethod.Invoke(item, null));
            }
            return result;
        }
    }
}
