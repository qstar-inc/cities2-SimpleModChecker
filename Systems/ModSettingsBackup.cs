using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Colossal.IO.AssetDatabase;
using Colossal.PSI.Common;
using Game;
using Game.PSI;
using Game.UI.Localization;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json.Serialization;
using StarQ.Shared.Extensions;

namespace SimpleModCheckerPlus.Systems
{
    public partial class ModSettingsBackup : GameSystemBase
    {
        public static ModCheckup SMC = new();
        public static readonly List<string> loadedMods = SMC.GetLoadedMods();

        public static ConcurrentDictionary<string, ModInfo> ModDatabaseInfo =
            ModDatabase.ModDatabaseInfo;
        private static readonly string b_prev = SettingsBackupCommon.GetBackupFile(
            0,
            SettingsBackupCommon.RestoreTypes.Mod
        );
        private static readonly string b_auto = SettingsBackupCommon.GetBackupFile(
            1,
            SettingsBackupCommon.RestoreTypes.Mod
        );

        private bool AutoRestoreDone = false;
        private static readonly Dictionary<string, string> FragmentAliases = new()
        {
            { "FiveTwentyNineTiles.ModSettings", "529." },
            { "AutoDistrictNameStations.ModOptions", "AutoDistrict." },
        };
        private static readonly Dictionary<string, string[]> AssetAliases = new()
        {
            { "80095", new[] { "Traffic General Settings" } },
            { "74286", new[] { "FPSLimiter", "FPS_Limiter" } },
            { "75613", new[] { "Mods_Yenyang_Water_Features", "WaterFeatures", "Water_Feature" } },
            {
                "75250",
                new[] { "Mods_Yenyang_Better_Bulldozer", "BetterBulldozer", "Better_Bulldozer" }
            },
            {
                "75993",
                new[] { "Mods_Yenyang_Tree_Controller", "TreeController", "Tree_Controller" }
            },
        };

        protected override void OnCreate()
        {
            base.OnCreate();
            Colossal.Core.MainThreadDispatcher.RegisterUpdater(InitializeAutoRestore);
        }

        protected override void OnUpdate() { }

        private static readonly JsonSerializerSettings JsonSettings = new()
        {
            ReferenceLoopHandling = ReferenceLoopHandling.Ignore,
            MaxDepth = 5,
            Formatting = Formatting.Indented,
            ContractResolver = new SkipUnsetSettingsResolver(),
            Error = (sender, args) =>
            {
                LogHelper.SendLog(
                    $"JSON error on {args.ErrorContext.Member}: {args.ErrorContext.Error.Message}"
                );
                args.ErrorContext.Handled = true;
            },
        };

        /// <summary>
        /// Drops any mapping class property we never read a value into. A mapping class lists every
        /// property a mod is known to have, but the live mod only gives us the ones it really has.
        /// Without this the rest come out as explicit nulls, and a restore writes those back: null
        /// for a string, default(T) for a value type.
        /// </summary>
        private sealed class SkipUnsetSettingsResolver : DefaultContractResolver
        {
            protected override JsonProperty CreateProperty(
                MemberInfo member,
                MemberSerialization memberSerialization
            )
            {
                JsonProperty property = base.CreateProperty(member, memberSerialization);

                property.ShouldSerialize = instance =>
                    instance is not ISettingsBackup settings || settings.HasValue(member.Name);

                return property;
            }
        }

        private static readonly JsonSerializer Serializer = CreateSerializer();

        private static JsonSerializer CreateSerializer()
        {
            JsonSerializer serializer = JsonSerializer.Create(JsonSettings);
            serializer.Converters.Add(new Float2Converter());
            return serializer;
        }

        private static string FixFragment(string source) =>
            FragmentAliases.TryGetValue(source, out string alias) ? alias : source;

        private static IEnumerable<SettingAsset> FindAssets(params string[] terms) =>
            AssetDatabase.global.GetAssets(
                SearchFilter<SettingAsset>.ByCondition(a => terms.Any(t => a.name.Contains(t)))
            );

