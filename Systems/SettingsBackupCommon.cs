using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Game.PSI;
using Game.UI.Localization;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using StarQ.Shared.Extensions;

namespace SimpleModCheckerPlus.Systems
{
    [AttributeUsage(AttributeTargets.Property)]
    public sealed class FormerNamesAttribute : Attribute
    {
        public string[] Names { get; }

        public FormerNamesAttribute(params string[] names) => Names = names;
    }

    internal static class SettingsBackupCommon
    {
        internal enum RestoreTypes
        {
            Game,
            Mod,
            Keybinds,
        }

        internal static string GetBackupFile(int profile, RestoreTypes group)
        {
            string groupText;
            switch (group)
            {
                case RestoreTypes.Game:
                    groupText = "GameSettingsBackup";
                    break;
                case RestoreTypes.Mod:
                    groupText = "ModSettingsBackup";
                    break;
                case RestoreTypes.Keybinds:
                    groupText = "KeybindsBackup";
                    break;
                default:
                    return "";
            }

            if (profile == 0)
                return $"{Mod.DataDir}\\SettingsBackup\\{groupText}_prev.json";

            return $"{Mod.DataDir}\\SettingsBackup\\{groupText}_{profile}.json";
        }

        internal static MemberInfo FindMember(Type type, string backupName)
        {
            const BindingFlags flags = BindingFlags.Public | BindingFlags.Instance;

            return (MemberInfo)
                    type.GetProperties(flags)
                        .FirstOrDefault(p =>
                            p.Name.Equals(backupName, StringComparison.OrdinalIgnoreCase)
                        )
                ?? type.GetFields(flags)
                    .FirstOrDefault(f =>
                        f.Name.Equals(backupName, StringComparison.OrdinalIgnoreCase)
                    );
        }

        internal static JToken FindToken(JToken section, PropertyInfo property)
        {
            if (section is not JObject obj)
                return null;

            if (obj.TryGetValue(property.Name, out var token))
                return token;

            FormerNamesAttribute former = property.GetCustomAttribute<FormerNamesAttribute>();
            if (former != null)
            {
                foreach (var name in former.Names)
                    if (obj.TryGetValue(name, out token))
                        return token;
            }
            return null;
        }

        internal static Type TypeOf(MemberInfo m) =>
            m is PropertyInfo p ? p.PropertyType : ((FieldInfo)m).FieldType;

        internal static object Read(MemberInfo m, object target) =>
            m is PropertyInfo p ? p.GetValue(target) : ((FieldInfo)m).GetValue(target);

        internal static void Write(MemberInfo m, object target, object value)
        {
            if (m is PropertyInfo p)
                p.SetValue(target, value);
            else
                ((FieldInfo)m).SetValue(target, value);
        }

        public static JObject ParseBackup(string json)
        {
            using JsonTextReader reader = new(new StringReader(json))
            {
                DateParseHandling = DateParseHandling.None,
            };
            return JObject.Load(reader);
        }

        public static bool TryRestore(
            MemberInfo member,
            object target,
            JToken token,
            string label,
            JsonSerializer serializer = null
        )
        {
            if (token == null || token.Type == JTokenType.Null)
                return false;

            try
            {
                object newValue = token.ToObject(
                    TypeOf(member),
                    serializer ?? JsonSerializer.CreateDefault()
                );
                if (newValue == null)
                    return false;

                object oldValue = Read(member, target);
                if (Equals(oldValue, newValue))
                    return false;

                Write(member, target, newValue);
                LogHelper.SendLog($"Restoring '{label}': {oldValue} => {newValue}", LogLevel.DEVD);
                return true;
            }
            catch (Exception ex)
            {
                LogHelper.SendLog($"ERROR restoring '{label}': {ex}", LogLevel.Error);
                return false;
            }
        }

        public static void PopWorking()
        {
            foreach (
                var id in new[]
                {
                    "starq-smc-game-settings-update",
                    "starq-smc-mod-settings-update",
                }
            )
                NotificationSystem.Pop(
                    id,
                    delay: 1f,
                    text: LocalizedString.Id($"{Mod.Id}.Working")
                );
        }

        public static void PopRestored(string id, string key, int count, float delay) =>
            NotificationSystem.Pop(
                id,
                title: Mod.Name,
                text: new LocalizedString(
                    $"{Mod.Id}.{key}",
                    null,
                    new Dictionary<string, ILocElement>
                    {
                        { "Count", new LocalizedNumber<int>(count) },
                    }
                ),
                delay: delay
            );
    }
}
