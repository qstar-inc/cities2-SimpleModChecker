using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Colossal.Json;
using Colossal.PSI.Common;
using Game;
using Game.PSI;
using Game.Settings;
using Game.UI.Localization;
using Game.UI.Menu;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using StarQ.Shared.Extensions;
using Unity.Entities;

namespace SimpleModCheckerPlus.Systems
{
    public partial class GameSettingsBackup : GameSystemBase
    {
        public static ModCheckup SMC = new();
        private readonly List<string> loadedMods = SMC.GetLoadedMods();
        private static readonly string b_prev = SettingsBackupCommon.GetBackupFile(
            0,
            SettingsBackupCommon.RestoreTypes.Game
        );
        private static readonly string b_auto = SettingsBackupCommon.GetBackupFile(
            1,
            SettingsBackupCommon.RestoreTypes.Game
        );
        private static int i = 0;

        protected override void OnCreate()
        {
            base.OnCreate();
            if (Mod.m_Setting.AutoRestoreSettingBackupOnStartup)
            {
                if (File.Exists(b_auto))
                {
                    string currentGameVersion = Game.Version.current.version;
                    string jsonStringRead = File.ReadAllText(b_auto);
                    if (jsonStringRead != null && jsonStringRead != "")
                    {
                        try
                        {
                            JObject jsonObject = JObject.Parse(jsonStringRead);
                            if (jsonObject != null)
                            {
                                if (
                                    !jsonObject.TryGetValue(
                                        "GameVersion",
                                        out JToken BackupGameVersion
                                    )
                                    || BackupGameVersion == null
                                )
                                    SendGameUpdateNotification(currentGameVersion, "null");
                                else
                                {
                                    if (BackupGameVersion.ToString() != currentGameVersion)
                                        SendGameUpdateNotification(
                                            currentGameVersion,
                                            BackupGameVersion.ToString()
                                        );
                                }
                            }
                        }
                        catch (Exception ex)
                        {
                            LogHelper.SendLog(ex);
                        }
                    }
                    CreateBackup(0);
                    if (!FileHelper.FilesAreEqual(b_prev, b_auto))
                        RestoreBackup(1);
                    else
                        LogHelper.SendLog("Nothing to restore");
                }
                else
                    LogHelper.SendLog("Auto Restore failed, no Backup was found.");
            }
            else
                LogHelper.SendLog("Auto Restore is disabled...");
        }

        protected override void OnUpdate() { }

        private void SendGameUpdateNotification(string current, string prev)
        {
            LogHelper.SendLog($"Game version mismatch. Current: {current}, Backup: {prev}");
            NotificationSystem.Push(
                "starq-smc-game-settings-update",
                title: LocalizedString.Id("SimpleModCheckerPlus.MakeGameBackup.Title"),
                text: LocalizedString.Id("SimpleModCheckerPlus.MakeGameBackup.Desc"),
                progressState: ProgressState.Warning,
                onClicked: () =>
                {
                    CreateBackup(1);
                    ModSettingsBackup.CreateBackup(1);
                }
            );
        }

        private static T Capture<T>(object source)
            where T : new()
        {
            T backup = new();
            foreach (PropertyInfo property in typeof(T).GetProperties())
            {
                MemberInfo member = SettingsBackupCommon.FindMember(
                    source.GetType(),
                    property.Name
                );
                if (member != null)
                    property.SetValue(backup, SettingsBackupCommon.Read(member, source));
            }
            LogHelper.SendLog($"Collecting {typeof(T).Name}", LogLevel.DEVD);
            return backup;
        }