        private void CheckBackupVersion()
        {
            try
            {
                string json = File.ReadAllText(b_auto);
                if (json == "")
                    return;

                string previous =
                    SettingsBackupCommon.ParseBackup(json)["ModVersion"]?.ToString() ?? "null";
                if (previous != Mod.Version)
                    SendModUpdateNotification(Mod.Version, previous);
            }
            catch (Exception ex)
            {
                LogHelper.SendLog(ex);
            }
        }

        private static bool EnsureModDatabase()
        {
            if (!ModDatabase.isModDatabaseLoaded || ModDatabaseInfo?.Any() != true)
            {
                LogHelper.SendLog("Loading Mod Database...");
                Task.Run(() => ModDatabase.LoadModDatabase()).Wait();
                ModDatabaseInfo = ModDatabase.ModDatabaseInfo;
            }
            return ModDatabaseInfo?.Any() == true;
        }

        public void InitializeAutoRestore()
        {
            if (AutoRestoreDone || !Mod.m_Setting.AutoRestoreSettingBackupOnStartup)
                return;

            LogHelper.SendLog("Starting ModSettingsBackup process");
            ModDatabaseInfo = ModDatabase.ModDatabaseInfo;

            if (File.Exists(b_auto))
            {
                CheckBackupVersion();
                CreateBackup(0);
                if (!FileHelper.FilesAreEqual(b_prev, b_auto))
                    RestoreBackup(1);
                else
                    LogHelper.SendLog("Nothing to restore");
            }
            else
                LogHelper.SendLog("Auto Restore failed, no Mod Setting Backup was found.");

            AutoRestoreDone = true;
        }

        private void SendModUpdateNotification(string current, string prev)
        {
            LogHelper.SendLog($"Mod version mismatch. Current: {current}, Backup: {prev}");
            NotificationSystem.Push(
                "starq-smc-mod-settings-update",
                title: LocalizedString.Id("SimpleModCheckerPlus.MakeModBackup.Title"),
                text: LocalizedString.Id("SimpleModCheckerPlus.MakeModBackup.Desc"),
                progressState: ProgressState.Warning,
                onClicked: () =>
                {
                    CreateBackup(1);
                    GameSettingsBackup.CreateBackup(1);
                }
            );
        }

        private static object ReadModSection(
            string sectionName,
            string fragmentSource,
            Type classType
        )
        {
            string[] terms = AssetAliases.TryGetValue(sectionName, out string[] known)
                ? known
                : new[] { fragmentSource.Split('.')[0], sectionName };

            object result = null;
            foreach (SettingAsset asset in FindAssets(terms))
            foreach (SettingAsset.Fragment fragment in asset)
            {
                if (
                    fragment.source != null
                    && fragment.source.GetType().Name != "UnityLogger"
                    && ModSettingsMap.IsValid($"{sectionName}+{fragment.source}")
                )
                    result = Capture(fragment.source, classType);
            }
            return result;
        }

        private static object Capture(object source, Type classType)
        {
            PropertyInfo[] sourceProps = source.GetType().GetProperties();
            List<PropertyInfo> targets = classType.GetProperties().Where(p => p.CanWrite).ToList();
            Dictionary<string, object> values = new Dictionary<string, object>();

            foreach (PropertyInfo target in targets)
            {
                PropertyInfo from = sourceProps.FirstOrDefault(p =>
                    p.Name == target.Name && p.CanRead && p.GetIndexParameters().Length == 0
                );
                if (from == null)
                    continue;

                try
                {
                    values[target.Name] = from.GetValue(source);
                }
                catch (Exception ex)
                {
                    LogHelper.SendLog($"{from.Name}: {ex.Message}", LogLevel.Error);
                }
            }

            object backup = Activator.CreateInstance(classType);
            JObject json = JObject.FromObject(values, Serializer);

            foreach (PropertyInfo target in targets)
            {
                // Missing or unreadable: leave unset so the old value is kept
                if (!values.TryGetValue(target.Name, out object raw))
                    continue;

                if (raw == null)
                {
                    // A real null is recorded, but never turned into default(T)
                    if (!target.PropertyType.IsValueType)
                        target.SetValue(backup, null);
                }
                else if (json.TryGetValue(target.Name, out JToken token))
                {
                    object value = token.ToObject(target.PropertyType, Serializer);
                    if (value != null) // null here means conversion failed
                        target.SetValue(backup, value);
                }
            }
            return backup;
        }

