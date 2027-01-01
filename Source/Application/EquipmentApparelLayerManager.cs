using System;
using System.Collections.Generic;
using System.Linq;
using Lilly.Framework.Settings;
using Verse;

namespace Lilly.Framework.Application
{
    /// <summary>Registers optional custom ApparelLayerDefs owned by the host mod.</summary>
    public static class EquipmentApparelLayerManager
    {
        private static readonly Dictionary<string, ApparelLayerDef> RegisteredLayers =
            new Dictionary<string, ApparelLayerDef>(StringComparer.Ordinal);

        public static int RegisterAll(
            IEnumerable<EquipmentCustomApparelLayer> definitions,
            ModContentPack content)
        {
            if (definitions == null || content == null)
                return 0;

            int registered = 0;
            foreach (EquipmentCustomApparelLayer definition in definitions)
            {
                if (TryRegister(definition, content, out _, out string error))
                    registered++;
                else
                    Log.Warning("[Lilly Framework] 커스텀 ApparelLayerDef 등록을 건너뜁니다: "
                        + (definition?.DefName ?? "(null)") + " / " + error);
            }
            return registered;
        }

        public static bool TryRegister(
            EquipmentCustomApparelLayer definition,
            ModContentPack content,
            out ApparelLayerDef layer,
            out string error)
        {
            layer = null;
            error = string.Empty;

            if (definition == null)
            {
                error = "설정이 비어 있습니다.";
                return false;
            }
            if (string.IsNullOrWhiteSpace(definition.DefName)
                || !IsValidDefName(definition.DefName))
            {
                error = "DefName은 영문자로 시작하고 영문자·숫자·밑줄만 사용할 수 있습니다.";
                return false;
            }
            if (string.IsNullOrWhiteSpace(definition.Label))
            {
                error = "표시 이름이 비어 있습니다.";
                return false;
            }
            if (content == null)
            {
                error = "호스트 모드 ContentPack을 확인할 수 없습니다.";
                return false;
            }

            ApparelLayerDef existing = DefDatabase<ApparelLayerDef>.GetNamedSilentFail(definition.DefName);
            if (existing != null)
            {
                if (RegisteredLayers.TryGetValue(definition.DefName, out ApparelLayerDef registered)
                    && ReferenceEquals(existing, registered))
                {
                    existing.label = definition.Label;
                    existing.drawOrder = definition.DrawOrder;
                    existing.ClearCachedData();
                    layer = existing;
                    return true;
                }
                error = "같은 DefName의 레이어가 이미 존재합니다. 기존 Def는 덮어쓰지 않습니다.";
                return false;
            }

            var created = new ApparelLayerDef
            {
                defName = definition.DefName,
                label = definition.Label,
                drawOrder = definition.DrawOrder,
                modContentPack = content,
                generated = true
            };
            created.ResolveDefNameHash();
            created.shortHash = CreateUniqueShortHash(created.defName);
            DefDatabase<ApparelLayerDef>.Add(created);
            DefDatabase<ApparelLayerDef>.InitializeShortHashDictionary();
            RegisteredLayers.Add(created.defName, created);
            layer = created;
            return true;
        }

        /// <summary>Validates a generated ApparelLayerDef name using RimWorld-safe ASCII characters.</summary>
        public static bool IsValidDefName(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return false;
            char first = value[0];
            if (!IsLetter(first))
                return false;
            for (int i = 1; i < value.Length; i++)
            {
                char c = value[i];
                if (!IsLetter(c) && !(c >= '0' && c <= '9') && c != '_')
                    return false;
            }
            return true;
        }

        private static bool IsLetter(char value)
        {
            return (value >= 'A' && value <= 'Z') || (value >= 'a' && value <= 'z');
        }

        private static ushort CreateUniqueShortHash(string defName)
        {
            var used = new HashSet<ushort>(
                DefDatabase<ApparelLayerDef>.AllDefsListForReading
                    .Where(item => item != null && item.shortHash != 0)
                    .Select(item => item.shortHash));
            uint stable = unchecked((uint)GenText.StableStringHash(defName));
            ushort hash = (ushort)(stable % 65535u);
            for (int i = 0; i < 65535; i++)
            {
                if (hash != 0 && !used.Contains(hash))
                    return hash;
                hash++;
                if (hash == 0)
                    hash = 1;
            }
            throw new InvalidOperationException("ApparelLayerDef shortHash를 할당할 수 없습니다: " + defName);
        }
    }
}