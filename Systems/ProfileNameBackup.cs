using System;
using System.IO;
using Colossal.PSI.Environment;
using Game;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using StarQ.Shared.Extensions;

namespace SimpleModCheckerPlus.Systems
{
    public class ProfileNames
    {
        public string Profile1 { get; set; }
        public string Profile2 { get; set; }
        public string Profile3 { get; set; }
        public string Profile4 { get; set; }
        public string Profile5 { get; set; }
        public string Profile6 { get; set; }
        public string Profile7 { get; set; }
        public string Profile8 { get; set; }
        public string Profile9 { get; set; }
    }

    public partial class ProfileNameBackup : GameSystemBase
    {
        private readonly string backupFile =
            $"{Mod.DataDir}\\SettingsBackup\\ProfileNameBackup.json";

        protected override void OnCreate()
        {
            if (File.Exists(backupFile))
                RestoreBackup();
        }

        protected override void OnUpdate() { }

        public void CreateBackup()
        {
            try
            {
                string directoryPath = Path.GetDirectoryName(backupFile);

                if (!string.IsNullOrEmpty(directoryPath))
                    Directory.CreateDirectory(directoryPath);

                ProfileNames ProfileNames = new()
                {
                    Profile1 = Mod.m_Setting.ProfileName1,
                    Profile2 = Mod.m_Setting.ProfileName2,
                    Profile3 = Mod.m_Setting.ProfileName3,
                    Profile4 = Mod.m_Setting.ProfileName4,
                    Profile5 = Mod.m_Setting.ProfileName5,
                    Profile6 = Mod.m_Setting.ProfileName6,
                    Profile7 = Mod.m_Setting.ProfileName7,
                    Profile8 = Mod.m_Setting.ProfileName8,
                    Profile9 = Mod.m_Setting.ProfileName9,
                };

                File.WriteAllText(
                    backupFile,
                    JsonConvert.SerializeObject(ProfileNames, Formatting.Indented)
                );
            }
            catch (Exception ex)
            {
                LogHelper.SendLog(ex);
            }
        }

        public void RestoreBackup()
        {
            LogHelper.SendLog($"Restore backup {backupFile}");
            try
            {
                if (!File.Exists(backupFile))
                {
                    LogHelper.SendLog($"{backupFile} doesn't exist");
                    return;
                }

                ProfileNames profiles = JsonConvert.DeserializeObject<ProfileNames>(
                    File.ReadAllText(backupFile)
                );

                if (profiles == null)
                    return;

                Setting settings = Mod.m_Setting;

                settings.ProfileName1 = profiles.Profile1;
                settings.ProfileName2 = profiles.Profile2;
                settings.ProfileName3 = profiles.Profile3;
                settings.ProfileName4 = profiles.Profile4;
                settings.ProfileName5 = profiles.Profile5;
                settings.ProfileName6 = profiles.Profile6;
                settings.ProfileName7 = profiles.Profile7;
                settings.ProfileName8 = profiles.Profile8;
                settings.ProfileName9 = profiles.Profile9;
            }
            catch (Exception ex)
            {
                LogHelper.SendLog(ex);
            }
            ++Mod.m_Setting.ProfileListVersion;
        }
    }
}