        // Fill gaps from the old backup, only for keys the class still declares
        private static void KeepPrevious(JObject output, JObject old, Type classType)
        {
            if (old?[classType.Name] is not JObject previous)
                return;

            if (output[classType.Name] is not JObject fresh)
                output[classType.Name] = fresh = new JObject();

            foreach (PropertyInfo property in classType.GetProperties())
            {
                JToken token = SettingsBackupCommon.FindToken(previous, property);
                if (token != null && !fresh.ContainsKey(property.Name))
                    fresh.Add(property.Name, token);
            }
        }

        public static void CreateBackup(int profile)
        {
            if (profile == 1)
                SettingsBackupCommon.PopWorking();
            try
            {
                if (!EnsureModDatabase())
                {
                    LogHelper.SendLog("Mod Database unavailable. Aborting backup.", LogLevel.Error);
                    return;
                }

                string file = SettingsBackupCommon.GetBackupFile(
                    profile,
                    SettingsBackupCommon.RestoreTypes.Mod
                );
                LogHelper.SendLog($"Creating Mod Settings Backup: {Path.GetFileName(file)}");
                Directory.CreateDirectory(Path.GetDirectoryName(file));

                JObject old = null;
                try
                {
                    if (File.Exists(file))
                        old = SettingsBackupCommon.ParseBackup(File.ReadAllText(file));
                }
                catch (Exception ex)
                {
                    LogHelper.SendLog($"Error reading {file}: {ex.Message}");
                }

                ModSettings settings = new()
                {
                    ModVersion = Mod.Version,
                    LastUpdated = DateTime.Now.ToLongDateString(),
                };

                List<KeyValuePair<string, ModInfo>> entries = ModDatabaseInfo
                    .Where(e => e.Value.Backupable != false)
                    .ToList();

                // Sections of the old backup, kept as raw JSON in case we can't rebuild them.
                Dictionary<string, JToken> previousSections = new();

                foreach (KeyValuePair<string, ModInfo> entry in entries)
                {
                    ModInfo info = entry.Value;
                    if (!loadedMods.Contains(info.AssemblyName))
                        continue;

                    try
                    {
                        object section = ReadModSection(
                            entry.Key,
                            FixFragment(info.FragmentSource),
                            info.ClassType
                        );

                        if (section != null)
                            typeof(ModSettings)
                                .GetProperty(info.ClassType.Name)
                                ?.SetValue(settings, section);
                    }
                    catch (NullReferenceException)
                    {
                        LogHelper.SendLog(
                            $"NullReferenceException supressed, source {info.AssemblyName} => {info.FragmentSource}"
                        );
                    }
                    catch (Exception ex)
                    {
                        LogHelper.SendLog(ex);
                    }
                }

                JObject output = JObject.FromObject(
                    settings,
                    JsonSerializer.CreateDefault(JsonSettings)
                );

                foreach (KeyValuePair<string, ModInfo> entry in entries)
                {
                    if (entry.Value.ClassType != null)
                        KeepPrevious(output, old, entry.Value.ClassType);
                }

                File.WriteAllText(file, output.ToString(Formatting.Indented));
                LogHelper.SendLog(
                    $"Mod Settings backup created successfully: {Path.GetFileName(file)}"
                );
            }
            catch (Exception ex)
            {
                LogHelper.SendLog(ex);
            }
        }

        /// <summary>
        /// The old backup section minus anything the mapping class no longer declares. Those
        /// are curated: a property commented out of one is a property we stopped backing up on
        /// purpose, and a stale copy would otherwise live in the file forever and get restored into
        /// the mod.
        /// </summary>
        private static JObject OnlyDeclaredKeys(JObject section, Type classType)
        {
            HashSet<string> declared = new(classType.GetProperties().Select(p => p.Name));
            JObject kept = new();

            foreach (JProperty prop in section.Properties())
            {
                if (declared.Contains(prop.Name))
                {
                    kept.Add(prop.Name, prop.Value);
                }
            }

            return kept;
        }

