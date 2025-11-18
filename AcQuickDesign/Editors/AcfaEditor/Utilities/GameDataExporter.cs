using AcQuickDesign.Editors.AcfaEditor.Data;
using AcQuickDesign.Resources;
using AcSaveFormats.ArmoredCoreForAnswer;
using AcSaveFormats.ArmoredCoreForAnswer.Xbox360;
using System;
using System.IO;

namespace AcQuickDesign.Editors.AcfaEditor.Utilities
{
    internal static class GameDataExporter
    {
        public static void Export(string folder, ExportGameData gameData, bool jp, bool xbox)
        {
            if (xbox)
            {
                ExportPs3(folder, gameData, jp);
            }
            else
            {
                ExportXbox360(folder, gameData);
            }
        }

        private static void ExportPs3(string folder, ExportGameData gameData, bool jp)
        {
            var design = gameData.Design;

            bool utf16 = !jp;
            design.Write(Path.Combine(folder, "ACDES.DAT"), utf16, false);

            string iconName = Path.Combine("ArmoredCoreForAnswer", "icon1.png");
            AssetPath.CopyImageTo(iconName, "ICON0.PNG", folder);

            string picName = Path.Combine("ArmoredCoreForAnswer", "pic1.png");
            AssetPath.CopyImageTo(picName, "PIC1.PNG", folder);
        }

        private static void ExportXbox360(string folder, ExportGameData gameData)
        {
            var design = gameData.Design;
            var gameProgress = new GameProgress();
            var optionsSettings = new OptionsSettings();
            var playerData = new PlayerData();
            var apgd = new APGD(design, gameProgress, optionsSettings, playerData);

            apgd.Write(Path.Combine(folder, "APGD.DAT"));

            string thumbnailName = Path.Combine("ArmoredCoreForAnswer", "icon360.png");
            AssetPath.CopyImageTo(thumbnailName, "__thumbnail.png", folder);

            var content = BuildContent(folder, design, playerData);
            var contentinfo = new ContentInfo
            {
                Unk00 = 0,
                ContentSize = 31832,
                InfoSize = 5926,
                Unk0C = 2,
                Unk0E = 96,
                Unk0F = 0
            };

            string folderName = Path.GetFileName(folder);
            content.Write(Path.Combine(folder, $"{folderName}_CONTENT"));
            contentinfo.Write(Path.Combine(folder, $"{folderName}_CONTENTINFO"));
        }

        private static GameDataContent BuildContent(string folder, Design design, PlayerData playerData)
        {
            // Try to parse save index
            // TODO: Might need to make a better way of doing this
            int saveIndex = 0;
            const string DefaultFolderNameStart = "GAMEDAT000";
            string folderName = Path.GetFileName(folder);
            if (folderName.StartsWith(DefaultFolderNameStart, StringComparison.InvariantCultureIgnoreCase)
                && folderName.Length >= DefaultFolderNameStart.Length + 1
                && int.TryParse($"{folderName[DefaultFolderNameStart.Length]}", out int digit))
            {
                saveIndex = digit;
            }

            var content = new GameDataContent
            {
                Index = saveIndex,
                LynxName = playerData.LynxName,
                AcName = design.DesignName,
                Rank = playerData.Rank,
                Complete = playerData.Completed,
                CollaredRank = playerData.CollaredRank,
                OrcaRank = playerData.OrcaRank,
                Coam = playerData.Coam,
                PlayTimeSeconds = playerData.PlayTimeSeconds
            };

            return content;
        }
    }
}