        public static void CreateBackup(int profile)
        {
            if (profile == 1)
            {
                foreach (
                    string id in new[]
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

            try
            {
                string backupFile = SettingsBackupCommon.GetBackupFile(
                    profile,
                    SettingsBackupCommon.RestoreTypes.Game
                );
                LogHelper.SendLog($"Creating Game Settings Backup: {Path.GetFileName(backupFile)}");
                Directory.CreateDirectory(Path.GetDirectoryName(backupFile)); // no-op if iPropertyInfoPropertyInfoPropertyInfoPropertyInfoxists

                SharedSettings s = SharedSettings.instance;
                GraphicsSettings g = s.graphics;

                GameGraphicsSettings graphics = Capture<GameGraphicsSettings>(g);
                graphics.GameQualitySettings = new GameQualitySettings
                {
                    GameDynamicResolutionQualitySettings =
                        Capture<GameDynamicResolutionQualitySettings>(
                            g.GetQualitySetting<DynamicResolutionScaleSettings>()
                        ),
                    GameAntiAliasingQualitySettings = Capture<GameAntiAliasingQualitySettings>(
                        g.GetQualitySetting<AntiAliasingQualitySettings>()
                    ),
                    GameCloudsQualitySettings = Capture<GameCloudsQualitySettings>(
                        g.GetQualitySetting<CloudsQualitySettings>()
                    ),
                    GameFogQualitySettings = Capture<GameFogQualitySettings>(
                        g.GetQualitySetting<FogQualitySettings>()
                    ),
                    GameVolumetricsQualitySettings = Capture<GameVolumetricsQualitySettings>(
                        g.GetQualitySetting<VolumetricsQualitySettings>()
                    ),
                    GameAmbientOcclustionQualitySettings =
                        Capture<GameAmbientOcclustionQualitySettings>(
                            g.GetQualitySetting<SSAOQualitySettings>()
                        ),
                    GameIlluminationQualitySettings = Capture<GameIlluminationQualitySettings>(
                        g.GetQualitySetting<SSGIQualitySettings>()
                    ),
                    GameReflectionQualitySettings = Capture<GameReflectionQualitySettings>(
                        g.GetQualitySetting<SSRQualitySettings>()
                    ),
                    GameDepthOfFieldQualitySettings = Capture<GameDepthOfFieldQualitySettings>(
                        g.GetQualitySetting<DepthOfFieldQualitySettings>()
                    ),
                    GameMotionBlurQualitySettings = Capture<GameMotionBlurQualitySettings>(
                        g.GetQualitySetting<MotionBlurQualitySettings>()
                    ),
                    GameShadowsQualitySettings = Capture<GameShadowsQualitySettings>(
                        g.GetQualitySetting<ShadowsQualitySettings>()
                    ),
                    GameTerrainQualitySettings = Capture<GameTerrainQualitySettings>(
                        g.GetQualitySetting<TerrainQualitySettings>()
                    ),
                    GameWaterQualitySettings = Capture<GameWaterQualitySettings>(
                        g.GetQualitySetting<WaterQualitySettings>()
                    ),
                    GameLevelOfDetailQualitySettings = Capture<GameLevelOfDetailQualitySettings>(
                        g.GetQualitySetting<LevelOfDetailQualitySettings>()
                    ),
                    GameTextureQualitySettings = Capture<GameTextureQualitySettings>(
                        g.GetQualitySetting<TextureQualitySettings>()
                    ),
                };

                GameUserState userState = Capture<GameUserState>(s.userState);
                userState.SeenWhatsNew ??= new List<string>();

                GameSettings backup = new()
                {
                    GameVersion = Game.Version.current.version,
                    LastUpdated = DateTime.Now.ToLongDateString(),
                    GameAudioSettings = Capture<GameAudioSettings>(s.audio),
                    GameEditorSettings = Capture<GameEditorSettings>(s.editor),
                    GameGameplaySettings = Capture<GameGameplaySettings>(s.gameplay),
                    GameGeneralSettings = Capture<GameGeneralSettings>(s.general),
                    GameGraphicsSettings = graphics,
                    GameInputSettings = Capture<GameInputSettings>(s.input),
                    GameInterfaceSettings = Capture<GameInterfaceSettings>(s.userInterface),
                    GameUserState = userState,
                };

                File.WriteAllText(
                    backupFile,
                    JsonConvert.SerializeObject(backup, Formatting.Indented)
                );
                LogHelper.SendLog(
                    $"Game Settings backup created successfully: {Path.GetFileName(backupFile)}"
                );
            }
            catch (Exception ex)
            {
                LogHelper.SendLog(ex);
            }
        }

        private void RestoreSection<TBackup>(
            JToken source,
            object target,
            string path,
            params string[] skip
        )
        {
            if (source == null)
                return;

            foreach (PropertyInfo property in typeof(TBackup).GetProperties())
            {
                if (skip.Contains(property.Name))
                    continue;

                MemberInfo member = SettingsBackupCommon.FindMember(
                    target.GetType(),
                    property.Name
                );
                if (member == null)
                    LogHelper.SendLog($"No setting found for '{path}.{property.Name}'");
                else if (
                    SettingsBackupCommon.TryRestore(
                        member,
                        target,
                        SettingsBackupCommon.FindToken(source, property),
                        $"{path}.{member.Name}"
                    )
                )
                    i++;
            }
        }

        private void RestoreIfEmpty<T>(JToken token, T current, Action<T> set, string path)
            where T : class, System.Collections.ICollection, new()
        {
            if (token == null || (current != null && current.Count > 0))
                return;

            T value = token.ToObject<T>() ?? new T();
            set(value);
            i++;

            LogHelper.SendLog(
                $"Restoring '{path}'=> '{JsonConvert.SerializeObject(value)}'",
                LogLevel.DEVD
            );
        }

        private void RestoreSeenWhatsNew(JToken token)
        {
            if (token == null)
                return;

            UserState state = SharedSettings.instance.userState;
            List<string> value = token.ToObject<List<string>>() ?? new List<string>();
            if (state.seenWhatsNew is { Count: > 0 } current && current.SequenceEqual(value))
                return;

            state.seenWhatsNew = value;
            i++;
            LogHelper.SendLog(
                $"Restoring 'userState.seenWhatsNew'=> '{value.ToJSONString()}'",
                LogLevel.DEVD
            );

            try
            {
                WhatsNewPanelUISystem sys =
                    World.DefaultGameObjectInjectionWorld.GetOrCreateSystemManaged<WhatsNewPanelUISystem>();
                typeof(WhatsNewPanelUISystem)
                    .GetMethod(
                        "OnClose",
                        BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public
                    )
                    .Invoke(sys, new object[] { true });
            }
            catch (Exception ex)
            {
                LogHelper.SendLog($"Failed to close WhatsNewPanel: {ex}");
            }
        }

        public void RestoreBackup(int profile)
        {
            i = 0;
            string backupFile = SettingsBackupCommon.GetBackupFile(
                profile,
                SettingsBackupCommon.RestoreTypes.Game
            );
            string fileName = Path.GetFileName(backupFile);

            if (!File.Exists(backupFile))
            {
                LogHelper.SendLog(
                    "Trying to Restore Backup, when Backup file is not found.",
                    LogLevel.Error
                );
                return;
            }

            LogHelper.SendLog($"Restoring Backup {fileName}");

            try
            {
                JObject json = JObject.Parse(File.ReadAllText(backupFile));
                SharedSettings s = SharedSettings.instance;
                GraphicsSettings g = s.graphics;

                RestoreSection<GameAudioSettings>(json["GameAudioSettings"], s.audio, "audio");
                RestoreSection<GameEditorSettings>(
                    json["GameEditorSettings"],
                    s.editor,
                    "editor",
                    "AdvisorHeight",
                    "ShownTutorials",
                    "ExpandedWorkspaceItems"
                );
                RestoreSection<GameGameplaySettings>(
                    json["GameGameplaySettings"],
                    s.gameplay,
                    "gameplay"
                );
                RestoreSection<GameGeneralSettings>(
                    json["GameGeneralSettings"],
                    s.general,
                    "general"
                );
                RestoreSection<GameGraphicsSettings>(
                    json["GameGraphicsSettings"],
                    g,
                    "graphics",
                    "GameQualitySettings"
                );

                JToken q = json["GameGraphicsSettings"]?["GameQualitySettings"];
                void Quality<TBackup>(object target) =>
                    RestoreSection<TBackup>(
                        q?[typeof(TBackup).Name],
                        target,
                        $"graphics.{target.GetType().Name}"
                    );

                Quality<GameDynamicResolutionQualitySettings>(
                    g.GetQualitySetting<DynamicResolutionScaleSettings>()
                );
                Quality<GameAntiAliasingQualitySettings>(
                    g.GetQualitySetting<AntiAliasingQualitySettings>()
                );
                Quality<GameCloudsQualitySettings>(g.GetQualitySetting<CloudsQualitySettings>());
                Quality<GameFogQualitySettings>(g.GetQualitySetting<FogQualitySettings>());
                Quality<GameVolumetricsQualitySettings>(
                    g.GetQualitySetting<VolumetricsQualitySettings>()
                );
                Quality<GameAmbientOcclustionQualitySettings>(
                    g.GetQualitySetting<SSAOQualitySettings>()
                );
                Quality<GameIlluminationQualitySettings>(
                    g.GetQualitySetting<SSGIQualitySettings>()
                );
                Quality<GameReflectionQualitySettings>(g.GetQualitySetting<SSRQualitySettings>());
                Quality<GameDepthOfFieldQualitySettings>(
                    g.GetQualitySetting<DepthOfFieldQualitySettings>()
                );
                Quality<GameMotionBlurQualitySettings>(
                    g.GetQualitySetting<MotionBlurQualitySettings>()
                );
                Quality<GameShadowsQualitySettings>(g.GetQualitySetting<ShadowsQualitySettings>());
                Quality<GameTerrainQualitySettings>(g.GetQualitySetting<TerrainQualitySettings>());
                Quality<GameWaterQualitySettings>(g.GetQualitySetting<WaterQualitySettings>());
                Quality<GameLevelOfDetailQualitySettings>(
                    g.GetQualitySetting<LevelOfDetailQualitySettings>()
                );
                Quality<GameTextureQualitySettings>(g.GetQualitySetting<TextureQualitySettings>());

                RestoreSection<GameInputSettings>(json["GameInputSettings"], s.input, "input");

                List<string> uiSkip = new();
                if (loadedMods.Contains("ExtraUIScreens"))
                {
                    uiSkip.Add("InterfaceStyle");
                    LogHelper.SendLog("InterfaceStyle ignored because ExtraUIScreen is present.");
                }
                RestoreSection<GameInterfaceSettings>(
                    json["GameInterfaceSettings"],
                    s.userInterface,
                    "userInterface",
                    uiSkip.ToArray()
                );

                JToken user = json["GameUserState"];
                RestoreSection<GameUserState>(
                    user,
                    s.userState,
                    "userState",
                    "SeenWhatsNew",
                    "ZoneFillAlphas",
                    "ZoneEdgeAlphas"
                );
                RestoreSeenWhatsNew(user?["SeenWhatsNew"]);
                RestoreIfEmpty(
                    user?["ZoneFillAlphas"],
                    s.userState.zoneFillAlphas,
                    v => s.userState.zoneFillAlphas = v,
                    "userState.zoneFillAlphas"
                );
                RestoreIfEmpty(
                    user?["ZoneEdgeAlphas"],
                    s.userState.zoneEdgeAlphas,
                    v => s.userState.zoneEdgeAlphas = v,
                    "userState.zoneEdgeAlphas"
                );

                if (i == 0)
                {
                    LogHelper.SendLog("No changes found to restore Game Settings...");
                    return;
                }

                s.Apply();
                LogHelper.SendLog(
                    $"Game Settings Restoration Complete: {fileName}... {i} options restored."
                );
                NotificationSystem.Pop(
                    "starq-smc-game-settings-restore",
                    title: Mod.Name,
                    text: new LocalizedString(
                        $"{Mod.Id}.RestoreGameSettings",
                        null,
                        new Dictionary<string, ILocElement>
                        {
                            { "Count", new LocalizedNumber<int>(i) },
                        }
                    ),
                    delay: 5f
                );
            }
            catch (Exception ex)
            {
                LogHelper.SendLog($"Game Settings Restoration Failed: {ex}");
            }
        }
    }
}