        public static object GetSettingsData(
            string name,
            string fragmentSource,
            object settingsBackup,
            Type classType
        )
        {
            IEnumerable<SettingAsset> settingAssets;
            if (name == "80095")
            {
                SearchFilter<SettingAsset> filter = SearchFilter<SettingAsset>.ByCondition(asset =>
                    asset.name.Contains("Traffic General Settings")
                );
                settingAssets = AssetDatabase.global.GetAssets(filter);
            }
            else if (name == "74286")
            {
                SearchFilter<SettingAsset> filter = SearchFilter<SettingAsset>.ByCondition(asset =>
                    asset.name.Contains("FPSLimiter General Settings")
                    || asset.name.Contains("FPSLimiter")
                    || asset.name.Contains("FPS_Limiter")
                );
                settingAssets = AssetDatabase.global.GetAssets(filter);
            }
            else if (name == "75613")
            {
                SearchFilter<SettingAsset> filter = SearchFilter<SettingAsset>.ByCondition(asset =>
                    asset.name.Contains("Mods_Yenyang_Water_Features")
                    || asset.name.Contains("WaterFeatures")
                    || asset.name.Contains("Water_Feature")
                );
                settingAssets = AssetDatabase.global.GetAssets(filter);
            }
            else if (name == "75250")
            {
                SearchFilter<SettingAsset> filter = SearchFilter<SettingAsset>.ByCondition(asset =>
                    asset.name.Contains("Mods_Yenyang_Better_Bulldozer")
                    || asset.name.Contains("BetterBulldozer")
                    || asset.name.Contains("Better_Bulldozer")
                );
                settingAssets = AssetDatabase.global.GetAssets(filter);
            }
            else if (name == "75993")
            {
                SearchFilter<SettingAsset> filter = SearchFilter<SettingAsset>.ByCondition(asset =>
                    asset.name.Contains("Mods_Yenyang_Tree_Controller")
                    || asset.name.Contains("TreeController")
                    || asset.name.Contains("Tree_Controller")
                );
                settingAssets = AssetDatabase.global.GetAssets(filter);
            }
            else
            {
                SearchFilter<SettingAsset> filter = SearchFilter<SettingAsset>.ByCondition(asset =>
                    asset.name.Contains(fragmentSource[..fragmentSource.IndexOf(".")])
                    || asset.name.Contains(name)
                );
                settingAssets = AssetDatabase.global.GetAssets(filter);
            }
            bool ProcessedFragmentSource = false;
            foreach (SettingAsset settingAsset in settingAssets)
            {
                foreach (SettingAsset.Fragment fragment in settingAsset)
                {
                    if (fragment.source == null)
                        continue;

                    if (fragment.source.GetType().Name == "UnityLogger")
                        continue;

                    bool validity = ModSettingsMap.IsValid($"{name}+{fragment.source}");
                    //LogHelper.SendLog($"{fragment.source}+{name} is {validity}", LogLevel.DEV);
                    if (!validity)
                        continue;

                    (ProcessedFragmentSource, settingsBackup) = ProcessFragmentSource(
                        fragment.source,
                        classType
                    );
                }
                if (ProcessedFragmentSource)
                    continue;
            }
            if (ProcessedFragmentSource)
                return settingsBackup;

            return null;
        }

        // Marks a getter that threw, so we can tell it apart from one that returned null.
        private static readonly object Unreadable = new();

