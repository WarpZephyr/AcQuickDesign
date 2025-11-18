using AcQuickDesign.Configuration;
using AcQuickDesign.Editors.AcfaEditor.Data;
using AcQuickDesign.Editors.AcfaEditor.Popups;
using AcQuickDesign.Editors.AcfaEditor.Utilities;
using AcQuickDesign.Editors.AcfaEditor.Views;
using AcQuickDesign.Editors.Framework;
using AcQuickDesign.Input;
using AcQuickDesign.Interface;
using AcQuickDesign.Logging;
using AcQuickDesign.Processes;
using AcQuickDesign.Resources;
using AcSaveFormats.ArmoredCoreForAnswer.Xbox360;
using ImGuiNET;
using System;
using System.Diagnostics;
using System.IO;
using System.Numerics;
using Veldrid.MetalBindings;

namespace AcQuickDesign.Editors.AcfaEditor
{
    public class AcfaEditorScreen : IEditorScreen
    {
        public string EditorName
            => "Acfa Design Editor";

        private readonly ProcessSelector ProcessSelector;
        private readonly MemorySaveLoad SaveLoad;
        private readonly DesignView DesignView;
        private readonly ExportPopup ExportPopup;
        private readonly AcColorSetPopup ColorPopup;
        private bool disposedValue;

        public AcfaEditorScreen(ResourceHandler resourceHandler)
        {
            ProcessSelector = new ProcessSelector();
            SaveLoad = new MemorySaveLoad();
            ExportPopup = new ExportPopup();
            ExportPopup.ExportPressed += ExportPressed;

            ColorPopup = new AcColorSetPopup();

            DesignView = new DesignView(resourceHandler, ColorPopup);
        }

        public void Update(float deltaTime)
        {
            if (InputTracker.HasDragDrop())
            {
                string path = InputTracker.GetDragDrop();
                if (Directory.Exists(path))
                {
                    LoadFolder(path);
                }
                else if (File.Exists(path))
                {
                    LoadFile(path);
                }
            }
        }

        #region IO

        private void LoadFile(string path)
        {
            const StringComparison strComp = StringComparison.InvariantCultureIgnoreCase;
            if (path.EndsWith("APGD.DAT", strComp))
            {
                try
                {
                    var apgd = APGD.Read(path);
                    DesignView.Load(apgd.Design);
                    Log.WriteLine("Loaded Xbox 360 APGD Save.");
                }
                catch (Exception ex)
                {
                    Log.WriteLine($"Error: Xbox 360 APGD Save load failed: {ex.Message}");
                }
            }
            else if (path.EndsWith("GPROG.DAT", strComp))
            {
                Log.WriteLine("Skipping Game Progress Save.");
            }
            else if (path.EndsWith("PDATA.DAT", strComp))
            {
                Log.WriteLine("Skipping Player Data Save.");
            }
            else if (path.EndsWith("OSET.DAT", strComp))
            {
                Log.WriteLine("Skipping Options/Settings Save.");
            }
            else if (path.EndsWith("ACDES.DAT", strComp))
            {
                DesignView.Load(path);
                Log.WriteLine("Loaded Current Design Save.");
            }
            else if (path.EndsWith("DESDOC.DAT", strComp))
            {
                Log.WriteLine("Skipping Design Document Save.");
            }
            else if (path.EndsWith("PAINT.DAT", strComp))
            {
                Log.WriteLine("Skipping Paint Save.");
            }
            else if (path.EndsWith(".PNG", strComp) ||
                path.EndsWith("PARAM.SFO", strComp) ||
                path.EndsWith("GAMEDAT0000_CONTENT", strComp) ||
                path.EndsWith("GAMEDAT0000_CONTENTINFO", strComp))
            {
                Log.WriteLine($"Skipping: \"{path}\"");
            }
            else
            {
                Log.WriteLine($"Warning: File unrecognized: \"{path}\"");
            }
        }

        private void LoadFolder(string folder)
        {
            foreach (string file in Directory.EnumerateFiles(folder, "*", SearchOption.TopDirectoryOnly))
            {
                LoadFile(file);
            }
        }

        private void OpenFiles()
        {
            string[] paths = FileDialog.OpenFiles();
            for (int i = 0; i < paths.Length; i++)
            {
                LoadFile(paths[i]);
            }
        }

        private void OpenFolder()
        {
            string? folder = FileDialog.OpenFolder();
            if (string.IsNullOrEmpty(folder) || !Directory.Exists(folder))
            {
                return;
            }

            LoadFolder(folder);
        }

        private void OpenInstallFolder()
        {
            string? folder = FileDialog.OpenFolder();
            if (string.IsNullOrEmpty(folder) || !Directory.Exists(folder))
            {
                return;
            }

            AppConfig.Current.AcfaInstallDirectory = folder;
        }

        private void OpenDiscFolder()
        {
            string? folder = FileDialog.OpenFolder();
            if (string.IsNullOrEmpty(folder) || !Directory.Exists(folder))
            {
                return;
            }

            AppConfig.Current.AcfaDiscDirectory = folder;
        }

        #endregion

        #region Export

        private void ExportPressed(object? sender, ExportEventArgs exportArgs)
        {
            string? path = FileDialog.OpenFolder();
            if (!FileDialog.ValidFolder(path))
            {
                return;
            }

            var exportName = exportArgs.ExportName;
            var game = exportArgs.Game;
            var platform = exportArgs.Platform;
            var region = exportArgs.Region;
            var kind = exportArgs.Kind;

            string folder = Path.Combine(path, exportName);
            Directory.CreateDirectory(folder);

            bool jp = region == RegionType.JP;
            bool xbox = platform == PlatformType.Xbox360;

            try
            {
                switch (kind)
                {
                    case ExportKind.GameData:
                        var gameData = new ExportGameData(DesignView.GetData());
                        GameDataExporter.Export(folder, gameData, jp, xbox);
                        Log.WriteLine($"Exported {region} {(xbox ? "Xbox 360" : "PS3")} game data save to folder: {folder}");
                        break;
                }
            }
            catch (Exception ex)
            {
                Log.WriteLine($"Export failed: {ex}");
            }
        }

