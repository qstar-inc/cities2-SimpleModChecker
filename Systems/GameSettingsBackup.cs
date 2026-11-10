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
        public Mod _mod;
        public static bool logging;
        public static ModCheckup SMC = new();
        private readonly List<string> loadedMods = SMC.GetLoadedMods();
        private static readonly string backupFile0 =
            $"{Mod.DataDir}\\SettingsBackup\\GameSettingsBackup_prev.json";
        private static readonly string backupFile1 =
            $"{Mod.DataDir}\\SettingsBackup\\GameSettingsBackup_1.json";
        private static readonly string backupFile2 =
            $"{Mod.DataDir}\\SettingsBackup\\GameSettingsBackup_2.json";
        private static readonly string backupFile3 =
            $"{Mod.DataDir}\\SettingsBackup\\GameSettingsBackup_3.json";
        private static readonly string backupFile4 =
            $"{Mod.DataDir}\\SettingsBackup\\GameSettingsBackup_4.json";
        private static readonly string backupFile5 =
            $"{Mod.DataDir}\\SettingsBackup\\GameSettingsBackup_5.json";
        private static readonly string backupFile6 =
            $"{Mod.DataDir}\\SettingsBackup\\GameSettingsBackup_6.json";
        private static readonly string backupFile7 =
            $"{Mod.DataDir}\\SettingsBackup\\GameSettingsBackup_7.json";
        private static readonly string backupFile8 =
            $"{Mod.DataDir}\\SettingsBackup\\GameSettingsBackup_8.json";
        private static readonly string backupFile9 =
            $"{Mod.DataDir}\\SettingsBackup\\GameSettingsBackup_9.json";
        private static int i = 0;

        protected override void OnCreate()
        {
            base.OnCreate();
            if (Mod.m_Setting.AutoRestoreSettingBackupOnStartup)
            {
                if (File.Exists(backupFile1))
                {
                    string currentGameVersion = Game.Version.current.version;
                    string jsonStringRead = File.ReadAllText(backupFile1);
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
                                {
                                    SendGameUpdateNotification(currentGameVersion, "null");
                                }
                                else
                                {
                                    if (BackupGameVersion.ToString() != currentGameVersion)
                                    {
                                        SendGameUpdateNotification(
                                            currentGameVersion,
                                            BackupGameVersion.ToString()
                                        );
                                    }
                                }
                            }
                        }
                        catch (Exception ex)
                        {
                            LogHelper.SendLog(ex);
                        }
                    }
                    CreateBackup(0, false);
                    if (!File.ReadAllText(backupFile0).Equals(File.ReadAllText(backupFile1)))
                    {
                        RestoreBackup(1, false);
                    }
                    else
                    {
                        LogHelper.SendLog("Nothing to restore");
                    }
                }
                else
                {
                    LogHelper.SendLog("Auto Restore failed, no Backup was found.");
                }
            }
            else
            {
                LogHelper.SendLog("Auto Restore is disabled...");
            }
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

        public static void CreateBackup(int profile, bool log = true)
        {
            logging = log;
            if (profile == 1)
            {
                NotificationSystem.Pop(
                    "starq-smc-game-settings-update",
                    delay: 1f,
                    text: LocalizedString.Id($"{Mod.Id}.Working")
                );
                NotificationSystem.Pop(
                    "starq-smc-mod-settings-update",
                    delay: 1f,
                    text: LocalizedString.Id($"{Mod.Id}.Working")
                );
            }
            string backupFile = profile switch
            {
                0 => backupFile0,
                1 => backupFile1,
                2 => backupFile2,
                3 => backupFile3,
                4 => backupFile4,
                5 => backupFile5,
                6 => backupFile6,
                7 => backupFile7,
                8 => backupFile8,
                9 => backupFile9,
                _ => backupFile1,
            };
            LogHelper.SendLog($"Creating Game Settings Backup: {Path.GetFileName(backupFile)}");
            string directoryPath = Path.GetDirectoryName(backupFile);
            if (!Directory.Exists(directoryPath))
            {
                if (log)
                    LogHelper.SendLog("ModsData folder not found, creating...");
                Directory.CreateDirectory(directoryPath);
            }
            SharedSettings sharedSettings = SharedSettings.instance;
            var AudioSettings = sharedSettings.audio;
            var GameAudioSettings = new GameAudioSettings
            {
                MasterVolume = AudioSettings.masterVolume,
                UiVolume = AudioSettings.uiVolume,
                MenuVolume = AudioSettings.menuVolume,
                IngameVolume = AudioSettings.ingameVolume,
                RadioActive = AudioSettings.radioActive,
                RadioVolume = AudioSettings.radioVolume,
                AmbienceVolume = AudioSettings.ambienceVolume,
                DisastersVolume = AudioSettings.disastersVolume,
                WorldVolume = AudioSettings.worldVolume,
                AudioGroupsVolume = AudioSettings.audioGroupsVolume,
                ServiceBuildingsVolume = AudioSettings.serviceBuildingsVolume,
                ClipMemoryBudget = AudioSettings.clipMemoryBudget,
            };
            if (log)
                LogHelper.SendLog("Collecting GameAudioSettings");
            var EditorSettings = sharedSettings.editor;
            var GameEditorSettings = new GameEditorSettings
            {
                PrefabPickerColumnCount = EditorSettings.prefabPickerColumnCount,
                AssetPickerColumnCount = EditorSettings.assetPickerColumnCount,
                InspectorWidth = EditorSettings.inspectorWidth,
                HierarchyWidth = EditorSettings.hierarchyWidth,
                AdvisorHeight = EditorSettings.advisorHeight,
                LowQualityTextureCompression = EditorSettings.lowQualityTextureCompression,
                ShownTutorials = EditorSettings.shownTutorials,
                ExpandedWorkspaceItems = EditorSettings.expandedWorkspaceItems,
            };
            if (log)
                LogHelper.SendLog("Collecting GameEditorSettings");
            var GameplaySettings = sharedSettings.gameplay;
            var GameGameplaySettings = new GameGameplaySettings
            {
                EdgeScrolling = GameplaySettings.edgeScrolling,
                EdgeScrollSensivity = GameplaySettings.edgeScrollingSensitivity,
                DayNightVisual = GameplaySettings.dayNightVisual,
                SnowVisual = GameplaySettings.snowVisual,
                PausedAfterLoading = GameplaySettings.pausedAfterLoading,
                ShowTutorials = GameplaySettings.showTutorials,
                ShowEditorTutorials = GameplaySettings.showEditorTutorials,
            };
            if (log)
                LogHelper.SendLog("Collecting GameGameplaySettings");
            var GeneralSettings = sharedSettings.general;
            var GameGeneralSettings = new GameGeneralSettings
            {
                AssetDatabaseAutoReloadMode = GeneralSettings.assetDatabaseAutoReloadMode,
                PerformancePreference = GeneralSettings.performancePreference,
                FpsMode = GeneralSettings.fpsMode,
                AutoSave = GeneralSettings.autoSave,
                AutoSaveInterval = GeneralSettings.autoSaveInterval,
                AutoSaveCount = GeneralSettings.autoSaveCount,
                AllowOptionalTelemetry = GeneralSettings.allowOptionalTelemetry,
            };
            if (log)
                LogHelper.SendLog("Collecting GameGeneralSettings");
            var DynamicResolutionQualitySettings =
                sharedSettings.graphics.GetQualitySetting<DynamicResolutionScaleSettings>();
            var GameDynamicResolutionQualitySettings = new GameDynamicResolutionQualitySettings
            {
                Enabled = DynamicResolutionQualitySettings.enabled,
                IsAdaptive = DynamicResolutionQualitySettings.isAdaptive,
                UpscaleFilter = DynamicResolutionQualitySettings.upscaleFilter,
                MinScale = DynamicResolutionQualitySettings.minScale,
            };
            if (log)
                LogHelper.SendLog("Collecting GameDynamicResolutionQualitySettings");
            var AntiAliasingQualitySettings =
                sharedSettings.graphics.GetQualitySetting<AntiAliasingQualitySettings>();
            var GameAntiAliasingQualitySettings = new GameAntiAliasingQualitySettings
            {
                AntiAliasingMethod = AntiAliasingQualitySettings.antiAliasingMethod,
                SmaaQuality = AntiAliasingQualitySettings.smaaQuality,
                OutlinesMSAA = AntiAliasingQualitySettings.outlinesMSAA,
            };
            if (log)
                LogHelper.SendLog("Collecting GameAntiAliasingQualitySettings");
            var CloudsQualitySettings =
                sharedSettings.graphics.GetQualitySetting<CloudsQualitySettings>();
            var GameCloudsQualitySettings = new GameCloudsQualitySettings
            {
                VolumetricCloudsEnabled = CloudsQualitySettings.volumetricCloudsEnabled,
                DistanceCloudsEnabled = CloudsQualitySettings.distanceCloudsEnabled,
                VolumetricCloudsShadows = CloudsQualitySettings.volumetricCloudsShadows,
                DistanceCloudsShadows = CloudsQualitySettings.distanceCloudsShadows,
            };
            if (log)
                LogHelper.SendLog("Collecting GameCloudsQualitySettings");
            var FogQualitySettings =
                sharedSettings.graphics.GetQualitySetting<FogQualitySettings>();
            var GameFogQualitySettings = new GameFogQualitySettings
            {
                Enabled = FogQualitySettings.enabled,
            };
            if (log)
                LogHelper.SendLog("Collecting GameFogQualitySettings");
            var VolumetricsQualitySettings =
                sharedSettings.graphics.GetQualitySetting<VolumetricsQualitySettings>();
            var GameVolumetricsQualitySettings = new GameVolumetricsQualitySettings
            {
                Enabled = VolumetricsQualitySettings.enabled,
                Budget = VolumetricsQualitySettings.budget,
                ResolutionDepthRatio = VolumetricsQualitySettings.resolutionDepthRatio,
            };
            if (log)
                LogHelper.SendLog("Collecting GameVolumetricsQualitySettings");
            var SSAOQualitySettings =
                sharedSettings.graphics.GetQualitySetting<SSAOQualitySettings>();
            var GameAmbientOcclustionQualitySettings = new GameAmbientOcclustionQualitySettings
            {
                Enabled = SSAOQualitySettings.enabled,
                MaxPixelRadius = SSAOQualitySettings.maxPixelRadius,
                Fullscreen = SSAOQualitySettings.fullscreen,
                StepCount = SSAOQualitySettings.stepCount,
            };
            if (log)
                LogHelper.SendLog("Collecting GameAmbientOcclustionQualitySettings");
            var SSGIQualitySettings =
                sharedSettings.graphics.GetQualitySetting<SSGIQualitySettings>();
            var GameIlluminationQualitySettings = new GameIlluminationQualitySettings
            {
                Enabled = SSGIQualitySettings.enabled,
                Fullscreen = SSGIQualitySettings.fullscreen,
                RaySteps = SSGIQualitySettings.raySteps,
                DenoiserRadius = SSGIQualitySettings.denoiserRadius,
                HalfResolutionPass = SSGIQualitySettings.halfResolutionPass,
                SecondDenoiserPass = SSGIQualitySettings.secondDenoiserPass,
                DepthBufferThickness = SSGIQualitySettings.depthBufferThickness,
            };
            if (log)
                LogHelper.SendLog("Collecting GameIlluminationQualitySettings");
            var SSRQualitySettings =
                sharedSettings.graphics.GetQualitySetting<SSRQualitySettings>();
            var GameReflectionQualitySettings = new GameReflectionQualitySettings
            {
                Enabled = SSRQualitySettings.enabled,
                EnabledTransparent = SSRQualitySettings.enabledTransparent,
                MaxRaySteps = SSRQualitySettings.maxRaySteps,
            };
            if (log)
                LogHelper.SendLog("Collecting GameReflectionQualitySettings");
            var DepthOfFieldQualitySettings =
                sharedSettings.graphics.GetQualitySetting<DepthOfFieldQualitySettings>();
            var GameDepthOfFieldQualitySettings = new GameDepthOfFieldQualitySettings
            {
                Enabled = DepthOfFieldQualitySettings.enabled,
                NearSampleCount = DepthOfFieldQualitySettings.nearSampleCount,
                NearMaxRadius = DepthOfFieldQualitySettings.nearMaxRadius,
                FarSampleCount = DepthOfFieldQualitySettings.farSampleCount,
                FarMaxRadius = DepthOfFieldQualitySettings.farMaxRadius,
                Resolution = DepthOfFieldQualitySettings.resolution,
                HighQualityFiltering = DepthOfFieldQualitySettings.highQualityFiltering,
            };
            if (log)
                LogHelper.SendLog("Collecting GameDepthOfFieldQualitySettings");
            var MotionBlurQualitySettings =
                sharedSettings.graphics.GetQualitySetting<MotionBlurQualitySettings>();
            var GameMotionBlurQualitySettings = new GameMotionBlurQualitySettings
            {
                Enabled = MotionBlurQualitySettings.enabled,
                SampleCount = MotionBlurQualitySettings.sampleCount,
            };
            if (log)
                LogHelper.SendLog("Collecting GameMotionBlurQualitySettings");
            var ShadowsQualitySettings =
                sharedSettings.graphics.GetQualitySetting<ShadowsQualitySettings>();
            var GameShadowsQualitySettings = new GameShadowsQualitySettings
            {
                Enabled = ShadowsQualitySettings.enabled,
                TerrainCastShadows = ShadowsQualitySettings.terrainCastShadows,
                DirectionalShadowResolution = ShadowsQualitySettings.directionalShadowResolution,
                ShadowCullingThresholdHeight = ShadowsQualitySettings.shadowCullingThresholdHeight,
                ShadowCullingThresholdVolume = ShadowsQualitySettings.shadowCullingThresholdVolume,
            };
            if (log)
                LogHelper.SendLog("Collecting GameShadowsQualitySettings");
            var TerrainQualitySettings =
                sharedSettings.graphics.GetQualitySetting<TerrainQualitySettings>();
            var GameTerrainQualitySettings = new GameTerrainQualitySettings
            {
                FinalTessellation = TerrainQualitySettings.finalTessellation,
                TargetPatchSize = TerrainQualitySettings.targetPatchSize,
            };
            if (log)
                LogHelper.SendLog("Collecting GameTerrainQualitySettings");
            var WaterQualitySettings =
                sharedSettings.graphics.GetQualitySetting<WaterQualitySettings>();
            var GameWaterQualitySettings = new GameWaterQualitySettings
            {
                Waterflow = WaterQualitySettings.waterflow,
                MaxTessellationFactor = WaterQualitySettings.maxTessellationFactor,
                TessellationFactorFadeStart = WaterQualitySettings.tessellationFactorFadeStart,
                TessellationFactorFadeRange = WaterQualitySettings.tessellationFactorFadeRange,
            };
            if (log)
                LogHelper.SendLog("Collecting GameWaterQualitySettings");
            var LevelOfDetailQualitySettings =
                sharedSettings.graphics.GetQualitySetting<LevelOfDetailQualitySettings>();
            var GameLevelOfDetailQualitySettings = new GameLevelOfDetailQualitySettings
            {
                LevelOfDetail = LevelOfDetailQualitySettings.levelOfDetail,
                LodCrossFade = LevelOfDetailQualitySettings.lodCrossFade,
                MaxLightCount = LevelOfDetailQualitySettings.maxLightCount,
                MeshMemoryBudget = LevelOfDetailQualitySettings.meshMemoryBudget,
                StrictMeshMemory = LevelOfDetailQualitySettings.strictMeshMemory,
            };
            if (log)
                LogHelper.SendLog("Collecting GameLevelOfDetailQualitySettings");
            //var GameAnimationQualitySetting = new GameAnimationQualitySetting
            //{
            //    MaxBoneInfuence = SharedSettings
            //        .instance.graphics.GetQualitySetting<AnimationQualitySettings>()
            //        .maxBoneInfuence,
            //};
            //if (log)
            //    LogHelper.SendLog("Collecting GameAnimationQualitySetting");
            var TextureQualitySettings =
                sharedSettings.graphics.GetQualitySetting<TextureQualitySettings>();
            var GameTextureQualitySettings = new GameTextureQualitySettings
            {
                Mipbias = TextureQualitySettings.mipbias,
                //FilterMode = TextureQualitySettings.filterMode,
            };
            if (log)
                LogHelper.SendLog("Collecting GameTextureQualitySettings");
            var GameQualitySettings = new GameQualitySettings()
            {
                GameDynamicResolutionQualitySettings = GameDynamicResolutionQualitySettings,
                GameAntiAliasingQualitySettings = GameAntiAliasingQualitySettings,
                GameCloudsQualitySettings = GameCloudsQualitySettings,
                GameFogQualitySettings = GameFogQualitySettings,
                GameVolumetricsQualitySettings = GameVolumetricsQualitySettings,
                GameAmbientOcclustionQualitySettings = GameAmbientOcclustionQualitySettings,
                GameIlluminationQualitySettings = GameIlluminationQualitySettings,
                GameReflectionQualitySettings = GameReflectionQualitySettings,
                GameDepthOfFieldQualitySettings = GameDepthOfFieldQualitySettings,
                GameMotionBlurQualitySettings = GameMotionBlurQualitySettings,
                GameShadowsQualitySettings = GameShadowsQualitySettings,
                GameTerrainQualitySettings = GameTerrainQualitySettings,
                GameWaterQualitySettings = GameWaterQualitySettings,
                GameLevelOfDetailQualitySettings = GameLevelOfDetailQualitySettings,
                //GameAnimationQualitySetting = GameAnimationQualitySetting,
                GameTextureQualitySettings = GameTextureQualitySettings,
            };
            if (log)
                LogHelper.SendLog("Collecting GameQualitySettings");
            var GraphicsSettings = sharedSettings.graphics;
            var GameGraphicsSettings = new GameGraphicsSettings()
            {
                DisplayIndex = GraphicsSettings.displayIndex,
                VSync = GraphicsSettings.vSync,
                MaxFrameLatency = GraphicsSettings.maxFrameLatency,
                CursorMode = GraphicsSettings.cursorMode,
                DepthOfFieldMode = GraphicsSettings.depthOfFieldMode,
                TiltShiftNearStart = GraphicsSettings.tiltShiftNearStart,
                TiltShiftNearEnd = GraphicsSettings.tiltShiftNearEnd,
                TiltShiftFarStart = GraphicsSettings.tiltShiftFarStart,
                TiltShiftFarEnd = GraphicsSettings.tiltShiftFarEnd,
                Upscaler = GraphicsSettings.upscaler,
                UpscalerQuality = GraphicsSettings.upscalerQuality,
                GameQualitySettings = GameQualitySettings,
            };
            if (log)
                LogHelper.SendLog("Collecting GameGraphicsSettings");
            var InputSettings = sharedSettings.input;
            var GameInputSettings = new GameInputSettings
            {
                ElevationDraggingEnabled = InputSettings.elevationDraggingEnabled,
                UseLegacyCamera = InputSettings.useLegacyCamera,
                MouseScrollSensitivity = InputSettings.mouseScrollSensitivity,
                KeyboardMoveSensitivity = InputSettings.keyboardMoveSensitivity,
                KeyboardRotateSensitivity = InputSettings.keyboardRotateSensitivity,
                KeyboardZoomSensitivity = InputSettings.keyboardZoomSensitivity,
                MouseMoveSensitivity = InputSettings.mouseMoveSensitivity,
                MouseRotateSensitivity = InputSettings.mouseRotateSensitivity,
                MouseZoomSensitivity = InputSettings.mouseZoomSensitivity,
                MouseInvertX = InputSettings.mouseInvertX,
                MouseInvertY = InputSettings.mouseInvertY,
                GamepadMoveSensitivity = InputSettings.gamepadMoveSensitivity,
                GamepadRotateSensitivity = InputSettings.gamepadRotateSensitivity,
                GamepadZoomSensitivity = InputSettings.gamepadZoomSensitivity,
                GamepadInvertX = InputSettings.gamepadInvertX,
                GamepadInvertY = InputSettings.gamepadInvertY,
            };
            if (log)
                LogHelper.SendLog("Collecting GameInputSettings");
            var InterfaceSettings = sharedSettings.userInterface;
            var GameInterfaceSettings = new GameInterfaceSettings
            {
                SavedInterfaceStyle = InterfaceSettings.savedInterfaceStyle,
                SavedInterfaceTransparency = InterfaceSettings.savedInterfaceTransparency,
                CurrentLocale = InterfaceSettings.currentLocale,
                UseLegacyInterface = InterfaceSettings.useLegacyInterface,
                InterfaceStyle = InterfaceSettings.interfaceStyle,
                InterfaceTransparency = InterfaceSettings.interfaceTransparency,
                InterfaceScaling = InterfaceSettings.interfaceScaling,
                TextScale = InterfaceSettings.textScale,
                ToolbarScale = InterfaceSettings.toolbarScale,
                UnlockHighlightsEnabled = InterfaceSettings.unlockHighlightsEnabled,
                ChirperPopupsEnabled = InterfaceSettings.chirperPopupsEnabled,
                InputHintsType = InterfaceSettings.inputHintsType,
                KeyboardLayout = InterfaceSettings.keyboardLayout,
                TimeFormat = InterfaceSettings.timeFormat,
                TemperatureUnit = InterfaceSettings.temperatureUnit,
                UnitSystem = InterfaceSettings.unitSystem,
                BlockingPopupsEnabled = InterfaceSettings.blockingPopupsEnabled,
                AssetEditorInspectorsCollapsed = InterfaceSettings.assetEditorInspectorsCollapsed,
            };
            if (log)
                LogHelper.SendLog("Collecting GameInterfaceSettings");
            var UserState = sharedSettings.userState;
            var GameUserState = new GameUserState
            {
                AutoplayTutorials = UserState.autoplayTutorials,
                LastCloudTarget = UserState.lastCloudTarget,
                LeftHandTraffic = UserState.leftHandTraffic,
                NaturalDisasters = UserState.naturalDisasters,
                UnlockAll = UserState.unlockAll,
                UnlimitedMoney = UserState.unlimitedMoney,
                UnlockMapTiles = UserState.unlockMapTiles,
                SeenWhatsNew = UserState.seenWhatsNew ?? new List<string>(),
                ZoneFillAlphas = UserState.zoneFillAlphas,
                ZoneEdgeAlphas = UserState.zoneEdgeAlphas,
            };
            if (log)
                LogHelper.SendLog("Collecting GameUserState");
            var GameSettings = new GameSettings
            {
                GameVersion = Game.Version.current.version,
                LastUpdated = DateTime.Now.ToLongDateString(),
                GameAudioSettings = GameAudioSettings,
                GameEditorSettings = GameEditorSettings,
                GameGameplaySettings = GameGameplaySettings,
                GameGeneralSettings = GameGeneralSettings,
                GameGraphicsSettings = GameGraphicsSettings,
                GameInputSettings = GameInputSettings,
                GameInterfaceSettings = GameInterfaceSettings,
                GameUserState = GameUserState,
            };
            if (log)
                LogHelper.SendLog("Collecting GameSettings");
            try
            {
                string jsonString = JsonConvert.SerializeObject(GameSettings, Formatting.Indented);
                File.WriteAllText(backupFile, jsonString);
                LogHelper.SendLog(
                    $"Game Settings backup created successfully: {Path.GetFileName(backupFile)}"
                );
            }
            catch (Exception ex)
            {
                LogHelper.SendLog(ex);
            }
        }

        public void RestoreBackup(int profile, bool log = true)
        {
            logging = log;
            i = 0;
            string backupFile = profile switch
            {
                0 => backupFile0,
                1 => backupFile1,
                2 => backupFile2,
                3 => backupFile3,
                4 => backupFile4,
                5 => backupFile5,
                6 => backupFile6,
                7 => backupFile7,
                8 => backupFile8,
                9 => backupFile9,
                _ => backupFile1,
            };
            if (!File.Exists(backupFile))
            {
                LogHelper.SendLog(
                    "Trying to Restore Backup, when Backup file is not found.",
                    LogLevel.Error
                );
                return;
            }

            LogHelper.SendLog($"Restoring Backup {Path.GetFileName(backupFile)}");
            string jsonString = File.ReadAllText(backupFile);

            try
            {
                JObject jsonObject = JObject.Parse(jsonString);

                if (jsonObject["GameAudioSettings"] != null)
                {
                    GameAudioSettings GameAudioSettings = jsonObject["GameAudioSettings"]
                        .ToObject<GameAudioSettings>();
                    if (
                        jsonObject["GameAudioSettings"]["MasterVolume"] != null
                        && SharedSettings.instance.audio.masterVolume
                            != GameAudioSettings.MasterVolume
                    )
                    {
                        i++;
                        if (log)
                            LogHelper.SendLog(
                                $"Restoring 'audio.masterVolume'=> '{GameAudioSettings.MasterVolume}'"
                            );
                        SharedSettings.instance.audio.masterVolume = GameAudioSettings.MasterVolume;
                    }
                    if (
                        jsonObject["GameAudioSettings"]["UiVolume"] != null
                        && SharedSettings.instance.audio.uiVolume != GameAudioSettings.UiVolume
                    )
                    {
                        i++;
                        if (log)
                            LogHelper.SendLog(
                                $"Restoring 'audio.uiVolume'=> '{GameAudioSettings.UiVolume}'"
                            );
                        SharedSettings.instance.audio.uiVolume = GameAudioSettings.UiVolume;
                    }
                    if (
                        jsonObject["GameAudioSettings"]["MenuVolume"] != null
                        && SharedSettings.instance.audio.menuVolume != GameAudioSettings.MenuVolume
                    )
                    {
                        i++;
                        if (log)
                            LogHelper.SendLog(
                                $"Restoring 'audio.menuVolume'=> '{GameAudioSettings.MenuVolume}'"
                            );
                        SharedSettings.instance.audio.menuVolume = GameAudioSettings.MenuVolume;
                    }
                    if (
                        jsonObject["GameAudioSettings"]["IngameVolume"] != null
                        && SharedSettings.instance.audio.ingameVolume
                            != GameAudioSettings.IngameVolume
                    )
                    {
                        i++;
                        if (log)
                            LogHelper.SendLog(
                                $"Restoring 'audio.ingameVolume'=> '{GameAudioSettings.IngameVolume}'"
                            );
                        SharedSettings.instance.audio.ingameVolume = GameAudioSettings.IngameVolume;
                    }
                    if (
                        jsonObject["GameAudioSettings"]["RadioActive"] != null
                        && SharedSettings.instance.audio.radioActive
                            != GameAudioSettings.RadioActive
                    )
                    {
                        i++;
                        if (log)
                            LogHelper.SendLog(
                                $"Restoring 'audio.radioActive'=> '{GameAudioSettings.RadioActive}'"
                            );
                        SharedSettings.instance.audio.radioActive = GameAudioSettings.RadioActive;
                    }
                    if (
                        jsonObject["GameAudioSettings"]["RadioVolume"] != null
                        && SharedSettings.instance.audio.radioVolume
                            != GameAudioSettings.RadioVolume
                    )
                    {
                        i++;
                        if (log)
                            LogHelper.SendLog(
                                $"Restoring 'audio.radioVolume'=> '{GameAudioSettings.RadioVolume}'"
                            );
                        SharedSettings.instance.audio.radioVolume = GameAudioSettings.RadioVolume;
                    }
                    if (
                        jsonObject["GameAudioSettings"]["AmbienceVolume"] != null
                        && SharedSettings.instance.audio.ambienceVolume
                            != GameAudioSettings.AmbienceVolume
                    )
                    {
                        i++;
                        if (log)
                            LogHelper.SendLog(
                                $"Restoring 'audio.ambienceVolume'=> '{GameAudioSettings.AmbienceVolume}'"
                            );
                        SharedSettings.instance.audio.ambienceVolume =
                            GameAudioSettings.AmbienceVolume;
                    }
                    if (
                        jsonObject["GameAudioSettings"]["DisastersVolume"] != null
                        && SharedSettings.instance.audio.disastersVolume
                            != GameAudioSettings.DisastersVolume
                    )
                    {
                        i++;
                        if (log)
                            LogHelper.SendLog(
                                $"Restoring 'audio.disastersVolume'=> '{GameAudioSettings.DisastersVolume}'"
                            );
                        SharedSettings.instance.audio.disastersVolume =
                            GameAudioSettings.DisastersVolume;
                    }
                    if (
                        jsonObject["GameAudioSettings"]["WorldVolume"] != null
                        && SharedSettings.instance.audio.worldVolume
                            != GameAudioSettings.WorldVolume
                    )
                    {
                        i++;
                        if (log)
                            LogHelper.SendLog(
                                $"Restoring 'audio.worldVolume'=> '{GameAudioSettings.WorldVolume}'"
                            );
                        SharedSettings.instance.audio.worldVolume = GameAudioSettings.WorldVolume;
                    }
                    if (
                        jsonObject["GameAudioSettings"]["AudioGroupsVolume"] != null
                        && SharedSettings.instance.audio.audioGroupsVolume
                            != GameAudioSettings.AudioGroupsVolume
                    )
                    {
                        i++;
                        if (log)
                            LogHelper.SendLog(
                                $"Restoring 'audio.audioGroupsVolume'=> '{GameAudioSettings.AudioGroupsVolume}'"
                            );
                        SharedSettings.instance.audio.audioGroupsVolume =
                            GameAudioSettings.AudioGroupsVolume;
                    }
                    if (
                        jsonObject["GameAudioSettings"]["ServiceBuildingsVolume"] != null
                        && SharedSettings.instance.audio.serviceBuildingsVolume
                            != GameAudioSettings.ServiceBuildingsVolume
                    )
                    {
                        i++;
                        if (log)
                            LogHelper.SendLog(
                                $"Restoring 'audio.serviceBuildingsVolume'=> '{GameAudioSettings.ServiceBuildingsVolume}'"
                            );
                        SharedSettings.instance.audio.serviceBuildingsVolume =
                            GameAudioSettings.ServiceBuildingsVolume;
                    }
                    if (
                        jsonObject["GameAudioSettings"]["ClipMemoryBudget"] != null
                        && SharedSettings.instance.audio.clipMemoryBudget
                            != GameAudioSettings.ClipMemoryBudget
                    )
                    {
                        i++;
                        if (log)
                            LogHelper.SendLog(
                                $"Restoring 'audio.clipMemoryBudget'=> '{GameAudioSettings.ClipMemoryBudget}'"
                            );
                        SharedSettings.instance.audio.clipMemoryBudget =
                            GameAudioSettings.ClipMemoryBudget;
                    }
                }

                if (jsonObject["GameEditorSettings"] != null)
                {
                    GameEditorSettings GameEditorSettings = jsonObject["GameEditorSettings"]
                        .ToObject<GameEditorSettings>();
                    if (
                        jsonObject["GameEditorSettings"]["PrefabPickerColumnCount"] != null
                        && SharedSettings.instance.editor.prefabPickerColumnCount
                            != GameEditorSettings.PrefabPickerColumnCount
                    )
                    {
                        i++;
                        if (log)
                            LogHelper.SendLog(
                                $"Restoring 'editor.assetPickerColumnCount'=> '{GameEditorSettings.PrefabPickerColumnCount}'"
                            );
                        SharedSettings.instance.editor.prefabPickerColumnCount =
                            GameEditorSettings.PrefabPickerColumnCount;
                    }
                    //if (
                    //    jsonObject["GameEditorSettings"]["PrefabPickerFavorites"] != null
                    //    && SharedSettings.instance.editor.prefabPickerFavorites
                    //        != GameEditorSettings.PrefabPickerFavorites
                    //)
                    //{
                    //    i++;
                    //    if (log)
                    //        LogHelper.SendLog(
                    //            $"Restoring 'editor.prefabPickerFavorites'=> '{GameEditorSettings.PrefabPickerFavorites}'"
                    //        );
                    //    SharedSettings.instance.editor.prefabPickerFavorites =
                    //        GameEditorSettings.PrefabPickerFavorites;
                    //}
                    if (
                        jsonObject["GameEditorSettings"]["AssetPickerColumnCount"] != null
                        && SharedSettings.instance.editor.assetPickerColumnCount
                            != GameEditorSettings.AssetPickerColumnCount
                    )
                    {
                        i++;
                        if (log)
                            LogHelper.SendLog(
                                $"Restoring 'editor.assetPickerColumnCount'=> '{GameEditorSettings.AssetPickerColumnCount}'"
                            );
                        SharedSettings.instance.editor.assetPickerColumnCount =
                            GameEditorSettings.AssetPickerColumnCount;
                    }
                    //if (
                    //    jsonObject["GameEditorSettings"]["AssetPickerFavorites"] != null
                    //    && SharedSettings.instance.editor.assetPickerFavorites
                    //        != GameEditorSettings.AssetPickerFavorites
                    //)
                    //{
                    //    i++;
                    //    if (log)
                    //        LogHelper.SendLog(
                    //            $"Restoring 'editor.assetPickerFavorites'=> '{GameEditorSettings.AssetPickerFavorites}'"
                    //        );
                    //    SharedSettings.instance.editor.assetPickerFavorites =
                    //        GameEditorSettings.AssetPickerFavorites;
                    //}
                    if (
                        jsonObject["GameEditorSettings"]["InspectorWidth"] != null
                        && SharedSettings.instance.editor.inspectorWidth
                            != GameEditorSettings.InspectorWidth
                    )
                    {
                        i++;
                        if (log)
                            LogHelper.SendLog(
                                $"Restoring 'editor.inspectorWidth'=> '{GameEditorSettings.InspectorWidth}'"
                            );
                        SharedSettings.instance.editor.inspectorWidth =
                            GameEditorSettings.InspectorWidth;
                    }
                    if (
                        jsonObject["GameEditorSettings"]["HierarchyWidth"] != null
                        && SharedSettings.instance.editor.hierarchyWidth
                            != GameEditorSettings.HierarchyWidth
                    )
                    {
                        i++;
                        if (log)
                            LogHelper.SendLog(
                                $"Restoring 'editor.hierarchyWidth'=> '{GameEditorSettings.HierarchyWidth}'"
                            );
                        SharedSettings.instance.editor.hierarchyWidth =
                            GameEditorSettings.HierarchyWidth;
                    }
                    //if (
                    //    jsonObject["GameEditorSettings"]["UseParallelImport"] != null
                    //    && SharedSettings.instance.editor.useParallelImport
                    //        != GameEditorSettings.UseParallelImport
                    //)
                    //{
                    //    i++;
                    //    if (log)
                    //        LogHelper.SendLog(
                    //            $"Restoring 'editor.useParallelImport'=> '{GameEditorSettings.UseParallelImport}'"
                    //        );
                    //    SharedSettings.instance.editor.useParallelImport =
                    //        GameEditorSettings.UseParallelImport;
                    //}
                    if (
                        jsonObject["GameEditorSettings"]["LowQualityTextureCompression"] != null
                        && SharedSettings.instance.editor.lowQualityTextureCompression
                            != GameEditorSettings.LowQualityTextureCompression
                    )
                    {
                        i++;
                        if (log)
                            LogHelper.SendLog(
                                $"Restoring 'editor.lowQualityTextureCompression'=> '{GameEditorSettings.LowQualityTextureCompression}'"
                            );
                        SharedSettings.instance.editor.lowQualityTextureCompression =
                            GameEditorSettings.LowQualityTextureCompression;
                    }
                    //if (
                    //    jsonObject["GameEditorSettings"]["LastSelectedProjectRootDirectory"] != null
                    //    && SharedSettings.instance.editor.lastSelectedProjectRootDirectory
                    //        != GameEditorSettings.LastSelectedProjectRootDirectory
                    //)
                    //{
                    //    i++;
                    //    if (log)
                    //        LogHelper.SendLog(
                    //            $"Restoring 'editor.lastSelectedProjectRootDirectory'=> '{GameEditorSettings.LastSelectedProjectRootDirectory}'"
                    //        );
                    //    SharedSettings.instance.editor.lastSelectedProjectRootDirectory =
                    //        GameEditorSettings.LastSelectedProjectRootDirectory;
                    //}
                    //if (
                    //    jsonObject["GameEditorSettings"]["LastSelectedImportDirectory"] != null
                    //    && SharedSettings.instance.editor.lastSelectedImportDirectory
                    //        != GameEditorSettings.LastSelectedImportDirectory
                    //)
                    //{
                    //    i++;
                    //    if (log)
                    //        LogHelper.SendLog(
                    //            $"Restoring 'editor.lastSelectedImportDirectory'=> '{GameEditorSettings.LastSelectedImportDirectory}'"
                    //        );
                    //    SharedSettings.instance.editor.lastSelectedImportDirectory =
                    //        GameEditorSettings.LastSelectedImportDirectory;
                    //}
                }

                if (jsonObject["GameGameplaySettings"] != null)
                {
                    GameGameplaySettings GameGameplaySettings = jsonObject["GameGameplaySettings"]
                        .ToObject<GameGameplaySettings>();
                    if (
                        jsonObject["GameGameplaySettings"]["EdgeScrolling"] != null
                        && SharedSettings.instance.gameplay.edgeScrolling
                            != GameGameplaySettings.EdgeScrolling
                    )
                    {
                        i++;
                        if (log)
                            LogHelper.SendLog(
                                $"Restoring 'gameplay.edgeScrolling'=> '{GameGameplaySettings.EdgeScrolling}'"
                            );
                        SharedSettings.instance.gameplay.edgeScrolling =
                            GameGameplaySettings.EdgeScrolling;
                    }
                    if (
                        jsonObject["GameGameplaySettings"]["EdgeScrollSensivity"] != null
                        && SharedSettings.instance.gameplay.edgeScrollingSensitivity
                            != GameGameplaySettings.EdgeScrollSensivity
                    )
                    {
                        i++;
                        if (log)
                            LogHelper.SendLog(
                                $"Restoring 'gameplay.edgeScrollingSensitivity'=> '{GameGameplaySettings.EdgeScrollSensivity}'"
                            );
                        SharedSettings.instance.gameplay.edgeScrollingSensitivity =
                            GameGameplaySettings.EdgeScrollSensivity;
                    }
                    if (
                        jsonObject["GameGameplaySettings"]["DayNightVisual"] != null
                        && SharedSettings.instance.gameplay.dayNightVisual
                            != GameGameplaySettings.DayNightVisual
                    )
                    {
                        i++;
                        if (log)
                            LogHelper.SendLog(
                                $"Restoring 'gameplay.dayNightVisual'=> '{GameGameplaySettings.DayNightVisual}'"
                            );
                        SharedSettings.instance.gameplay.dayNightVisual =
                            GameGameplaySettings.DayNightVisual;
                    }
                    if (
                        jsonObject["GameGameplaySettings"]["SnowVisual"] != null
                        && SharedSettings.instance.gameplay.snowVisual
                            != GameGameplaySettings.SnowVisual
                    )
                    {
                        i++;
                        if (log)
                            LogHelper.SendLog(
                                $"Restoring 'gameplay.snowVisual'=> '{GameGameplaySettings.SnowVisual}'"
                            );
                        SharedSettings.instance.gameplay.snowVisual =
                            GameGameplaySettings.SnowVisual;
                    }
                    if (
                        jsonObject["GameGameplaySettings"]["PausedAfterLoading"] != null
                        && SharedSettings.instance.gameplay.pausedAfterLoading
                            != GameGameplaySettings.PausedAfterLoading
                    )
                    {
                        i++;
                        if (log)
                            LogHelper.SendLog(
                                $"Restoring 'gameplay.pausedAfterLoading'=> '{GameGameplaySettings.PausedAfterLoading}'"
                            );
                        SharedSettings.instance.gameplay.pausedAfterLoading =
                            GameGameplaySettings.PausedAfterLoading;
                    }
                    if (
                        jsonObject["GameGameplaySettings"]["ShowTutorials"] != null
                        && SharedSettings.instance.gameplay.showTutorials
                            != GameGameplaySettings.ShowTutorials
                    )
                    {
                        i++;
                        if (log)
                            LogHelper.SendLog(
                                $"Restoring 'gameplay.showTutorials'=> '{GameGameplaySettings.ShowTutorials}'"
                            );
                        SharedSettings.instance.gameplay.showTutorials =
                            GameGameplaySettings.ShowTutorials;
                    }
                    if (
                        jsonObject["GameGameplaySettings"]["ShowEditorTutorials"] != null
                        && SharedSettings.instance.gameplay.showEditorTutorials
                            != GameGameplaySettings.ShowEditorTutorials
                    )
                    {
                        i++;
                        if (log)
                            LogHelper.SendLog(
                                $"Restoring 'gameplay.showEditorTutorials'=> '{GameGameplaySettings.ShowEditorTutorials}'"
                            );
                        SharedSettings.instance.gameplay.showEditorTutorials =
                            GameGameplaySettings.ShowEditorTutorials;
                    }
                }

                if (jsonObject["GameGeneralSettings"] != null)
                {
                    GameGeneralSettings GameGeneralSettings = jsonObject["GameGeneralSettings"]
                        .ToObject<GameGeneralSettings>();
                    if (
                        jsonObject["GameGeneralSettings"]["AssetDatabaseAutoReloadMode"] != null
                        && SharedSettings.instance.general.assetDatabaseAutoReloadMode
                            != GameGeneralSettings.AssetDatabaseAutoReloadMode
                    )
                    {
                        i++;
                        if (log)
                            LogHelper.SendLog(
                                $"Restoring 'general.assetDatabaseAutoReloadMode'=> '{GameGeneralSettings.AssetDatabaseAutoReloadMode}'"
                            );
                        SharedSettings.instance.general.assetDatabaseAutoReloadMode =
                            GameGeneralSettings.AssetDatabaseAutoReloadMode;
                    }
                    if (
                        jsonObject["GameGeneralSettings"]["PerformancePreference"] != null
                        && SharedSettings.instance.general.performancePreference
                            != GameGeneralSettings.PerformancePreference
                    )
                    {
                        i++;
                        if (log)
                            LogHelper.SendLog(
                                $"Restoring 'general.performancePreference'=> '{GameGeneralSettings.PerformancePreference}'"
                            );
                        SharedSettings.instance.general.performancePreference =
                            GameGeneralSettings.PerformancePreference;
                    }
                    if (
                        jsonObject["GameGeneralSettings"]["FpsMode"] != null
                        && SharedSettings.instance.general.fpsMode != GameGeneralSettings.FpsMode
                    )
                    {
                        i++;
                        if (log)
                            LogHelper.SendLog(
                                $"Restoring 'general.fpsMode'=> '{GameGeneralSettings.FpsMode}'"
                            );
                        SharedSettings.instance.general.fpsMode = GameGeneralSettings.FpsMode;
                    }
                    if (
                        jsonObject["GameGeneralSettings"]["AutoSave"] != null
                        && SharedSettings.instance.general.autoSave != GameGeneralSettings.AutoSave
                    )
                    {
                        i++;
                        if (log)
                            LogHelper.SendLog(
                                $"Restoring 'general.autoSave'=> '{GameGeneralSettings.AutoSave}'"
                            );
                        SharedSettings.instance.general.autoSave = GameGeneralSettings.AutoSave;
                    }
                    if (
                        jsonObject["GameGeneralSettings"]["AutoSaveInterval"] != null
                        && SharedSettings.instance.general.autoSaveInterval
                            != GameGeneralSettings.AutoSaveInterval
                    )
                    {
                        i++;
                        if (log)
                            LogHelper.SendLog(
                                $"Restoring 'general.autoSaveInterval'=> '{GameGeneralSettings.AutoSaveInterval}'"
                            );
                        SharedSettings.instance.general.autoSaveInterval =
                            GameGeneralSettings.AutoSaveInterval;
                    }
                    if (
                        jsonObject["GameGeneralSettings"]["AutoSaveCount"] != null
                        && SharedSettings.instance.general.autoSaveCount
                            != GameGeneralSettings.AutoSaveCount
                    )
                    {
                        i++;
                        if (log)
                            LogHelper.SendLog(
                                $"Restoring 'general.autoSaveCount'=> '{GameGeneralSettings.AutoSaveCount}'"
                            );
                        SharedSettings.instance.general.autoSaveCount =
                            GameGeneralSettings.AutoSaveCount;
                    }
                    if (
                        jsonObject["GameGeneralSettings"]["AllowOptionalTelemetry"] != null
                        && SharedSettings.instance.general.allowOptionalTelemetry
                            != GameGeneralSettings.AllowOptionalTelemetry
                    )
                    {
                        i++;
                        if (log)
                            LogHelper.SendLog(
                                $"Restoring 'general.allowOptionalTelemetry'=> '{GameGeneralSettings.AllowOptionalTelemetry}'"
                            );
                        SharedSettings.instance.general.allowOptionalTelemetry =
                            GameGeneralSettings.AllowOptionalTelemetry;
                    }
                }

                if (jsonObject["GameGraphicsSettings"] != null)
                {
                    GameGraphicsSettings GameGraphicsSettings = jsonObject["GameGraphicsSettings"]
                        .ToObject<GameGraphicsSettings>();
                    if (
                        jsonObject["GameGraphicsSettings"]["DisplayIndex"] != null
                        && SharedSettings.instance.graphics.displayIndex
                            != GameGraphicsSettings.DisplayIndex
                    )
                    {
                        i++;
                        if (log)
                            LogHelper.SendLog(
                                $"Restoring 'graphics.displayIndex'=> '{GameGraphicsSettings.DisplayIndex}'"
                            );
                        SharedSettings.instance.graphics.displayIndex =
                            GameGraphicsSettings.DisplayIndex;
                    }
                    if (
                        jsonObject["GameGraphicsSettings"]["VSync"] != null
                        && SharedSettings.instance.graphics.vSync != GameGraphicsSettings.VSync
                    )
                    {
                        i++;
                        if (log)
                            LogHelper.SendLog(
                                $"Restoring 'graphics.vSync'=> '{GameGraphicsSettings.VSync}'"
                            );
                        SharedSettings.instance.graphics.vSync = GameGraphicsSettings.VSync;
                    }
                    if (
                        jsonObject["GameGraphicsSettings"]["MaxFrameLatency"] != null
                        && SharedSettings.instance.graphics.maxFrameLatency
                            != GameGraphicsSettings.MaxFrameLatency
                    )
                    {
                        i++;
                        if (log)
                            LogHelper.SendLog(
                                $"Restoring 'graphics.maxFrameLatency'=> '{GameGraphicsSettings.MaxFrameLatency}'"
                            );
                        SharedSettings.instance.graphics.maxFrameLatency =
                            GameGraphicsSettings.MaxFrameLatency;
                    }
                    if (
                        jsonObject["GameGraphicsSettings"]["CursorMode"] != null
                        && SharedSettings.instance.graphics.cursorMode
                            != GameGraphicsSettings.CursorMode
                    )
                    {
                        i++;
                        if (log)
                            LogHelper.SendLog(
                                $"Restoring 'graphics.cursorMode'=> '{GameGraphicsSettings.CursorMode}'"
                            );
                        SharedSettings.instance.graphics.cursorMode =
                            GameGraphicsSettings.CursorMode;
                    }
                    if (
                        jsonObject["GameGraphicsSettings"]["DepthOfFieldMode"] != null
                        && SharedSettings.instance.graphics.depthOfFieldMode
                            != GameGraphicsSettings.DepthOfFieldMode
                    )
                    {
                        i++;
                        if (log)
                            LogHelper.SendLog(
                                $"Restoring 'graphics.depthOfFieldMode'=> '{GameGraphicsSettings.DepthOfFieldMode}'"
                            );
                        SharedSettings.instance.graphics.depthOfFieldMode =
                            GameGraphicsSettings.DepthOfFieldMode;
                    }
                    if (
                        jsonObject["GameGraphicsSettings"]["TiltShiftNearStart"] != null
                        && SharedSettings.instance.graphics.tiltShiftNearStart
                            != GameGraphicsSettings.TiltShiftNearStart
                    )
                    {
                        i++;
                        if (log)
                            LogHelper.SendLog(
                                $"Restoring 'graphics.tiltShiftNearStart'=> '{GameGraphicsSettings.TiltShiftNearStart}'"
                            );
                        SharedSettings.instance.graphics.tiltShiftNearStart =
                            GameGraphicsSettings.TiltShiftNearStart;
                    }
                    if (
                        jsonObject["GameGraphicsSettings"]["TiltShiftNearEnd"] != null
                        && SharedSettings.instance.graphics.tiltShiftNearEnd
                            != GameGraphicsSettings.TiltShiftNearEnd
                    )
                    {
                        i++;
                        if (log)
                            LogHelper.SendLog(
                                $"Restoring 'graphics.tiltShiftNearEnd'=> '{GameGraphicsSettings.TiltShiftNearEnd}'"
                            );
                        SharedSettings.instance.graphics.tiltShiftNearEnd =
                            GameGraphicsSettings.TiltShiftNearEnd;
                    }
                    if (
                        jsonObject["GameGraphicsSettings"]["TiltShiftFarStart"] != null
                        && SharedSettings.instance.graphics.tiltShiftFarStart
                            != GameGraphicsSettings.TiltShiftFarStart
                    )
                    {
                        i++;
                        if (log)
                            LogHelper.SendLog(
                                $"Restoring 'graphics.tiltShiftFarStart'=> '{GameGraphicsSettings.TiltShiftFarStart}'"
                            );
                        SharedSettings.instance.graphics.tiltShiftFarStart =
                            GameGraphicsSettings.TiltShiftFarStart;
                    }
                    if (
                        jsonObject["GameGraphicsSettings"]["TiltShiftFarEnd"] != null
                        && SharedSettings.instance.graphics.tiltShiftFarEnd
                            != GameGraphicsSettings.TiltShiftFarEnd
                    )
                    {
                        i++;
                        if (log)
                            LogHelper.SendLog(
                                $"Restoring 'graphics.tiltShiftFarEnd'=> '{GameGraphicsSettings.TiltShiftFarEnd}'"
                            );
                        SharedSettings.instance.graphics.tiltShiftFarEnd =
                            GameGraphicsSettings.TiltShiftFarEnd;
                    }
                    if (
                        jsonObject["GameGraphicsSettings"]["Upscaler"] != null
                        && SharedSettings.instance.graphics.upscaler
                            != GameGraphicsSettings.Upscaler
                    )
                    {
                        i++;
                        if (log)
                            LogHelper.SendLog(
                                $"Restoring 'graphics.upscaler'=> '{GameGraphicsSettings.Upscaler}'"
                            );
                        SharedSettings.instance.graphics.upscaler = GameGraphicsSettings.Upscaler;
                    }
                    if (
                        jsonObject["GameGraphicsSettings"]["UpscalerQuality"] != null
                        && SharedSettings.instance.graphics.upscalerQuality
                            != GameGraphicsSettings.UpscalerQuality
                    )
                    {
                        i++;
                        if (log)
                            LogHelper.SendLog(
                                $"Restoring 'graphics.upscalerQuality'=> '{GameGraphicsSettings.UpscalerQuality}'"
                            );
                        SharedSettings.instance.graphics.upscalerQuality =
                            GameGraphicsSettings.UpscalerQuality;
                    }
                    if (jsonObject["GameGraphicsSettings"]["GameQualitySettings"] != null)
                    {
                        GameDynamicResolutionQualitySettings GameDynamicResolutionQualitySettings =
                            jsonObject["GameGraphicsSettings"]
                                ["GameQualitySettings"]["GameDynamicResolutionQualitySettings"]
                                .ToObject<GameDynamicResolutionQualitySettings>();
                        GameAntiAliasingQualitySettings GameAntiAliasingQualitySettings =
                            jsonObject["GameGraphicsSettings"]
                                ["GameQualitySettings"]["GameAntiAliasingQualitySettings"]
                                .ToObject<GameAntiAliasingQualitySettings>();
                        GameCloudsQualitySettings GameCloudsQualitySettings = jsonObject[
                            "GameGraphicsSettings"
                        ]
                            ["GameQualitySettings"]["GameCloudsQualitySettings"]
                            .ToObject<GameCloudsQualitySettings>();
                        GameFogQualitySettings GameFogQualitySettings = jsonObject[
                            "GameGraphicsSettings"
                        ]
                            ["GameQualitySettings"]["GameFogQualitySettings"]
                            .ToObject<GameFogQualitySettings>();
                        GameVolumetricsQualitySettings GameVolumetricsQualitySettings = jsonObject[
                            "GameGraphicsSettings"
                        ]
                            ["GameQualitySettings"]["GameVolumetricsQualitySettings"]
                            .ToObject<GameVolumetricsQualitySettings>();
                        GameAmbientOcclustionQualitySettings GameAmbientOcclustionQualitySettings =
                            jsonObject["GameGraphicsSettings"]
                                ["GameQualitySettings"]["GameAmbientOcclustionQualitySettings"]
                                .ToObject<GameAmbientOcclustionQualitySettings>();
                        GameIlluminationQualitySettings GameIlluminationQualitySettings =
                            jsonObject["GameGraphicsSettings"]
                                ["GameQualitySettings"]["GameIlluminationQualitySettings"]
                                .ToObject<GameIlluminationQualitySettings>();
                        GameReflectionQualitySettings GameReflectionQualitySettings = jsonObject[
                            "GameGraphicsSettings"
                        ]
                            ["GameQualitySettings"]["GameReflectionQualitySettings"]
                            .ToObject<GameReflectionQualitySettings>();
                        GameDepthOfFieldQualitySettings GameDepthOfFieldQualitySettings =
                            jsonObject["GameGraphicsSettings"]
                                ["GameQualitySettings"]["GameDepthOfFieldQualitySettings"]
                                .ToObject<GameDepthOfFieldQualitySettings>();
                        GameMotionBlurQualitySettings GameMotionBlurQualitySettings = jsonObject[
                            "GameGraphicsSettings"
                        ]
                            ["GameQualitySettings"]["GameMotionBlurQualitySettings"]
                            .ToObject<GameMotionBlurQualitySettings>();
                        GameShadowsQualitySettings GameShadowsQualitySettings = jsonObject[
                            "GameGraphicsSettings"
                        ]
                            ["GameQualitySettings"]["GameShadowsQualitySettings"]
                            .ToObject<GameShadowsQualitySettings>();
                        GameTerrainQualitySettings GameTerrainQualitySettings = jsonObject[
                            "GameGraphicsSettings"
                        ]
                            ["GameQualitySettings"]["GameTerrainQualitySettings"]
                            .ToObject<GameTerrainQualitySettings>();
                        GameWaterQualitySettings GameWaterQualitySettings = jsonObject[
                            "GameGraphicsSettings"
                        ]
                            ["GameQualitySettings"]["GameWaterQualitySettings"]
                            .ToObject<GameWaterQualitySettings>();
                        GameLevelOfDetailQualitySettings GameLevelOfDetailQualitySettings =
                            jsonObject["GameGraphicsSettings"]
                                ["GameQualitySettings"]["GameLevelOfDetailQualitySettings"]
                                .ToObject<GameLevelOfDetailQualitySettings>();
                        //GameAnimationQualitySetting GameAnimationQualitySetting = jsonObject[
                        //    "GameGraphicsSettings"
                        //]
                        //    ["GameQualitySettings"]["GameAnimationQualitySetting"]
                        //    .ToObject<GameAnimationQualitySetting>();
                        GameTextureQualitySettings GameTextureQualitySettings = jsonObject[
                            "GameGraphicsSettings"
                        ]
                            ["GameQualitySettings"]["GameTextureQualitySettings"]
                            .ToObject<GameTextureQualitySettings>();

                        if (
                            jsonObject["GameGraphicsSettings"]["GameQualitySettings"][
                                "GameDynamicResolutionQualitySettings"
                            ]["Enabled"] != null
                            && SharedSettings
                                .instance.graphics.GetQualitySetting<DynamicResolutionScaleSettings>()
                                .enabled != GameDynamicResolutionQualitySettings.Enabled
                        )
                        {
                            i++;
                            if (log)
                                LogHelper.SendLog(
                                    $"Restoring 'graphics.GetQualitySetting<DynamicResolutionScaleSettings>().enabled'=> '{GameDynamicResolutionQualitySettings.Enabled}'"
                                );
                            SharedSettings
                                .instance.graphics.GetQualitySetting<DynamicResolutionScaleSettings>()
                                .enabled = GameDynamicResolutionQualitySettings.Enabled;
                        }
                        if (
                            jsonObject["GameGraphicsSettings"]["GameQualitySettings"][
                                "GameDynamicResolutionQualitySettings"
                            ]["IsAdaptive"] != null
                            && SharedSettings
                                .instance.graphics.GetQualitySetting<DynamicResolutionScaleSettings>()
                                .isAdaptive != GameDynamicResolutionQualitySettings.IsAdaptive
                        )
                        {
                            i++;
                            if (log)
                                LogHelper.SendLog(
                                    $"Restoring 'graphics.GetQualitySetting<DynamicResolutionScaleSettings>().isAdaptive'=> '{GameDynamicResolutionQualitySettings.IsAdaptive}'"
                                );
                            SharedSettings
                                .instance.graphics.GetQualitySetting<DynamicResolutionScaleSettings>()
                                .isAdaptive = GameDynamicResolutionQualitySettings.IsAdaptive;
                        }
                        if (
                            jsonObject["GameGraphicsSettings"]["GameQualitySettings"][
                                "GameDynamicResolutionQualitySettings"
                            ]["UpscaleFilter"] != null
                            && SharedSettings
                                .instance.graphics.GetQualitySetting<DynamicResolutionScaleSettings>()
                                .upscaleFilter != GameDynamicResolutionQualitySettings.UpscaleFilter
                        )
                        {
                            i++;
                            if (log)
                                LogHelper.SendLog(
                                    $"Restoring 'graphics.GetQualitySetting<DynamicResolutionScaleSettings>().upscaleFilter'=> '{GameDynamicResolutionQualitySettings.UpscaleFilter}'"
                                );
                            SharedSettings
                                .instance.graphics.GetQualitySetting<DynamicResolutionScaleSettings>()
                                .upscaleFilter = GameDynamicResolutionQualitySettings.UpscaleFilter;
                        }
                        if (
                            jsonObject["GameGraphicsSettings"]["GameQualitySettings"][
                                "GameDynamicResolutionQualitySettings"
                            ]["MinScale"] != null
                            && SharedSettings
                                .instance.graphics.GetQualitySetting<DynamicResolutionScaleSettings>()
                                .minScale != GameDynamicResolutionQualitySettings.MinScale
                        )
                        {
                            i++;
                            if (log)
                                LogHelper.SendLog(
                                    $"Restoring 'graphics.GetQualitySetting<DynamicResolutionScaleSettings>().minScale'=> '{GameDynamicResolutionQualitySettings.MinScale}'"
                                );
                            SharedSettings
                                .instance.graphics.GetQualitySetting<DynamicResolutionScaleSettings>()
                                .minScale = GameDynamicResolutionQualitySettings.MinScale;
                        }
                        if (
                            jsonObject["GameGraphicsSettings"]["GameQualitySettings"][
                                "GameAntiAliasingQualitySettings"
                            ]["AntiAliasingMethod"] != null
                            && SharedSettings
                                .instance.graphics.GetQualitySetting<AntiAliasingQualitySettings>()
                                .antiAliasingMethod
                                != GameAntiAliasingQualitySettings.AntiAliasingMethod
                        )
                        {
                            i++;
                            if (log)
                                LogHelper.SendLog(
                                    $"Restoring 'graphics.GetQualitySetting<AntiAliasingQualitySettings>().antiAliasingMethod'=> '{GameAntiAliasingQualitySettings.AntiAliasingMethod}'"
                                );
                            SharedSettings
                                .instance.graphics.GetQualitySetting<AntiAliasingQualitySettings>()
                                .antiAliasingMethod =
                                GameAntiAliasingQualitySettings.AntiAliasingMethod;
                        }
                        if (
                            jsonObject["GameGraphicsSettings"]["GameQualitySettings"][
                                "GameAntiAliasingQualitySettings"
                            ]["SmaaQuality"] != null
                            && SharedSettings
                                .instance.graphics.GetQualitySetting<AntiAliasingQualitySettings>()
                                .smaaQuality != GameAntiAliasingQualitySettings.SmaaQuality
                        )
                        {
                            i++;
                            if (log)
                                LogHelper.SendLog(
                                    $"Restoring 'graphics.GetQualitySetting<AntiAliasingQualitySettings>().smaaQuality'=> '{GameAntiAliasingQualitySettings.SmaaQuality}'"
                                );
                            SharedSettings
                                .instance.graphics.GetQualitySetting<AntiAliasingQualitySettings>()
                                .smaaQuality = GameAntiAliasingQualitySettings.SmaaQuality;
                        }
                        if (
                            jsonObject["GameGraphicsSettings"]["GameQualitySettings"][
                                "GameAntiAliasingQualitySettings"
                            ]["OutlinesMSAA"] != null
                            && SharedSettings
                                .instance.graphics.GetQualitySetting<AntiAliasingQualitySettings>()
                                .outlinesMSAA != GameAntiAliasingQualitySettings.OutlinesMSAA
                        )
                        {
                            i++;
                            if (log)
                                LogHelper.SendLog(
                                    $"Restoring 'graphics.GetQualitySetting<AntiAliasingQualitySettings>().outlinesMSAA'=> '{GameAntiAliasingQualitySettings.OutlinesMSAA}'"
                                );
                            SharedSettings
                                .instance.graphics.GetQualitySetting<AntiAliasingQualitySettings>()
                                .outlinesMSAA = GameAntiAliasingQualitySettings.OutlinesMSAA;
                        }
                        if (
                            jsonObject["GameGraphicsSettings"]["GameQualitySettings"][
                                "GameCloudsQualitySettings"
                            ]["VolumetricCloudsEnabled"] != null
                            && SharedSettings
                                .instance.graphics.GetQualitySetting<CloudsQualitySettings>()
                                .volumetricCloudsEnabled
                                != GameCloudsQualitySettings.VolumetricCloudsEnabled
                        )
                        {
                            i++;
                            if (log)
                                LogHelper.SendLog(
                                    $"Restoring 'graphics.GetQualitySetting<CloudsQualitySettings>().volumetricCloudsEnabled'=> '{GameCloudsQualitySettings.VolumetricCloudsEnabled}'"
                                );
                            SharedSettings
                                .instance.graphics.GetQualitySetting<CloudsQualitySettings>()
                                .volumetricCloudsEnabled =
                                GameCloudsQualitySettings.VolumetricCloudsEnabled;
                        }
                        if (
                            jsonObject["GameGraphicsSettings"]["GameQualitySettings"][
                                "GameCloudsQualitySettings"
                            ]["DistanceCloudsEnabled"] != null
                            && SharedSettings
                                .instance.graphics.GetQualitySetting<CloudsQualitySettings>()
                                .distanceCloudsEnabled
                                != GameCloudsQualitySettings.DistanceCloudsEnabled
                        )
                        {
                            i++;
                            if (log)
                                LogHelper.SendLog(
                                    $"Restoring 'graphics.GetQualitySetting<CloudsQualitySettings>().distanceCloudsEnabled'=> '{GameCloudsQualitySettings.DistanceCloudsEnabled}'"
                                );
                            SharedSettings
                                .instance.graphics.GetQualitySetting<CloudsQualitySettings>()
                                .distanceCloudsEnabled =
                                GameCloudsQualitySettings.DistanceCloudsEnabled;
                        }
                        if (
                            jsonObject["GameGraphicsSettings"]["GameQualitySettings"][
                                "GameCloudsQualitySettings"
                            ]["VolumetricCloudsShadows"] != null
                            && SharedSettings
                                .instance.graphics.GetQualitySetting<CloudsQualitySettings>()
                                .volumetricCloudsShadows
                                != GameCloudsQualitySettings.VolumetricCloudsShadows
                        )
                        {
                            i++;
                            if (log)
                                LogHelper.SendLog(
                                    $"Restoring 'graphics.GetQualitySetting<CloudsQualitySettings>().volumetricCloudsShadows'=> '{GameCloudsQualitySettings.VolumetricCloudsShadows}'"
                                );
                            SharedSettings
                                .instance.graphics.GetQualitySetting<CloudsQualitySettings>()
                                .volumetricCloudsShadows =
                                GameCloudsQualitySettings.VolumetricCloudsShadows;
                        }
                        if (
                            jsonObject["GameGraphicsSettings"]["GameQualitySettings"][
                                "GameCloudsQualitySettings"
                            ]["DistanceCloudsShadows"] != null
                            && SharedSettings
                                .instance.graphics.GetQualitySetting<CloudsQualitySettings>()
                                .distanceCloudsShadows
                                != GameCloudsQualitySettings.DistanceCloudsShadows
                        )
                        {
                            i++;
                            if (log)
                                LogHelper.SendLog(
                                    $"Restoring 'graphics.GetQualitySetting<CloudsQualitySettings>().distanceCloudsShadows'=> '{GameCloudsQualitySettings.DistanceCloudsShadows}'"
                                );
                            SharedSettings
                                .instance.graphics.GetQualitySetting<CloudsQualitySettings>()
                                .distanceCloudsShadows =
                                GameCloudsQualitySettings.DistanceCloudsShadows;
                        }
                        if (
                            jsonObject["GameGraphicsSettings"]["GameQualitySettings"][
                                "GameFogQualitySettings"
                            ]["Enabled"] != null
                            && SharedSettings
                                .instance.graphics.GetQualitySetting<FogQualitySettings>()
                                .enabled != GameFogQualitySettings.Enabled
                        )
                        {
                            i++;
                            if (log)
                                LogHelper.SendLog(
                                    $"Restoring 'graphics.GetQualitySetting<FogQualitySettings>().enabled'=> '{GameFogQualitySettings.Enabled}'"
                                );
                            SharedSettings
                                .instance.graphics.GetQualitySetting<FogQualitySettings>()
                                .enabled = GameFogQualitySettings.Enabled;
                        }
                        if (
                            jsonObject["GameGraphicsSettings"]["GameQualitySettings"][
                                "GameVolumetricsQualitySettings"
                            ]["Enabled"] != null
                            && SharedSettings
                                .instance.graphics.GetQualitySetting<VolumetricsQualitySettings>()
                                .enabled != GameVolumetricsQualitySettings.Enabled
                        )
                        {
                            i++;
                            if (log)
                                LogHelper.SendLog(
                                    $"Restoring 'graphics.GetQualitySetting<VolumetricsQualitySettings>().enabled'=> '{GameVolumetricsQualitySettings.Enabled}'"
                                );
                            SharedSettings
                                .instance.graphics.GetQualitySetting<VolumetricsQualitySettings>()
                                .enabled = GameVolumetricsQualitySettings.Enabled;
                        }
                        if (
                            jsonObject["GameGraphicsSettings"]["GameQualitySettings"][
                                "GameVolumetricsQualitySettings"
                            ]["Budget"] != null
                            && SharedSettings
                                .instance.graphics.GetQualitySetting<VolumetricsQualitySettings>()
                                .budget != GameVolumetricsQualitySettings.Budget
                        )
                        {
                            i++;
                            if (log)
                                LogHelper.SendLog(
                                    $"Restoring 'graphics.GetQualitySetting<VolumetricsQualitySettings>().budget'=> '{GameVolumetricsQualitySettings.Budget}'"
                                );
                            SharedSettings
                                .instance.graphics.GetQualitySetting<VolumetricsQualitySettings>()
                                .budget = GameVolumetricsQualitySettings.Budget;
                        }
                        if (
                            jsonObject["GameGraphicsSettings"]["GameQualitySettings"][
                                "GameVolumetricsQualitySettings"
                            ]["ResolutionDepthRatio"] != null
                            && SharedSettings
                                .instance.graphics.GetQualitySetting<VolumetricsQualitySettings>()
                                .resolutionDepthRatio
                                != GameVolumetricsQualitySettings.ResolutionDepthRatio
                        )
                        {
                            i++;
                            if (log)
                                LogHelper.SendLog(
                                    $"Restoring 'graphics.GetQualitySetting<VolumetricsQualitySettings>().resolutionDepthRatio'=> '{GameVolumetricsQualitySettings.ResolutionDepthRatio}'"
                                );
                            SharedSettings
                                .instance.graphics.GetQualitySetting<VolumetricsQualitySettings>()
                                .resolutionDepthRatio =
                                GameVolumetricsQualitySettings.ResolutionDepthRatio;
                        }
                        if (
                            jsonObject["GameGraphicsSettings"]["GameQualitySettings"][
                                "GameAmbientOcclustionQualitySettings"
                            ]["Enabled"] != null
                            && SharedSettings
                                .instance.graphics.GetQualitySetting<SSAOQualitySettings>()
                                .enabled != GameAmbientOcclustionQualitySettings.Enabled
                        )
                        {
                            i++;
                            if (log)
                                LogHelper.SendLog(
                                    $"Restoring 'graphics.GetQualitySetting<SSAOQualitySettings>().enabled'=> '{GameAmbientOcclustionQualitySettings.Enabled}'"
                                );
                            SharedSettings
                                .instance.graphics.GetQualitySetting<SSAOQualitySettings>()
                                .enabled = GameAmbientOcclustionQualitySettings.Enabled;
                        }
                        if (
                            jsonObject["GameGraphicsSettings"]["GameQualitySettings"][
                                "GameAmbientOcclustionQualitySettings"
                            ]["MaxPixelRadius"] != null
                            && SharedSettings
                                .instance.graphics.GetQualitySetting<SSAOQualitySettings>()
                                .maxPixelRadius
                                != GameAmbientOcclustionQualitySettings.MaxPixelRadius
                        )
                        {
                            i++;
                            if (log)
                                LogHelper.SendLog(
                                    $"Restoring 'graphics.GetQualitySetting<SSAOQualitySettings>().maxPixelRadius'=> '{GameAmbientOcclustionQualitySettings.MaxPixelRadius}'"
                                );
                            SharedSettings
                                .instance.graphics.GetQualitySetting<SSAOQualitySettings>()
                                .maxPixelRadius =
                                GameAmbientOcclustionQualitySettings.MaxPixelRadius;
                        }
                        if (
                            jsonObject["GameGraphicsSettings"]["GameQualitySettings"][
                                "GameAmbientOcclustionQualitySettings"
                            ]["Fullscreen"] != null
                            && SharedSettings
                                .instance.graphics.GetQualitySetting<SSAOQualitySettings>()
                                .fullscreen != GameAmbientOcclustionQualitySettings.Fullscreen
                        )
                        {
                            i++;
                            if (log)
                                LogHelper.SendLog(
                                    $"Restoring 'graphics.GetQualitySetting<SSAOQualitySettings>().fullscreen'=> '{GameAmbientOcclustionQualitySettings.Fullscreen}'"
                                );
                            SharedSettings
                                .instance.graphics.GetQualitySetting<SSAOQualitySettings>()
                                .fullscreen = GameAmbientOcclustionQualitySettings.Fullscreen;
                        }
                        if (
                            jsonObject["GameGraphicsSettings"]["GameQualitySettings"][
                                "GameAmbientOcclustionQualitySettings"
                            ]["StepCount"] != null
                            && SharedSettings
                                .instance.graphics.GetQualitySetting<SSAOQualitySettings>()
                                .stepCount != GameAmbientOcclustionQualitySettings.StepCount
                        )
                        {
                            i++;
                            if (log)
                                LogHelper.SendLog(
                                    $"Restoring 'graphics.GetQualitySetting<SSAOQualitySettings>().stepCount'=> '{GameAmbientOcclustionQualitySettings.StepCount}'"
                                );
                            SharedSettings
                                .instance.graphics.GetQualitySetting<SSAOQualitySettings>()
                                .stepCount = GameAmbientOcclustionQualitySettings.StepCount;
                        }
                        if (
                            jsonObject["GameGraphicsSettings"]["GameQualitySettings"][
                                "GameIlluminationQualitySettings"
                            ]["Enabled"] != null
                            && SharedSettings
                                .instance.graphics.GetQualitySetting<SSGIQualitySettings>()
                                .enabled != GameIlluminationQualitySettings.Enabled
                        )
                        {
                            i++;
                            if (log)
                                LogHelper.SendLog(
                                    $"Restoring 'graphics.GetQualitySetting<SSGIQualitySettings>().enabled'=> '{GameIlluminationQualitySettings.Enabled}'"
                                );
                            SharedSettings
                                .instance.graphics.GetQualitySetting<SSGIQualitySettings>()
                                .enabled = GameIlluminationQualitySettings.Enabled;
                        }
                        if (
                            jsonObject["GameGraphicsSettings"]["GameQualitySettings"][
                                "GameIlluminationQualitySettings"
                            ]["Fullscreen"] != null
                            && SharedSettings
                                .instance.graphics.GetQualitySetting<SSGIQualitySettings>()
                                .fullscreen != GameIlluminationQualitySettings.Fullscreen
                        )
                        {
                            i++;
                            if (log)
                                LogHelper.SendLog(
                                    $"Restoring 'graphics.GetQualitySetting<SSGIQualitySettings>().fullscreen'=> '{GameIlluminationQualitySettings.Fullscreen}'"
                                );
                            SharedSettings
                                .instance.graphics.GetQualitySetting<SSGIQualitySettings>()
                                .fullscreen = GameIlluminationQualitySettings.Fullscreen;
                        }
                        if (
                            jsonObject["GameGraphicsSettings"]["GameQualitySettings"][
                                "GameIlluminationQualitySettings"
                            ]["RaySteps"] != null
                            && SharedSettings
                                .instance.graphics.GetQualitySetting<SSGIQualitySettings>()
                                .raySteps != GameIlluminationQualitySettings.RaySteps
                        )
                        {
                            i++;
                            if (log)
                                LogHelper.SendLog(
                                    $"Restoring 'graphics.GetQualitySetting<SSGIQualitySettings>().raySteps'=> '{GameIlluminationQualitySettings.RaySteps}'"
                                );
                            SharedSettings
                                .instance.graphics.GetQualitySetting<SSGIQualitySettings>()
                                .raySteps = GameIlluminationQualitySettings.RaySteps;
                        }
                        if (
                            jsonObject["GameGraphicsSettings"]["GameQualitySettings"][
                                "GameIlluminationQualitySettings"
                            ]["DenoiserRadius"] != null
                            && SharedSettings
                                .instance.graphics.GetQualitySetting<SSGIQualitySettings>()
                                .denoiserRadius != GameIlluminationQualitySettings.DenoiserRadius
                        )
                        {
                            i++;
                            if (log)
                                LogHelper.SendLog(
                                    $"Restoring 'graphics.GetQualitySetting<SSGIQualitySettings>().denoiserRadius'=> '{GameIlluminationQualitySettings.DenoiserRadius}'"
                                );
                            SharedSettings
                                .instance.graphics.GetQualitySetting<SSGIQualitySettings>()
                                .denoiserRadius = GameIlluminationQualitySettings.DenoiserRadius;
                        }
                        if (
                            jsonObject["GameGraphicsSettings"]["GameQualitySettings"][
                                "GameIlluminationQualitySettings"
                            ]["HalfResolutionPass"] != null
                            && SharedSettings
                                .instance.graphics.GetQualitySetting<SSGIQualitySettings>()
                                .halfResolutionPass
                                != GameIlluminationQualitySettings.HalfResolutionPass
                        )
                        {
                            i++;
                            if (log)
                                LogHelper.SendLog(
                                    $"Restoring 'graphics.GetQualitySetting<SSGIQualitySettings>().halfResolutionPass'=> '{GameIlluminationQualitySettings.HalfResolutionPass}'"
                                );
                            SharedSettings
                                .instance.graphics.GetQualitySetting<SSGIQualitySettings>()
                                .halfResolutionPass =
                                GameIlluminationQualitySettings.HalfResolutionPass;
                        }
                        if (
                            jsonObject["GameGraphicsSettings"]["GameQualitySettings"][
                                "GameIlluminationQualitySettings"
                            ]["SecondDenoiserPass"] != null
                            && SharedSettings
                                .instance.graphics.GetQualitySetting<SSGIQualitySettings>()
                                .secondDenoiserPass
                                != GameIlluminationQualitySettings.SecondDenoiserPass
                        )
                        {
                            i++;
                            if (log)
                                LogHelper.SendLog(
                                    $"Restoring 'graphics.GetQualitySetting<SSGIQualitySettings>().secondDenoiserPass'=> '{GameIlluminationQualitySettings.SecondDenoiserPass}'"
                                );
                            SharedSettings
                                .instance.graphics.GetQualitySetting<SSGIQualitySettings>()
                                .secondDenoiserPass =
                                GameIlluminationQualitySettings.SecondDenoiserPass;
                        }
                        if (
                            jsonObject["GameGraphicsSettings"]["GameQualitySettings"][
                                "GameIlluminationQualitySettings"
                            ]["DepthBufferThickness"] != null
                            && SharedSettings
                                .instance.graphics.GetQualitySetting<SSGIQualitySettings>()
                                .depthBufferThickness
                                != GameIlluminationQualitySettings.DepthBufferThickness
                        )
                        {
                            i++;
                            if (log)
                                LogHelper.SendLog(
                                    $"Restoring 'graphics.GetQualitySetting<SSGIQualitySettings>().depthBufferThickness'=> '{GameIlluminationQualitySettings.DepthBufferThickness}'"
                                );
                            SharedSettings
                                .instance.graphics.GetQualitySetting<SSGIQualitySettings>()
                                .depthBufferThickness =
                                GameIlluminationQualitySettings.DepthBufferThickness;
                        }
                        if (
                            jsonObject["GameGraphicsSettings"]["GameQualitySettings"][
                                "GameReflectionQualitySettings"
                            ]["Enabled"] != null
                            && SharedSettings
                                .instance.graphics.GetQualitySetting<SSRQualitySettings>()
                                .enabled != GameReflectionQualitySettings.Enabled
                        )
                        {
                            i++;
                            if (log)
                                LogHelper.SendLog(
                                    $"Restoring 'graphics.GetQualitySetting<SSRQualitySettings>().enabled'=> '{GameReflectionQualitySettings.Enabled}'"
                                );
                            SharedSettings
                                .instance.graphics.GetQualitySetting<SSRQualitySettings>()
                                .enabled = GameReflectionQualitySettings.Enabled;
                        }
                        if (
                            jsonObject["GameGraphicsSettings"]["GameQualitySettings"][
                                "GameReflectionQualitySettings"
                            ]["EnabledTransparent"] != null
                            && SharedSettings
                                .instance.graphics.GetQualitySetting<SSRQualitySettings>()
                                .enabledTransparent
                                != GameReflectionQualitySettings.EnabledTransparent
                        )
                        {
                            i++;
                            if (log)
                                LogHelper.SendLog(
                                    $"Restoring 'graphics.GetQualitySetting<SSRQualitySettings>().enabledTransparent'=> '{GameReflectionQualitySettings.EnabledTransparent}'"
                                );
                            SharedSettings
                                .instance.graphics.GetQualitySetting<SSRQualitySettings>()
                                .enabledTransparent =
                                GameReflectionQualitySettings.EnabledTransparent;
                        }
                        if (
                            jsonObject["GameGraphicsSettings"]["GameQualitySettings"][
                                "GameReflectionQualitySettings"
                            ]["MaxRaySteps"] != null
                            && SharedSettings
                                .instance.graphics.GetQualitySetting<SSRQualitySettings>()
                                .maxRaySteps != GameReflectionQualitySettings.MaxRaySteps
                        )
                        {
                            i++;
                            if (log)
                                LogHelper.SendLog(
                                    $"Restoring 'graphics.GetQualitySetting<SSRQualitySettings>().maxRaySteps'=> '{GameReflectionQualitySettings.MaxRaySteps}'"
                                );
                            SharedSettings
                                .instance.graphics.GetQualitySetting<SSRQualitySettings>()
                                .maxRaySteps = GameReflectionQualitySettings.MaxRaySteps;
                        }
                        if (
                            jsonObject["GameGraphicsSettings"]["GameQualitySettings"][
                                "GameDepthOfFieldQualitySettings"
                            ]["Enabled"] != null
                            && SharedSettings
                                .instance.graphics.GetQualitySetting<DepthOfFieldQualitySettings>()
                                .enabled != GameDepthOfFieldQualitySettings.Enabled
                        )
                        {
                            i++;
                            if (log)
                                LogHelper.SendLog(
                                    $"Restoring 'graphics.GetQualitySetting<DepthOfFieldQualitySettings>().enabled'=> '{GameDepthOfFieldQualitySettings.Enabled}'"
                                );
                            SharedSettings
                                .instance.graphics.GetQualitySetting<DepthOfFieldQualitySettings>()
                                .enabled = GameDepthOfFieldQualitySettings.Enabled;
                        }
                        if (
                            jsonObject["GameGraphicsSettings"]["GameQualitySettings"][
                                "GameDepthOfFieldQualitySettings"
                            ]["NearSampleCount"] != null
                            && SharedSettings
                                .instance.graphics.GetQualitySetting<DepthOfFieldQualitySettings>()
                                .nearSampleCount != GameDepthOfFieldQualitySettings.NearSampleCount
                        )
                        {
                            i++;
                            if (log)
                                LogHelper.SendLog(
                                    $"Restoring 'graphics.GetQualitySetting<DepthOfFieldQualitySettings>().nearSampleCount'=> '{GameDepthOfFieldQualitySettings.NearSampleCount}'"
                                );
                            SharedSettings
                                .instance.graphics.GetQualitySetting<DepthOfFieldQualitySettings>()
                                .nearSampleCount = GameDepthOfFieldQualitySettings.NearSampleCount;
                        }
                        if (
                            jsonObject["GameGraphicsSettings"]["GameQualitySettings"][
                                "GameDepthOfFieldQualitySettings"
                            ]["NearMaxRadius"] != null
                            && SharedSettings
                                .instance.graphics.GetQualitySetting<DepthOfFieldQualitySettings>()
                                .nearMaxRadius != GameDepthOfFieldQualitySettings.NearMaxRadius
                        )
                        {
                            i++;
                            if (log)
                                LogHelper.SendLog(
                                    $"Restoring 'graphics.GetQualitySetting<DepthOfFieldQualitySettings>().nearMaxRadius'=> '{GameDepthOfFieldQualitySettings.NearMaxRadius}'"
                                );
                            SharedSettings
                                .instance.graphics.GetQualitySetting<DepthOfFieldQualitySettings>()
                                .nearMaxRadius = GameDepthOfFieldQualitySettings.NearMaxRadius;
                        }
                        if (
                            jsonObject["GameGraphicsSettings"]["GameQualitySettings"][
                                "GameDepthOfFieldQualitySettings"
                            ]["FarSampleCount"] != null
                            && SharedSettings
                                .instance.graphics.GetQualitySetting<DepthOfFieldQualitySettings>()
                                .farSampleCount != GameDepthOfFieldQualitySettings.FarSampleCount
                        )
                        {
                            i++;
                            if (log)
                                LogHelper.SendLog(
                                    $"Restoring 'graphics.GetQualitySetting<DepthOfFieldQualitySettings>().farSampleCount'=> '{GameDepthOfFieldQualitySettings.FarSampleCount}'"
                                );
                            SharedSettings
                                .instance.graphics.GetQualitySetting<DepthOfFieldQualitySettings>()
                                .farSampleCount = GameDepthOfFieldQualitySettings.FarSampleCount;
                        }
                        if (
                            jsonObject["GameGraphicsSettings"]["GameQualitySettings"][
                                "GameDepthOfFieldQualitySettings"
                            ]["FarMaxRadius"] != null
                            && SharedSettings
                                .instance.graphics.GetQualitySetting<DepthOfFieldQualitySettings>()
                                .farMaxRadius != GameDepthOfFieldQualitySettings.FarMaxRadius
                        )
                        {
                            i++;
                            if (log)
                                LogHelper.SendLog(
                                    $"Restoring 'graphics.GetQualitySetting<DepthOfFieldQualitySettings>().farMaxRadius'=> '{GameDepthOfFieldQualitySettings.FarMaxRadius}'"
                                );
                            SharedSettings
                                .instance.graphics.GetQualitySetting<DepthOfFieldQualitySettings>()
                                .farMaxRadius = GameDepthOfFieldQualitySettings.FarMaxRadius;
                        }
                        if (
                            jsonObject["GameGraphicsSettings"]["GameQualitySettings"][
                                "GameDepthOfFieldQualitySettings"
                            ]["Resolution"] != null
                            && SharedSettings
                                .instance.graphics.GetQualitySetting<DepthOfFieldQualitySettings>()
                                .resolution != GameDepthOfFieldQualitySettings.Resolution
                        )
                        {
                            i++;
                            if (log)
                                LogHelper.SendLog(
                                    $"Restoring 'graphics.GetQualitySetting<DepthOfFieldQualitySettings>().resolution'=> '{GameDepthOfFieldQualitySettings.Resolution}'"
                                );
                            SharedSettings
                                .instance.graphics.GetQualitySetting<DepthOfFieldQualitySettings>()
                                .resolution = GameDepthOfFieldQualitySettings.Resolution;
                        }
                        if (
                            jsonObject["GameGraphicsSettings"]["GameQualitySettings"][
                                "GameDepthOfFieldQualitySettings"
                            ]["HighQualityFiltering"] != null
                            && SharedSettings
                                .instance.graphics.GetQualitySetting<DepthOfFieldQualitySettings>()
                                .highQualityFiltering
                                != GameDepthOfFieldQualitySettings.HighQualityFiltering
                        )
                        {
                            i++;
                            if (log)
                                LogHelper.SendLog(
                                    $"Restoring 'graphics.GetQualitySetting<DepthOfFieldQualitySettings>().highQualityFiltering'=> '{GameDepthOfFieldQualitySettings.HighQualityFiltering}'"
                                );
                            SharedSettings
                                .instance.graphics.GetQualitySetting<DepthOfFieldQualitySettings>()
                                .highQualityFiltering =
                                GameDepthOfFieldQualitySettings.HighQualityFiltering;
                        }
                        if (
                            jsonObject["GameGraphicsSettings"]["GameQualitySettings"][
                                "GameMotionBlurQualitySettings"
                            ]["Enabled"] != null
                            && SharedSettings
                                .instance.graphics.GetQualitySetting<MotionBlurQualitySettings>()
                                .enabled != GameMotionBlurQualitySettings.Enabled
                        )
                        {
                            i++;
                            if (log)
                                LogHelper.SendLog(
                                    $"Restoring 'graphics.GetQualitySetting<MotionBlurQualitySettings>().enabled'=> '{GameMotionBlurQualitySettings.Enabled}'"
                                );
                            SharedSettings
                                .instance.graphics.GetQualitySetting<MotionBlurQualitySettings>()
                                .enabled = GameMotionBlurQualitySettings.Enabled;
                        }
                        if (
                            jsonObject["GameGraphicsSettings"]["GameQualitySettings"][
                                "GameMotionBlurQualitySettings"
                            ]["SampleCount"] != null
                            && SharedSettings
                                .instance.graphics.GetQualitySetting<MotionBlurQualitySettings>()
                                .sampleCount != GameMotionBlurQualitySettings.SampleCount
                        )
                        {
                            i++;
                            if (log)
                                LogHelper.SendLog(
                                    $"Restoring 'graphics.GetQualitySetting<MotionBlurQualitySettings>().sampleCount'=> '{GameMotionBlurQualitySettings.SampleCount}'"
                                );
                            SharedSettings
                                .instance.graphics.GetQualitySetting<MotionBlurQualitySettings>()
                                .sampleCount = GameMotionBlurQualitySettings.SampleCount;
                        }
                        if (
                            jsonObject["GameGraphicsSettings"]["GameQualitySettings"][
                                "GameShadowsQualitySettings"
                            ]["Enabled"] != null
                            && SharedSettings
                                .instance.graphics.GetQualitySetting<ShadowsQualitySettings>()
                                .enabled != GameShadowsQualitySettings.Enabled
                        )
                        {
                            i++;
                            if (log)
                                LogHelper.SendLog(
                                    $"Restoring 'graphics.GetQualitySetting<ShadowsQualitySettings>().enabled'=> '{GameShadowsQualitySettings.Enabled}'"
                                );
                            SharedSettings
                                .instance.graphics.GetQualitySetting<ShadowsQualitySettings>()
                                .enabled = GameShadowsQualitySettings.Enabled;
                        }
                        if (
                            jsonObject["GameGraphicsSettings"]["GameQualitySettings"][
                                "GameShadowsQualitySettings"
                            ]["TerrainCastShadows"] != null
                            && SharedSettings
                                .instance.graphics.GetQualitySetting<ShadowsQualitySettings>()
                                .terrainCastShadows != GameShadowsQualitySettings.TerrainCastShadows
                        )
                        {
                            i++;
                            if (log)
                                LogHelper.SendLog(
                                    $"Restoring 'graphics.GetQualitySetting<ShadowsQualitySettings>().terrainCastShadows'=> '{GameShadowsQualitySettings.TerrainCastShadows}'"
                                );
                            SharedSettings
                                .instance.graphics.GetQualitySetting<ShadowsQualitySettings>()
                                .terrainCastShadows = GameShadowsQualitySettings.TerrainCastShadows;
                        }
                        if (
                            jsonObject["GameGraphicsSettings"]["GameQualitySettings"][
                                "GameShadowsQualitySettings"
                            ]["DirectionalShadowResolution"] != null
                            && SharedSettings
                                .instance.graphics.GetQualitySetting<ShadowsQualitySettings>()
                                .directionalShadowResolution
                                != GameShadowsQualitySettings.DirectionalShadowResolution
                        )
                        {
                            i++;
                            if (log)
                                LogHelper.SendLog(
                                    $"Restoring 'graphics.GetQualitySetting<ShadowsQualitySettings>().directionalShadowResolution'=> '{GameShadowsQualitySettings.DirectionalShadowResolution}'"
                                );
                            SharedSettings
                                .instance.graphics.GetQualitySetting<ShadowsQualitySettings>()
                                .directionalShadowResolution =
                                GameShadowsQualitySettings.DirectionalShadowResolution;
                        }
                        if (
                            jsonObject["GameGraphicsSettings"]["GameQualitySettings"][
                                "GameShadowsQualitySettings"
                            ]["ShadowCullingThresholdHeight"] != null
                            && SharedSettings
                                .instance.graphics.GetQualitySetting<ShadowsQualitySettings>()
                                .shadowCullingThresholdHeight
                                != GameShadowsQualitySettings.ShadowCullingThresholdHeight
                        )
                        {
                            i++;
                            if (log)
                                LogHelper.SendLog(
                                    $"Restoring 'graphics.GetQualitySetting<ShadowsQualitySettings>().shadowCullingThresholdHeight'=> '{GameShadowsQualitySettings.ShadowCullingThresholdHeight}'"
                                );
                            SharedSettings
                                .instance.graphics.GetQualitySetting<ShadowsQualitySettings>()
                                .shadowCullingThresholdHeight =
                                GameShadowsQualitySettings.ShadowCullingThresholdHeight;
                        }
                        if (
                            jsonObject["GameGraphicsSettings"]["GameQualitySettings"][
                                "GameShadowsQualitySettings"
                            ]["ShadowCullingThresholdVolume"] != null
                            && SharedSettings
                                .instance.graphics.GetQualitySetting<ShadowsQualitySettings>()
                                .shadowCullingThresholdVolume
                                != GameShadowsQualitySettings.ShadowCullingThresholdVolume
                        )
                        {
                            i++;
                            if (log)
                                LogHelper.SendLog(
                                    $"Restoring 'graphics.GetQualitySetting<ShadowsQualitySettings>().shadowCullingThresholdVolume'=> '{GameShadowsQualitySettings.ShadowCullingThresholdVolume}'"
                                );
                            SharedSettings
                                .instance.graphics.GetQualitySetting<ShadowsQualitySettings>()
                                .shadowCullingThresholdVolume =
                                GameShadowsQualitySettings.ShadowCullingThresholdVolume;
                        }
                        if (
                            jsonObject["GameGraphicsSettings"]["GameQualitySettings"][
                                "GameTerrainQualitySettings"
                            ]["FinalTessellation"] != null
                            && SharedSettings
                                .instance.graphics.GetQualitySetting<TerrainQualitySettings>()
                                .finalTessellation != GameTerrainQualitySettings.FinalTessellation
                        )
                        {
                            i++;
                            if (log)
                                LogHelper.SendLog(
                                    $"Restoring 'graphics.GetQualitySetting<TerrainQualitySettings>().finalTessellation'=> '{GameTerrainQualitySettings.FinalTessellation}'"
                                );
                            SharedSettings
                                .instance.graphics.GetQualitySetting<TerrainQualitySettings>()
                                .finalTessellation = GameTerrainQualitySettings.FinalTessellation;
                        }
                        if (
                            jsonObject["GameGraphicsSettings"]["GameQualitySettings"][
                                "GameTerrainQualitySettings"
                            ]["TargetPatchSize"] != null
                            && SharedSettings
                                .instance.graphics.GetQualitySetting<TerrainQualitySettings>()
                                .targetPatchSize != GameTerrainQualitySettings.TargetPatchSize
                        )
                        {
                            i++;
                            if (log)
                                LogHelper.SendLog(
                                    $"Restoring 'graphics.GetQualitySetting<TerrainQualitySettings>().targetPatchSize'=> '{GameTerrainQualitySettings.TargetPatchSize}'"
                                );
                            SharedSettings
                                .instance.graphics.GetQualitySetting<TerrainQualitySettings>()
                                .targetPatchSize = GameTerrainQualitySettings.TargetPatchSize;
                        }
                        if (
                            jsonObject["GameGraphicsSettings"]["GameQualitySettings"][
                                "GameWaterQualitySettings"
                            ]["Waterflow"] != null
                            && SharedSettings
                                .instance.graphics.GetQualitySetting<WaterQualitySettings>()
                                .waterflow != GameWaterQualitySettings.Waterflow
                        )
                        {
                            i++;
                            if (log)
                                LogHelper.SendLog(
                                    $"Restoring 'graphics.GetQualitySetting<WaterQualitySettings>().waterflow'=> '{GameWaterQualitySettings.Waterflow}'"
                                );
                            SharedSettings
                                .instance.graphics.GetQualitySetting<WaterQualitySettings>()
                                .waterflow = GameWaterQualitySettings.Waterflow;
                        }
                        if (
                            jsonObject["GameGraphicsSettings"]["GameQualitySettings"][
                                "GameWaterQualitySettings"
                            ]["MaxTessellationFactor"] != null
                            && SharedSettings
                                .instance.graphics.GetQualitySetting<WaterQualitySettings>()
                                .maxTessellationFactor
                                != GameWaterQualitySettings.MaxTessellationFactor
                        )
                        {
                            i++;
                            if (log)
                                LogHelper.SendLog(
                                    $"Restoring 'graphics.GetQualitySetting<WaterQualitySettings>().maxTessellationFactor'=> '{GameWaterQualitySettings.MaxTessellationFactor}'"
                                );
                            SharedSettings
                                .instance.graphics.GetQualitySetting<WaterQualitySettings>()
                                .maxTessellationFactor =
                                GameWaterQualitySettings.MaxTessellationFactor;
                        }
                        if (
                            jsonObject["GameGraphicsSettings"]["GameQualitySettings"][
                                "GameWaterQualitySettings"
                            ]["TessellationFactorFadeStart"] != null
                            && SharedSettings
                                .instance.graphics.GetQualitySetting<WaterQualitySettings>()
                                .tessellationFactorFadeStart
                                != GameWaterQualitySettings.TessellationFactorFadeStart
                        )
                        {
                            i++;
                            if (log)
                                LogHelper.SendLog(
                                    $"Restoring 'graphics.GetQualitySetting<WaterQualitySettings>().tessellationFactorFadeStart'=> '{GameWaterQualitySettings.TessellationFactorFadeStart}'"
                                );
                            SharedSettings
                                .instance.graphics.GetQualitySetting<WaterQualitySettings>()
                                .tessellationFactorFadeStart =
                                GameWaterQualitySettings.TessellationFactorFadeStart;
                        }
                        if (
                            jsonObject["GameGraphicsSettings"]["GameQualitySettings"][
                                "GameWaterQualitySettings"
                            ]["TessellationFactorFadeRange"] != null
                            && SharedSettings
                                .instance.graphics.GetQualitySetting<WaterQualitySettings>()
                                .tessellationFactorFadeRange
                                != GameWaterQualitySettings.TessellationFactorFadeRange
                        )
                        {
                            i++;
                            if (log)
                                LogHelper.SendLog(
                                    $"Restoring 'graphics.GetQualitySetting<WaterQualitySettings>().tessellationFactorFadeRange'=> '{GameWaterQualitySettings.TessellationFactorFadeRange}'"
                                );
                            SharedSettings
                                .instance.graphics.GetQualitySetting<WaterQualitySettings>()
                                .tessellationFactorFadeRange =
                                GameWaterQualitySettings.TessellationFactorFadeRange;
                        }
                        if (
                            jsonObject["GameGraphicsSettings"]["GameQualitySettings"][
                                "GameLevelOfDetailQualitySettings"
                            ]["LevelOfDetail"] != null
                            && SharedSettings
                                .instance.graphics.GetQualitySetting<LevelOfDetailQualitySettings>()
                                .levelOfDetail != GameLevelOfDetailQualitySettings.LevelOfDetail
                        )
                        {
                            i++;
                            if (log)
                                LogHelper.SendLog(
                                    $"Restoring 'graphics.GetQualitySetting<LevelOfDetailQualitySettings>().levelOfDetail'=> '{GameLevelOfDetailQualitySettings.LevelOfDetail}'"
                                );
                            SharedSettings
                                .instance.graphics.GetQualitySetting<LevelOfDetailQualitySettings>()
                                .levelOfDetail = GameLevelOfDetailQualitySettings.LevelOfDetail;
                        }
                        if (
                            jsonObject["GameGraphicsSettings"]["GameQualitySettings"][
                                "GameLevelOfDetailQualitySettings"
                            ]["LodCrossFade"] != null
                            && SharedSettings
                                .instance.graphics.GetQualitySetting<LevelOfDetailQualitySettings>()
                                .lodCrossFade != GameLevelOfDetailQualitySettings.LodCrossFade
                        )
                        {
                            i++;
                            if (log)
                                LogHelper.SendLog(
                                    $"Restoring 'graphics.GetQualitySetting<LevelOfDetailQualitySettings>().lodCrossFade'=> '{GameLevelOfDetailQualitySettings.LodCrossFade}'"
                                );
                            SharedSettings
                                .instance.graphics.GetQualitySetting<LevelOfDetailQualitySettings>()
                                .lodCrossFade = GameLevelOfDetailQualitySettings.LodCrossFade;
                        }
                        if (
                            jsonObject["GameGraphicsSettings"]["GameQualitySettings"][
                                "GameLevelOfDetailQualitySettings"
                            ]["MaxLightCount"] != null
                            && SharedSettings
                                .instance.graphics.GetQualitySetting<LevelOfDetailQualitySettings>()
                                .maxLightCount != GameLevelOfDetailQualitySettings.MaxLightCount
                        )
                        {
                            i++;
                            if (log)
                                LogHelper.SendLog(
                                    $"Restoring 'graphics.GetQualitySetting<LevelOfDetailQualitySettings>().maxLightCount'=> '{GameLevelOfDetailQualitySettings.MaxLightCount}'"
                                );
                            SharedSettings
                                .instance.graphics.GetQualitySetting<LevelOfDetailQualitySettings>()
                                .maxLightCount = GameLevelOfDetailQualitySettings.MaxLightCount;
                        }
                        if (
                            jsonObject["GameGraphicsSettings"]["GameQualitySettings"][
                                "GameLevelOfDetailQualitySettings"
                            ]["MeshMemoryBudget"] != null
                            && SharedSettings
                                .instance.graphics.GetQualitySetting<LevelOfDetailQualitySettings>()
                                .meshMemoryBudget
                                != GameLevelOfDetailQualitySettings.MeshMemoryBudget
                        )
                        {
                            i++;
                            if (log)
                                LogHelper.SendLog(
                                    $"Restoring 'graphics.GetQualitySetting<LevelOfDetailQualitySettings>().meshMemoryBudget'=> '{GameLevelOfDetailQualitySettings.MeshMemoryBudget}'"
                                );
                            SharedSettings
                                .instance.graphics.GetQualitySetting<LevelOfDetailQualitySettings>()
                                .meshMemoryBudget =
                                GameLevelOfDetailQualitySettings.MeshMemoryBudget;
                        }
                        if (
                            jsonObject["GameGraphicsSettings"]["GameQualitySettings"][
                                "GameLevelOfDetailQualitySettings"
                            ]["StrictMeshMemory"] != null
                            && SharedSettings
                                .instance.graphics.GetQualitySetting<LevelOfDetailQualitySettings>()
                                .strictMeshMemory
                                != GameLevelOfDetailQualitySettings.StrictMeshMemory
                        )
                        {
                            i++;
                            if (log)
                                LogHelper.SendLog(
                                    $"Restoring 'graphics.GetQualitySetting<LevelOfDetailQualitySettings>().strictMeshMemory'=> '{GameLevelOfDetailQualitySettings.StrictMeshMemory}'"
                                );
                            SharedSettings
                                .instance.graphics.GetQualitySetting<LevelOfDetailQualitySettings>()
                                .strictMeshMemory =
                                GameLevelOfDetailQualitySettings.StrictMeshMemory;
                        }
                        //if (
                        //    jsonObject["GameGraphicsSettings"]["GameQualitySettings"][
                        //        "GameAnimationQualitySetting"
                        //    ]["MaxBoneInfuence"] != null
                        //    && SharedSettings
                        //        .instance.graphics.GetQualitySetting<AnimationQualitySettings>()
                        //        .maxBoneInfuence != GameAnimationQualitySetting.MaxBoneInfuence
                        //)
                        //{
                        //    i++;
                        //    if (log)
                        //        LogHelper.SendLog(
                        //            $"Restoring 'graphics.GetQualitySetting<AnimationQualitySettings>().maxBoneInfuence'=> '{GameAnimationQualitySetting.MaxBoneInfuence}'"
                        //        );
                        //    SharedSettings
                        //        .instance.graphics.GetQualitySetting<AnimationQualitySettings>()
                        //        .maxBoneInfuence = GameAnimationQualitySetting.MaxBoneInfuence;
                        //}
                        if (
                            jsonObject["GameGraphicsSettings"]["GameQualitySettings"][
                                "GameTextureQualitySettings"
                            ]["Mipbias"] != null
                            && SharedSettings
                                .instance.graphics.GetQualitySetting<TextureQualitySettings>()
                                .mipbias != GameTextureQualitySettings.Mipbias
                        )
                        {
                            i++;
                            if (log)
                                LogHelper.SendLog(
                                    $"Restoring 'graphics.GetQualitySetting<TextureQualitySettings>().mipbias'=> '{GameTextureQualitySettings.Mipbias}'"
                                );
                            SharedSettings
                                .instance.graphics.GetQualitySetting<TextureQualitySettings>()
                                .mipbias = GameTextureQualitySettings.Mipbias;
                        }
                        //if (
                        //    jsonObject["GameGraphicsSettings"]["GameQualitySettings"][
                        //        "GameTextureQualitySettings"
                        //    ]["FilterMode"] != null
                        //    && SharedSettings
                        //        .instance.graphics.GetQualitySetting<TextureQualitySettings>()
                        //        .filterMode != GameTextureQualitySettings.FilterMode
                        //)
                        //{
                        //    i++;
                        //    if (log)
                        //        LogHelper.SendLog(
                        //            $"Restoring 'graphics.GetQualitySetting<TextureQualitySettings>().filterMode'=> '{GameTextureQualitySettings.FilterMode}'"
                        //        );
                        //    SharedSettings
                        //        .instance.graphics.GetQualitySetting<TextureQualitySettings>()
                        //        .filterMode = GameTextureQualitySettings.FilterMode;
                        //}
                        }
                    }
                }

                if (jsonObject["GameInputSettings"] != null)
                {
                    GameInputSettings GameInputSettings = jsonObject["GameInputSettings"]
                        .ToObject<GameInputSettings>();

                    if (
                        jsonObject["GameInputSettings"]["ElevationDraggingEnabled"] != null
                        && SharedSettings.instance.input.elevationDraggingEnabled
                            != GameInputSettings.ElevationDraggingEnabled
                    )
                    {
                        i++;
                        if (log)
                            LogHelper.SendLog(
                                $"Restoring 'input.elevationDraggingEnabled'=> '{GameInputSettings.ElevationDraggingEnabled}'"
                            );
                        SharedSettings.instance.input.elevationDraggingEnabled =
                            GameInputSettings.ElevationDraggingEnabled;
                    }
                    if (
                        jsonObject["GameInputSettings"]["UseLegacyCamera"] != null
                        && SharedSettings.instance.input.useLegacyCamera
                            != GameInputSettings.UseLegacyCamera
                    )
                    {
                        i++;
                        if (log)
                            LogHelper.SendLog(
                                $"Restoring 'input.useLegacyCamera'=> '{GameInputSettings.UseLegacyCamera}'"
                            );
                        SharedSettings.instance.input.useLegacyCamera =
                            GameInputSettings.UseLegacyCamera;
                    }
                    if (
                        jsonObject["GameInputSettings"]["MouseScrollSensitivity"] != null
                        && SharedSettings.instance.input.mouseScrollSensitivity
                            != GameInputSettings.MouseScrollSensitivity
                    )
                    {
                        i++;
                        if (log)
                            LogHelper.SendLog(
                                $"Restoring 'input.mouseScrollSensitivity'=> '{GameInputSettings.MouseScrollSensitivity}'"
                            );
                        SharedSettings.instance.input.mouseScrollSensitivity =
                            GameInputSettings.MouseScrollSensitivity;
                    }
                    if (
                        jsonObject["GameInputSettings"]["KeyboardMoveSensitivity"] != null
                        && SharedSettings.instance.input.keyboardMoveSensitivity
                            != GameInputSettings.KeyboardMoveSensitivity
                    )
                    {
                        i++;
                        if (log)
                            LogHelper.SendLog(
                                $"Restoring 'input.keyboardMoveSensitivity'=> '{GameInputSettings.KeyboardMoveSensitivity}'"
                            );
                        SharedSettings.instance.input.keyboardMoveSensitivity =
                            GameInputSettings.KeyboardMoveSensitivity;
                    }
                    if (
                        jsonObject["GameInputSettings"]["KeyboardRotateSensitivity"] != null
                        && SharedSettings.instance.input.keyboardRotateSensitivity
                            != GameInputSettings.KeyboardRotateSensitivity
                    )
                    {
                        i++;
                        if (log)
                            LogHelper.SendLog(
                                $"Restoring 'input.keyboardRotateSensitivity'=> '{GameInputSettings.KeyboardRotateSensitivity}'"
                            );
                        SharedSettings.instance.input.keyboardRotateSensitivity =
                            GameInputSettings.KeyboardRotateSensitivity;
                    }
                    if (
                        jsonObject["GameInputSettings"]["KeyboardZoomSensitivity"] != null
                        && SharedSettings.instance.input.keyboardZoomSensitivity
                            != GameInputSettings.KeyboardZoomSensitivity
                    )
                    {
                        i++;
                        if (log)
                            LogHelper.SendLog(
                                $"Restoring 'input.keyboardZoomSensitivity'=> '{GameInputSettings.KeyboardZoomSensitivity}'"
                            );
                        SharedSettings.instance.input.keyboardZoomSensitivity =
                            GameInputSettings.KeyboardZoomSensitivity;
                    }
                    if (
                        jsonObject["GameInputSettings"]["MouseMoveSensitivity"] != null
                        && SharedSettings.instance.input.mouseMoveSensitivity
                            != GameInputSettings.MouseMoveSensitivity
                    )
                    {
                        i++;
                        if (log)
                            LogHelper.SendLog(
                                $"Restoring 'input.mouseMoveSensitivity'=> '{GameInputSettings.MouseMoveSensitivity}'"
                            );
                        SharedSettings.instance.input.mouseMoveSensitivity =
                            GameInputSettings.MouseMoveSensitivity;
                    }
                    if (
                        jsonObject["GameInputSettings"]["MouseRotateSensitivity"] != null
                        && SharedSettings.instance.input.mouseRotateSensitivity
                            != GameInputSettings.MouseRotateSensitivity
                    )
                    {
                        i++;
                        if (log)
                            LogHelper.SendLog(
                                $"Restoring 'input.mouseRotateSensitivity'=> '{GameInputSettings.MouseRotateSensitivity}'"
                            );
                        SharedSettings.instance.input.mouseRotateSensitivity =
                            GameInputSettings.MouseRotateSensitivity;
                    }
                    if (
                        jsonObject["GameInputSettings"]["MouseZoomSensitivity"] != null
                        && SharedSettings.instance.input.mouseZoomSensitivity
                            != GameInputSettings.MouseZoomSensitivity
                    )
                    {
                        i++;
                        if (log)
                            LogHelper.SendLog(
                                $"Restoring 'input.mouseZoomSensitivity'=> '{GameInputSettings.MouseZoomSensitivity}'"
                            );
                        SharedSettings.instance.input.mouseZoomSensitivity =
                            GameInputSettings.MouseZoomSensitivity;
                    }
                    if (
                        jsonObject["GameInputSettings"]["MouseInvertX"] != null
                        && SharedSettings.instance.input.mouseInvertX
                            != GameInputSettings.MouseInvertX
                    )
                    {
                        i++;
                        if (log)
                            LogHelper.SendLog(
                                $"Restoring 'input.mouseInvertX'=> '{GameInputSettings.MouseInvertX}'"
                            );
                        SharedSettings.instance.input.mouseInvertX = GameInputSettings.MouseInvertX;
                    }
                    if (
                        jsonObject["GameInputSettings"]["MouseInvertY"] != null
                        && SharedSettings.instance.input.mouseInvertY
                            != GameInputSettings.MouseInvertY
                    )
                    {
                        i++;
                        if (log)
                            LogHelper.SendLog(
                                $"Restoring 'input.mouseInvertY'=> '{GameInputSettings.MouseInvertY}'"
                            );
                        SharedSettings.instance.input.mouseInvertY = GameInputSettings.MouseInvertY;
                    }
                    if (
                        jsonObject["GameInputSettings"]["GamepadMoveSensitivity"] != null
                        && SharedSettings.instance.input.gamepadMoveSensitivity
                            != GameInputSettings.GamepadMoveSensitivity
                    )
                    {
                        i++;
                        if (log)
                            LogHelper.SendLog(
                                $"Restoring 'input.gamepadMoveSensitivity'=> '{GameInputSettings.GamepadMoveSensitivity}'"
                            );
                        SharedSettings.instance.input.gamepadMoveSensitivity =
                            GameInputSettings.GamepadMoveSensitivity;
                    }
                    if (
                        jsonObject["GameInputSettings"]["GamepadRotateSensitivity"] != null
                        && SharedSettings.instance.input.gamepadRotateSensitivity
                            != GameInputSettings.GamepadRotateSensitivity
                    )
                    {
                        i++;
                        if (log)
                            LogHelper.SendLog(
                                $"Restoring 'input.gamepadRotateSensitivity'=> '{GameInputSettings.GamepadRotateSensitivity}'"
                            );
                        SharedSettings.instance.input.gamepadRotateSensitivity =
                            GameInputSettings.GamepadRotateSensitivity;
                    }
                    if (
                        jsonObject["GameInputSettings"]["GamepadZoomSensitivity"] != null
                        && SharedSettings.instance.input.gamepadZoomSensitivity
                            != GameInputSettings.GamepadZoomSensitivity
                    )
                    {
                        i++;
                        if (log)
                            LogHelper.SendLog(
                                $"Restoring 'input.gamepadZoomSensitivity'=> '{GameInputSettings.GamepadZoomSensitivity}'"
                            );
                        SharedSettings.instance.input.gamepadZoomSensitivity =
                            GameInputSettings.GamepadZoomSensitivity;
                    }
                    if (
                        jsonObject["GameInputSettings"]["GamepadInvertX"] != null
                        && SharedSettings.instance.input.gamepadInvertX
                            != GameInputSettings.GamepadInvertX
                    )
                    {
                        i++;
                        if (log)
                            LogHelper.SendLog(
                                $"Restoring 'input.gamepadInvertX'=> '{GameInputSettings.GamepadInvertX}'"
                            );
                        SharedSettings.instance.input.gamepadInvertX =
                            GameInputSettings.GamepadInvertX;
                    }
                    if (
                        jsonObject["GameInputSettings"]["GamepadInvertY"] != null
                        && SharedSettings.instance.input.gamepadInvertY
                            != GameInputSettings.GamepadInvertY
                    )
                    {
                        i++;
                        if (log)
                            LogHelper.SendLog(
                                $"Restoring 'input.gamepadInvertY'=> '{GameInputSettings.GamepadInvertY}'"
                            );
                        SharedSettings.instance.input.gamepadInvertY =
                            GameInputSettings.GamepadInvertY;
                    }
                }

                if (jsonObject["GameInterfaceSettings"] != null)
                {
                    GameInterfaceSettings GameInterfaceSettings = jsonObject[
                        "GameInterfaceSettings"
                    ]
                        .ToObject<GameInterfaceSettings>();

                    if (
                        jsonObject["GameInterfaceSettings"]["SavedInterfaceStyle"] != null
                        && SharedSettings.instance.userInterface.savedInterfaceStyle
                            != GameInterfaceSettings.SavedInterfaceStyle
                    )
                    {
                        i++;
                        if (log)
                            LogHelper.SendLog(
                                $"Restoring 'userInterface.savedInterfaceStyle'=> '{GameInterfaceSettings.SavedInterfaceStyle}'"
                            );
                        SharedSettings.instance.userInterface.savedInterfaceStyle =
                            GameInterfaceSettings.SavedInterfaceStyle;
                    }
                    if (
                        jsonObject["GameInterfaceSettings"]["SavedInterfaceTransparency"] != null
                        && SharedSettings.instance.userInterface.savedInterfaceTransparency
                            != GameInterfaceSettings.SavedInterfaceTransparency
                    )
                    {
                        i++;
                        if (log)
                            LogHelper.SendLog(
                                $"Restoring 'userInterface.savedInterfaceStyle'=> '{GameInterfaceSettings.SavedInterfaceTransparency}'"
                            );
                        SharedSettings.instance.userInterface.savedInterfaceTransparency =
                            GameInterfaceSettings.SavedInterfaceTransparency;
                    }
                    if (
                        jsonObject["GameInterfaceSettings"]["CurrentLocale"] != null
                        && SharedSettings.instance.userInterface.currentLocale
                            != GameInterfaceSettings.CurrentLocale
                    )
                    {
                        i++;
                        if (log)
                            LogHelper.SendLog(
                                $"Restoring 'userInterface.currentLocale'=> '{GameInterfaceSettings.CurrentLocale}'"
                            );
                        SharedSettings.instance.userInterface.currentLocale =
                            GameInterfaceSettings.CurrentLocale;
                    }
                    if (
                        jsonObject["GameInterfaceSettings"]["UseLegacyInterface"] != null
                        && SharedSettings.instance.userInterface.useLegacyInterface
                            != GameInterfaceSettings.UseLegacyInterface
                    )
                    {
                        i++;
                        if (log)
                            LogHelper.SendLog(
                                $"Restoring 'userInterface.useLegacyInterface'=> '{GameInterfaceSettings.UseLegacyInterface}'"
                            );
                        SharedSettings.instance.userInterface.useLegacyInterface =
                            GameInterfaceSettings.UseLegacyInterface;
                    }
                    if (!loadedMods.Contains("ExtraUIScreens"))
                    {
                        if (
                            jsonObject["GameInterfaceSettings"]["InterfaceStyle"] != null
                            && SharedSettings.instance.userInterface.interfaceStyle
                                != GameInterfaceSettings.InterfaceStyle
                        )
                        {
                            i++;
                            if (log)
                                LogHelper.SendLog(
                                    $"Restoring 'userInterface.interfaceStyle'=> '{GameInterfaceSettings.InterfaceStyle}'"
                                );
                            SharedSettings.instance.userInterface.interfaceStyle =
                                GameInterfaceSettings.InterfaceStyle;
                        }
                    }
                    else
                    {
                        LogHelper.SendLog(
                            "InterfaceStyle ignored because ExtraUIScreen is present."
                        );
                    }
                    if (
                        jsonObject["GameInterfaceSettings"]["InterfaceTransparency"] != null
                        && SharedSettings.instance.userInterface.interfaceTransparency
                            != GameInterfaceSettings.InterfaceTransparency
                    )
                    {
                        i++;
                        if (log)
                            LogHelper.SendLog(
                                $"Restoring 'userInterface.interfaceTransparency'=> '{GameInterfaceSettings.InterfaceTransparency}'"
                            );
                        SharedSettings.instance.userInterface.interfaceTransparency =
                            GameInterfaceSettings.InterfaceTransparency;
                    }
                    if (
                        jsonObject["GameInterfaceSettings"]["InterfaceScaling"] != null
                        && SharedSettings.instance.userInterface.interfaceScaling
                            != GameInterfaceSettings.InterfaceScaling
                    )
                    {
                        i++;
                        if (log)
                            LogHelper.SendLog(
                                $"Restoring 'userInterface.interfaceScaling'=> '{GameInterfaceSettings.InterfaceScaling}'"
                            );
                        SharedSettings.instance.userInterface.interfaceScaling =
                            GameInterfaceSettings.InterfaceScaling;
                    }
                    if (
                        jsonObject["GameInterfaceSettings"]["TextScale"] != null
                        && SharedSettings.instance.userInterface.textScale
                            != GameInterfaceSettings.TextScale
                    )
                    {
                        i++;
                        if (log)
                            LogHelper.SendLog(
                                $"Restoring 'userInterface.textScale'=> '{GameInterfaceSettings.TextScale}'"
                            );
                        SharedSettings.instance.userInterface.textScale =
                            GameInterfaceSettings.TextScale;
                    }
                    if (
                        jsonObject["GameInterfaceSettings"]["ToolbarScale"] != null
                        && SharedSettings.instance.userInterface.toolbarScale
                            != GameInterfaceSettings.ToolbarScale
                    )
                    {
                        i++;
                        if (log)
                            LogHelper.SendLog(
                                $"Restoring 'userInterface.toolbarScale'=> '{GameInterfaceSettings.ToolbarScale}'"
                            );
                        SharedSettings.instance.userInterface.toolbarScale =
                            GameInterfaceSettings.ToolbarScale;
                    }
                    if (
                        jsonObject["GameInterfaceSettings"]["UnlockHighlightsEnabled"] != null
                        && SharedSettings.instance.userInterface.unlockHighlightsEnabled
                            != GameInterfaceSettings.UnlockHighlightsEnabled
                    )
                    {
                        i++;
                        if (log)
                            LogHelper.SendLog(
                                $"Restoring 'userInterface.unlockHighlightsEnabled'=> '{GameInterfaceSettings.UnlockHighlightsEnabled}'"
                            );
                        SharedSettings.instance.userInterface.unlockHighlightsEnabled =
                            GameInterfaceSettings.UnlockHighlightsEnabled;
                    }
                    if (
                        jsonObject["GameInterfaceSettings"]["ChirperPopupsEnabled"] != null
                        && SharedSettings.instance.userInterface.chirperPopupsEnabled
                            != GameInterfaceSettings.ChirperPopupsEnabled
                    )
                    {
                        i++;
                        if (log)
                            LogHelper.SendLog(
                                $"Restoring 'userInterface.chirperPopupsEnabled'=> '{GameInterfaceSettings.ChirperPopupsEnabled}'"
                            );
                        SharedSettings.instance.userInterface.chirperPopupsEnabled =
                            GameInterfaceSettings.ChirperPopupsEnabled;
                    }
                    if (
                        jsonObject["GameInterfaceSettings"]["InputHintsType"] != null
                        && SharedSettings.instance.userInterface.inputHintsType
                            != GameInterfaceSettings.InputHintsType
                    )
                    {
                        i++;
                        if (log)
                            LogHelper.SendLog(
                                $"Restoring 'userInterface.inputHintsType'=> '{GameInterfaceSettings.InputHintsType}'"
                            );
                        SharedSettings.instance.userInterface.inputHintsType =
                            GameInterfaceSettings.InputHintsType;
                    }
                    if (
                        jsonObject["GameInterfaceSettings"]["KeyboardLayout"] != null
                        && SharedSettings.instance.userInterface.keyboardLayout
                            != GameInterfaceSettings.KeyboardLayout
                    )
                    {
                        i++;
                        if (log)
                            LogHelper.SendLog(
                                $"Restoring 'userInterface.keyboardLayout'=> '{GameInterfaceSettings.KeyboardLayout}'"
                            );
                        SharedSettings.instance.userInterface.keyboardLayout =
                            GameInterfaceSettings.KeyboardLayout;
                    }
                    if (
                        jsonObject["GameInterfaceSettings"]["TimeFormat"] != null
                        && SharedSettings.instance.userInterface.timeFormat
                            != GameInterfaceSettings.TimeFormat
                    )
                    {
                        i++;
                        if (log)
                            LogHelper.SendLog(
                                $"Restoring 'userInterface.timeFormat'=> '{GameInterfaceSettings.TimeFormat}'"
                            );
                        SharedSettings.instance.userInterface.timeFormat =
                            GameInterfaceSettings.TimeFormat;
                    }
                    if (
                        jsonObject["GameInterfaceSettings"]["TemperatureUnit"] != null
                        && SharedSettings.instance.userInterface.temperatureUnit
                            != GameInterfaceSettings.TemperatureUnit
                    )
                    {
                        i++;
                        if (log)
                            LogHelper.SendLog(
                                $"Restoring 'userInterface.temperatureUnit'=> '{GameInterfaceSettings.TemperatureUnit}'"
                            );
                        SharedSettings.instance.userInterface.temperatureUnit =
                            GameInterfaceSettings.TemperatureUnit;
                    }
                    if (
                        jsonObject["GameInterfaceSettings"]["UnitSystem"] != null
                        && SharedSettings.instance.userInterface.unitSystem
                            != GameInterfaceSettings.UnitSystem
                    )
                    {
                        i++;
                        if (log)
                            LogHelper.SendLog(
                                $"Restoring 'userInterface.unitSystem'=> '{GameInterfaceSettings.UnitSystem}'"
                            );
                        SharedSettings.instance.userInterface.unitSystem =
                            GameInterfaceSettings.UnitSystem;
                    }
                    if (
                        jsonObject["GameInterfaceSettings"]["BlockingPopupsEnabled"] != null
                        && SharedSettings.instance.userInterface.blockingPopupsEnabled
                            != GameInterfaceSettings.BlockingPopupsEnabled
                    )
                    {
                        i++;
                        if (log)
                            LogHelper.SendLog(
                                $"Restoring 'userInterface.blockingPopupsEnabled'=> '{GameInterfaceSettings.BlockingPopupsEnabled}'"
                            );
                        SharedSettings.instance.userInterface.blockingPopupsEnabled =
                            GameInterfaceSettings.BlockingPopupsEnabled;
                    }
                    if (
                        jsonObject["GameInterfaceSettings"]["AssetEditorInspectorsCollapsed"]
                            != null
                        && SharedSettings.instance.userInterface.assetEditorInspectorsCollapsed
                            != GameInterfaceSettings.AssetEditorInspectorsCollapsed
                    )
                    {
                        i++;
                        if (log)
                            LogHelper.SendLog(
                                $"Restoring 'userInterface.assetEditorInspectorsCollapsed'=> '{GameInterfaceSettings.AssetEditorInspectorsCollapsed}'"
                            );
                        SharedSettings.instance.userInterface.assetEditorInspectorsCollapsed =
                            GameInterfaceSettings.AssetEditorInspectorsCollapsed;
                    }
                }

                if (jsonObject["GameUserState"] != null)
                {
                    GameUserState GameUserState = jsonObject["GameUserState"]
                        .ToObject<GameUserState>();

                    if (
                        jsonObject["GameUserState"]["LastCloudTarget"] != null
                        && SharedSettings.instance.userState.lastCloudTarget
                            != GameUserState.LastCloudTarget
                    )
                    {
                        i++;
                        if (log)
                            LogHelper.SendLog(
                                $"Restoring 'userState.lastCloudTarget'=> '{GameUserState.LastCloudTarget}'"
                            );
                        SharedSettings.instance.userState.lastCloudTarget =
                            GameUserState.LastCloudTarget;
                    }
                    if (
                        jsonObject["GameUserState"]["AutoplayTutorials"] != null
                        && SharedSettings.instance.userState.autoplayTutorials
                            != GameUserState.AutoplayTutorials
                    )
                    {
                        i++;
                        if (log)
                            LogHelper.SendLog(
                                $"Restoring 'userState.autoplayTutorials'=> '{GameUserState.AutoplayTutorials}'"
                            );
                        SharedSettings.instance.userState.autoplayTutorials =
                            GameUserState.AutoplayTutorials;
                    }
                    if (
                        jsonObject["GameUserState"]["LeftHandTraffic"] != null
                        && SharedSettings.instance.userState.leftHandTraffic
                            != GameUserState.LeftHandTraffic
                    )
                    {
                        i++;
                        if (log)
                            LogHelper.SendLog(
                                $"Restoring 'userState.leftHandTraffic'=> '{GameUserState.LeftHandTraffic}'"
                            );
                        SharedSettings.instance.userState.leftHandTraffic =
                            GameUserState.LeftHandTraffic;
                    }
                    if (
                        jsonObject["GameUserState"]["NaturalDisasters"] != null
                        && SharedSettings.instance.userState.naturalDisasters
                            != GameUserState.NaturalDisasters
                    )
                    {
                        i++;
                        if (log)
                            LogHelper.SendLog(
                                $"Restoring 'userState.naturalDisasters'=> '{GameUserState.NaturalDisasters}'"
                            );
                        SharedSettings.instance.userState.naturalDisasters =
                            GameUserState.NaturalDisasters;
                    }
                    if (
                        jsonObject["GameUserState"]["UnlockAll"] != null
                        && SharedSettings.instance.userState.unlockAll != GameUserState.UnlockAll
                    )
                    {
                        i++;
                        if (log)
                            LogHelper.SendLog(
                                $"Restoring 'userState.unlockAll'=> '{GameUserState.UnlockAll}'"
                            );
                        SharedSettings.instance.userState.unlockAll = GameUserState.UnlockAll;
                    }
                    if (
                        jsonObject["GameUserState"]["UnlimitedMoney"] != null
                        && SharedSettings.instance.userState.unlimitedMoney
                            != GameUserState.UnlimitedMoney
                    )
                    {
                        i++;
                        if (log)
                            LogHelper.SendLog(
                                $"Restoring 'userState.unlimitedMoney'=> '{GameUserState.UnlimitedMoney}'"
                            );
                        SharedSettings.instance.userState.unlimitedMoney =
                            GameUserState.UnlimitedMoney;
                    }
                    if (
                        jsonObject["GameUserState"]["UnlockMapTiles"] != null
                        && SharedSettings.instance.userState.unlockMapTiles
                            != GameUserState.UnlockMapTiles
                    )
                    {
                        i++;
                        if (log)
                            LogHelper.SendLog(
                                $"Restoring 'userState.unlockMapTiles'=> '{GameUserState.UnlockMapTiles}'"
                            );
                        SharedSettings.instance.userState.unlockMapTiles =
                            GameUserState.UnlockMapTiles;
                    }
                    if (
                        jsonObject["GameUserState"]["SeenWhatsNew"] != null
                        && (
                            SharedSettings.instance.userState.seenWhatsNew == null
                            || SharedSettings.instance.userState.seenWhatsNew.Count == 0
                            || !SharedSettings.instance.userState.seenWhatsNew.SequenceEqual(
                                GameUserState.SeenWhatsNew
                            )
                        )
                    )
                    {
                        i++;
                        if (log)
                            LogHelper.SendLog(
                                $"Restoring 'userState.seenWhatsNew'=> '{GameUserState.SeenWhatsNew.ToJSONString()}'"
                            );

                        GameUserState.SeenWhatsNew ??= new List<string>();
                        SharedSettings.instance.userState.seenWhatsNew = GameUserState.SeenWhatsNew;

                        try
                        {
                            var sys =
                                World.DefaultGameObjectInjectionWorld.GetOrCreateSystemManaged<WhatsNewPanelUISystem>();
                            var mi = typeof(WhatsNewPanelUISystem).GetMethod(
                                "OnClose",
                                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public
                            );

                            mi.Invoke(sys, new object[] { true });
                        }
                        catch (Exception ex)
                        {
                            LogHelper.SendLog($"Failed to close WhatsNewPanel: {ex}");
                        }
                    }
                    if (
                        jsonObject["GameUserState"]["ZoneFillAlphas"] != null
                        && (
                            SharedSettings.instance.userState.zoneFillAlphas == null
                            || SharedSettings.instance.userState.zoneFillAlphas.Count == 0
                        )
                    )
                    {
                        i++;
                        if (log)
                            LogHelper.SendLog(
                                $"Restoring 'userState.zoneFillAlphas'=> '{GameUserState.ZoneFillAlphas.ToJSONString()}'"
                            );

                        GameUserState.ZoneFillAlphas ??= new Dictionary<string, float>();
                        SharedSettings.instance.userState.zoneFillAlphas =
                            GameUserState.ZoneFillAlphas;
                    }
                    if (
                        jsonObject["GameUserState"]["ZoneEdgeAlphas"] != null
                        && (
                            SharedSettings.instance.userState.zoneEdgeAlphas == null
                            || SharedSettings.instance.userState.zoneEdgeAlphas.Count == 0
                        )
                    )
                    {
                        i++;
                        if (log)
                            LogHelper.SendLog(
                                $"Restoring 'userState.zoneEdgeAlphas'=> '{GameUserState.ZoneEdgeAlphas.ToJSONString()}'"
                            );

                        GameUserState.ZoneEdgeAlphas ??= new Dictionary<string, float>();
                        SharedSettings.instance.userState.zoneEdgeAlphas =
                            GameUserState.ZoneEdgeAlphas;
                    }
                }
                if (i > 0)
                {
                    SharedSettings.instance.Apply();
                    LogHelper.SendLog(
                        $"Game Settings Restoration Complete: {Path.GetFileName(backupFile)}... {i} options restored."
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
                    ;
                }
                else
                {
                    LogHelper.SendLog("No changes found to restore Game Settings...");
                }
            }
            catch (Exception ex)
            {
                LogHelper.SendLog($"Game Settings Restoration Failed: {ex}");
            }
        }

        //public static void SetErrorMuteCooldown(int value)
        //{
        //    SharedSettings.instance.userInterface.errorMuteCooldownSeconds = value;
        //}
    }
}