        private static (bool, object) ProcessFragmentSource(object source, Type classType)
        {
            Dictionary<string, object> props = source
                .GetType()
                .GetProperties()
                .Where(p => p.CanRead && p.GetIndexParameters().Length == 0)
                .ToDictionary(
                    p => p.Name,
                    p =>
                    {
                        try
                        {
                            return p.GetValue(source);
                        }
                        catch (Exception ex)
                        {
                            LogHelper.SendLog($"{p.Name}: {ex.Message}", LogLevel.Error);
                            return Unreadable;
                        }
                    }
                );

            // Drop the ones that threw, so what's left is what the mod actually told us. A getter
            // that failed and a getter that returned null are not the same thing.
            foreach (
                KeyValuePair<string, object> failed in props
                    .Where(p => p.Value == Unreadable)
                    .ToList()
            )
                props.Remove(failed.Key);

            object settingsBackup = (ISettingsBackup)Activator.CreateInstance(classType);
            JObject sourceObj = JObject.FromObject(props, Serializer);

            PropertyInfo[] properties = classType.GetProperties();
            foreach (PropertyInfo property in properties)
            {
                if (property.CanWrite)
                {
                    // Ask props, not sourceObj: a value that failed to serialize also lands in
                    // sourceObj as a null, and we'd read that as "the mod cleared it". No key at
                    // all means the mod doesn't have this property, or its getter threw. Leave it
                    // unset, that's what keeps it out of the backup.
                    if (!props.TryGetValue(property.Name, out object raw))
                        continue;

                    if (raw == null)
                    {
                        // The mod really holds null. Write it down, or a setting the user cleared
                        // looks the same as one we never read, and the old value gets carried
                        // forward over it. Reference types only: reflection would turn a null into
                        // default(T), which is the bug this all started with.
                        if (!property.PropertyType.IsValueType)
                            property.SetValue(settingsBackup, null);
                    }
                    else if (sourceObj.TryGetValue(property.Name, out JToken valueToken))
                    {
                        object value = valueToken.ToObject(property.PropertyType, Serializer);

                        // Null out of a non-null value means the conversion failed and the error
                        // handler ate it. We read nothing, so record nothing.
                        if (value != null)
                            property.SetValue(settingsBackup, value);
                    }
                }
            }
            return (true, settingsBackup);
        }

        public void RestoreBackup(int profile)
        {
            string file = SettingsBackupCommon.GetBackupFile(
                profile,
                SettingsBackupCommon.RestoreTypes.Mod
            );

            if (!File.Exists(file))
            {
                LogHelper.SendLog("Backup file not found.", LogLevel.Error);
                return;
            }

            try
            {
                LogHelper.SendLog($"Restoring Backup {Path.GetFileName(file)}");
                JObject json = SettingsBackupCommon.ParseBackup(File.ReadAllText(file));
                int count = 0;

                foreach (KeyValuePair<string, ModInfo> entry in ModDatabaseInfo)
                {
                    try
                    {
                        ModInfo info = entry.Value;
                        if (info.Backupable != true)
                            continue;

                        if (loadedMods.Contains(info.AssemblyName))
                            count += RestoreMod(
                                entry.Key,
                                info.AssemblyName,
                                FixFragment(info.FragmentSource),
                                info.ClassType,
                                json
                            );
                        else
                            LogHelper.SendLog($"skipping {info.AssemblyName}...", LogLevel.DEVD);
                    }
                    catch (Exception ex)
                    {
                        LogHelper.SendLog(
                            $"Mod Settings Restoration Failed for {entry.Key} ({entry.Value.AssemblyName}, {entry.Value.Author}, {FixFragment(entry.Value.FragmentSource)}); {ex}"
                        );

                        if (ex.GetBaseException().GetType() == typeof(NullReferenceException))
                        {
                            LogHelper.CheckNull(json, "JSON", level: LogLevel.Info);
                            LogHelper.CheckNull(
                                entry.Value.ClassType,
                                "ClassType",
                                level: LogLevel.Info
                            );
                        }
                    }
                }

                if (count == 0)
                {
                    LogHelper.SendLog("No changes found to restore Mod Settings...");
                    return;
                }

                SettingsBackupCommon.PopRestored(
                    "starq-smc-mod-settings-restore",
                    "RestoreModsSettings",
                    count,
                    30f
                );
                LogHelper.SendLog($"Mod Settings Restoration Complete: {count} options restored");
            }
            catch (Exception ex)
            {
                LogHelper.SendLog($"Mod Settings Restoration Failed: {ex}");
            }
        }