        #endregion

        #region Menu Gui

        public void OnMenuGui()
        {
            FileDropdown();
            OptionsDropdown();
        }

        private void FileDropdown()
        {
            if (ImGui.BeginMenu($"File##{nameof(AcfaEditorScreen)}"))
            {
                if (ImGui.MenuItem("Open Files"))
                {
                    OpenFiles();
                }

                if (ImGui.MenuItem("Open Folder"))
                {
                    OpenFolder();
                }

                if (ImGui.MenuItem("Open Install Folder"))
                {
                    OpenInstallFolder();
                }

                if (ImGui.MenuItem("Open Disc Folder"))
                {
                    OpenDiscFolder();
                }

                ImGui.Separator();

                if (ImGui.MenuItem("Export"))
                {
                    ExportPopup.OpenPopup = true;
                }

                ImGui.EndMenu();
            }

            if (ImGui.BeginMenu($"Process##{nameof(AcfaEditorScreen)}"))
            {
                if (ImGui.MenuItem("Quick Load"))
                {
                    ProcessSelector.Select("rpcs3");
                    int selectedIndex = ProcessSelector.GetSelectedIndex();
                    if (selectedIndex > -1)
                    {
                        // Load Process
                        Process[] processes = ProcessSelector.GetProcesses();
                        SaveLoad.LoadProcess(new ProcessMap(processes[selectedIndex]));

                        // Load regulations
                        var oset = SaveLoad.LoadOptionsSettings();
                        if (oset != null)
                        {
                            DesignView.LoadRegulations(oset);
                        }

                        // Load design
                        var design = SaveLoad.LoadDesign(AppConfig.Current.IsUtf16, AppConfig.Current.IsXbox360);
                        if (design != null)
                        {
                            DesignView.Load(design);
                        }
                    }
                }

                if (ImGui.MenuItem("Quick Save"))
                {
                    // Does the same thing as "Save Design"
                    SaveLoad.SaveDesign(DesignView.GetData());
                }

                ImGui.Separator();

                ProcessesDropdown();

                if (ImGui.MenuItem("Reload Process List"))
                {
                    ProcessSelector.Reload();
                }

                if (ImGui.MenuItem("Load Design"))
                {
                    var data = SaveLoad.LoadDesign(AppConfig.Current.IsUtf16, AppConfig.Current.IsXbox360);
                    if (data != null)
                    {
                        DesignView.Load(data);
                    }
                }

                if (ImGui.MenuItem("Save Design"))
                {
                    SaveLoad.SaveDesign(DesignView.GetData());
                }

                if (ImGui.MenuItem("Load Regulations"))
                {
                    var data = SaveLoad.LoadOptionsSettings();
                    if (data != null)
                    {
                        DesignView.LoadRegulations(data);
                    }
                }

                ImGui.EndMenu();
            }
        }

        private void ProcessesDropdown()
        {
            int selectedIndex = ProcessSelector.GetSelectedIndex();
            string[] processNames = ProcessSelector.GetProcessNames();
            Process[] processes = ProcessSelector.GetProcesses();
            if (ImGui.Combo("Process", ref selectedIndex, processNames, processNames.Length))
            {
                ProcessSelector.Select(selectedIndex);
                SaveLoad.LoadProcess(new ProcessMap(processes[selectedIndex]));
            }
        }

        private void OptionsDropdown()
        {
            if (ImGui.BeginMenu($"Options##{nameof(AcfaEditorScreen)}"))
            {
                ImGuiEx.ComboEnum("Platform", ref AppConfig.Current.Platform);
                ImGuiEx.ComboEnum("Region", ref AppConfig.Current.Region);
                ImGuiEx.ComboEnum("Encoding", ref AppConfig.Current.Encoding);
                ImGui.Checkbox("Auto Detect Platform", ref AppConfig.Current.AutoDetectPlatform);
                ImGui.Checkbox("Auto Detect Region", ref AppConfig.Current.AutoDetectRegion);
                ImGui.Checkbox("Auto Detect Encoding", ref AppConfig.Current.AutoDetectEncoding);

                ImGui.EndMenu();
            }
        }

        #endregion

        #region Gui

        public void OnGui()
        {
            var scale = DPI.Current.GetUIScale();

            // Docking setup
            Vector2 wins = ImGui.GetWindowSize();
            Vector2 winp = ImGui.GetWindowPos();
            winp.Y += 20.0f * scale;
            wins.Y -= 20.0f * scale;
            ImGui.SetNextWindowPos(winp);
            ImGui.SetNextWindowSize(wins);
            var dsid = ImGui.GetID($"DockSpace_{nameof(AcfaEditorScreen)}");
            ImGui.DockSpace(dsid, Vector2.Zero);

            DesignView.Display();
            ExportPopup.Display();
            ColorPopup.Display();
        }

        #endregion

        #region IDisposable

        protected virtual void Dispose(bool disposing)
        {
            if (!disposedValue)
            {
                if (disposing)
                {
                    DesignView.Dispose();
                }

                disposedValue = true;
            }
        }

        public void Dispose()
        {
            // Do not change this code. Put cleanup code in 'Dispose(bool disposing)' method
            Dispose(disposing: true);
            GC.SuppressFinalize(this);
        }

        #endregion
    }
}