        private static int RestoreMod(
            string sectionName,
            string assembly,
            string fragmentSource,
            Type classType,
            JObject json
        )
        {
            string className = classType.Name;
            int count = 0;
            try
            {
                if (json[className] is not JObject section)
                {
                    LogHelper.SendLog(
                        $"{className} settings not found in the backup.",
                        LogLevel.DEVD
                    );
                    return 0;
                }

                List<string> terms = new() { fragmentSource.Split('.')[0], assembly };

                if (AssetAliases.TryGetValue(sectionName, out string[] known))
                    terms.AddRange(known);

                foreach (SettingAsset asset in FindAssets(terms.ToArray()))
                {
                    int changed = 0;
                    foreach (SettingAsset.Fragment fragment in asset)
                    {
                        if (
                            fragment.source == null
                            || ModSettingsMap.GetClassName($"{fragment.source}+{assembly}")
                                != className
                        )
                            continue;

                        foreach (PropertyInfo prop in classType.GetProperties())
                        {
                            PropertyInfo property = fragment
                                .source.GetType()
                                .GetProperty(prop.Name);
                            if (
                                property?.CanWrite != true
                                || property
                                    .PropertyType.ToString()
                                    .StartsWith("Game.Input.ProxyBinding")
                            )
                                continue;

                            if (
                                SettingsBackupCommon.TryRestore(
                                    property,
                                    fragment.source,
                                    SettingsBackupCommon.FindToken(section, prop),
                                    $"{className}:{prop.Name}",
                                    Serializer
                                )
                            )
                                changed++;
                        }
                    }

                    if (changed == 0)
                        continue;

                    if (className != "SimpleModCheckerSettings")
                        count += changed;

                    try
                    {
                        Task.Run(() => asset.Save(true));

                        LogHelper.SendLog($"{className} save requested.", LogLevel.DEVD);
                    }
                    catch (Exception ex)
                    {
                        LogHelper.SendLog($"Error saving {className} settings: {ex}");
                    }
                }
            }
            catch (Exception ex)
            {
                LogHelper.SendLog($"Error restoring {assembly}: {ex}");
            }
            return count;
        }

#if DEBUG
        public void GetSettingsFiles()
        {
            IEnumerable<SettingAsset> settingAssets = AssetDatabase.global.GetAssets<SettingAsset>(
                ""
            );
            LogHelper.SendLog($"Found: {settingAssets.Count()}");
            foreach (SettingAsset settingAsset in settingAssets)
            {
                if (
                    settingAsset.name.Contains("Logger")
                    || settingAsset.name == "Radio Channel"
                    || settingAsset.name.EndsWith(" Settings")
                )
                {
                    continue;
                }
                LogHelper.SendLog(settingAsset.name);
                foreach (SettingAsset.Fragment fragment in settingAsset)
                {
                    try
                    {
                        if (fragment.source == null)
                        {
                            continue;
                        }
                        string fragmentSourceType = fragment.source.ToString();
                        LogHelper.SendLog($"fragment.source = \"{fragmentSourceType}\"");
                        try
                        {
                            //if (fragmentSourceType == "RealLife.Setting")
                            //{
                            //try { LogHelper.SendLog(fragment.source.ToJSONString()); } catch (Exception ex) { LogHelper.SendLog(ex); }
                            try
                            {
                                //LogHelper.SendLog(fragment.source.ToString());
                                LogHelper.SendLog(Colossal.Json.JSON.Dump(fragment.source));
                            }
                            catch (Exception ex)
                            {
                                LogHelper.SendLog(ex);
                            }
                            try
                            {
                                //LogHelper.SendLog(fragment.source.ToString());
                                LogHelper.SendLog(fragment.variant?.ToJSON());
                            }
                            catch (Exception ex)
                            {
                                LogHelper.SendLog(ex);
                            }
                            //}
                        }
                        catch (Exception ex)
                        {
                            LogHelper.SendLog(ex);
                        }
                    }
                    catch (Exception ex)
                    {
                        LogHelper.SendLog(ex);
                    }
                }
            }
        }
#endif
    }
}
