using AcQuickDesign.Editors.AcfaEditor.Popups;
using AcQuickDesign.Editors.AcfaEditor.Utilities;
using AcQuickDesign.Editors.Framework;
using AcQuickDesign.Fonts;
using AcQuickDesign.Graphics;
using AcQuickDesign.Interface;
using AcQuickDesign.Logging;
using AcQuickDesign.Resources;
using AcSaveFormats.ArmoredCoreForAnswer;
using AcSaveFormats.ArmoredCoreForAnswer.Designs;
using ImGuiNET;
using SoulsFormats;
using System;
using System.IO;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Text;

namespace AcQuickDesign.Editors.AcfaEditor.Views
{
    public class DesignView : IDisposable
    {
        private readonly ResourceHandler ResourceHandler;
        private readonly AcColorSetPopup ColorPopup;

        private Design Data;
        private PartNameMapSelector? PartNames;
        private TextureHandle ThumbnailCache;
        private bool disposedValue;

        public DesignView(ResourceHandler resourceHandler, AcColorSetPopup colorPopup)
        {
            ResourceHandler = resourceHandler;
            ColorPopup = colorPopup;
            Data = new Design()
            {
                IsUtf16 = AppConfig.Current.IsUtf16,
                IsXbox360 = AppConfig.Current.IsXbox360,
                Thumbnail = GetDefaultThumbnail()
            };

            ThumbnailCache = ResourceHandler.LoadDDS(Data.Thumbnail.GetDdsBytes());
        }

        public void Display()
        {
            EditorDecorator.SetupWindow();
            if (ImGui.Begin("Design"))
            {
                DisplayDesignStub("CurrentDesign", Data, ThumbnailCache, ResourceHandler.GetDefaultThumbnail(), ColorPopup, out bool thumbnailUpdate);
                if (thumbnailUpdate)
                {
                    ReloadThumbnail();
                }

                ImGui.SeparatorText("Parts");
                DisplayDesignParts(Data, PartNames);

                ImGui.SeparatorText("Tuning");
                DisplayDesignTuning(Data);
            }

            ImGui.End();
        }

        #region Inner Gui

        internal static void DisplayDesignStub(string id, Design data, TextureHandle thumbnail, TextureHandle defaultThumbnail, AcColorSetPopup colorPopup, out bool thumbnailUpdate)
        {
            thumbnailUpdate = false;

            // The game shows a background for images with alpha
            // Draw that first, then draw the thumbnail over it
            var pos = ImGui.GetCursorScreenPos();
            ImGui.Image(defaultThumbnail.GetHandle(), defaultThumbnail.Size);
            ImGuiEx.DrawOver(thumbnail.GetHandle(), pos, defaultThumbnail.Size);
            ImGui.PushID(id);
            if (ImGui.BeginPopupContextItem("ThumbnailContextMenu"))
            {
                ThumbnailContextMenu(data, out thumbnailUpdate);
                ImGui.EndPopup();
            }
            ImGui.PopID();

            ImGui.SameLine();

            ImGui.BeginGroup();
            if (ImGui.BeginTable("##DesignTable", 2, ImGuiTableFlags.Resizable | ImGuiTableFlags.ScrollY | ImGuiTableFlags.BordersOuter, new Vector2(0, 128)))
            {
                ImGui.TableSetupColumn("", ImGuiTableColumnFlags.WidthStretch);
                ImGui.TableSetupColumn("", ImGuiTableColumnFlags.WidthStretch, 2.0f); // Default twice larger

                ShowProperties(data, colorPopup);
                ImGui.EndTable();
            }
            ImGui.EndGroup();
        }

        private static void DisplayDesignParts(Design data, PartNameMapSelector? partNames)
        {
            ImGui.BeginGroup();
            if (ImGui.BeginTable("##DesignPartsTable", 2, ImGuiTableFlags.Resizable | ImGuiTableFlags.ScrollY | ImGuiTableFlags.BordersOuter, new Vector2(0, 128)))
            {
                ImGui.TableSetupColumn("", ImGuiTableColumnFlags.WidthStretch);
                ImGui.TableSetupColumn("", ImGuiTableColumnFlags.WidthStretch, 2.0f); // Default twice larger

                ShowPartProperties(data, partNames);
                ImGui.EndTable();
            }
            ImGui.EndGroup();
        }

        private static void DisplayDesignTuning(Design data)
        {
            ImGui.BeginGroup();

            int consumption = 0;
            int remaining = 0;
            CalculateFrs(data.Tuning, ref consumption, ref remaining);
            ImGui.Text($"Frs: {remaining} / {442}");

            if (ImGui.BeginTable("##DesignTuningTable", 2, ImGuiTableFlags.Resizable | ImGuiTableFlags.ScrollY | ImGuiTableFlags.BordersOuter, new Vector2(0, 128)))
            {
                ImGui.TableSetupColumn("", ImGuiTableColumnFlags.WidthStretch);
                ImGui.TableSetupColumn("", ImGuiTableColumnFlags.WidthStretch, 2.0f); // Default twice larger

                ShowTuningProperties(data);
                ImGui.EndTable();
            }
            ImGui.EndGroup();
        }

        private static void ShowProperties(Design data, AcColorSetPopup colorPopup)
        {
            // Variables
            string designName = data.DesignName;
            string designerName = data.DesignerName;
            DateTime creationTimeStamp = data.CreationTimeStamp;
            string creationTimeStampStr = creationTimeStamp.ToString();
            bool protect = data.Protect;
            byte category = data.Category;

            // Name Column
            ImGui.TableNextColumn();
            ImGui.AlignTextToFramePadding();
            ImGuiEx.RightAlignedColumnText("Design Name");
            ImGuiEx.ShowHoverTooltip("The design name.");

            ImGui.AlignTextToFramePadding();
            ImGuiEx.RightAlignedColumnText("Designer Name");
            ImGuiEx.ShowHoverTooltip("The designer name.");

            ImGui.AlignTextToFramePadding();
            ImGuiEx.RightAlignedColumnText("Creation Time");
            ImGuiEx.ShowHoverTooltip("The date and time this design was created.");

            ImGui.AlignTextToFramePadding();
            ImGuiEx.RightAlignedColumnText("Category");
            ImGuiEx.ShowHoverTooltip("The category this design is under in the designs menu.");

            ImGui.AlignTextToFramePadding();
            ImGuiEx.RightAlignedColumnText("Colors");
            ImGuiEx.ShowHoverTooltip("The AcColorSet for this design.");

            // Value Column
            ImGui.TableNextColumn();

            var colWidth = ImGui.GetColumnWidth();
            ImGui.AlignTextToFramePadding();
            ImGui.SetNextItemWidth(colWidth);
            if (ImGui.InputText("##DesignName", ref designName, 48))
            {
                if (data.DesignName != designName)
                {
                    data.DesignName = designName;
                }
            }

            ImGui.AlignTextToFramePadding();
            ImGui.SetNextItemWidth(colWidth);
            if (ImGui.InputText("##DesignerName", ref designerName, 48))
            {
                if (data.DesignerName != designerName)
                {
                    data.DesignerName = designerName;
                }
            }

            ImGui.AlignTextToFramePadding();
            if (ImGui.InputText("##CreationTimeStamp", ref creationTimeStampStr, 255))
            {
                if (DateTime.TryParse(creationTimeStampStr, out DateTime result))
                {
                    if (data.CreationTimeStamp != result)
                    {
                        data.CreationTimeStamp = result;
                    }
                }
            }

            ImGui.SameLine();
            if (ImGui.Button("Now"))
                data.CreationTimeStamp = DateTime.Now;
            ImGuiEx.ShowHoverTooltip("Set the creation timestamp to the current time.");

            ImGui.AlignTextToFramePadding();
            if (ImGuiEx.InputNumeric("##Category", ref category))
            {
                category = Math.Clamp(category, byte.MinValue, (byte)sbyte.MaxValue);
                if (data.Category != category)
                {
                    data.Category = category;
                }
            }
            ImGui.SameLine();
            ImGuiEx.PushStyleHideButtonBg();
            if (ImGui.Button(protect ? EditorFont.LockedIcon : EditorFont.UnlockedIcon, new Vector2(20, 18)))
            {
                protect = !protect;
                if (data.Protect != protect)
                {
                    data.Protect = protect;
                }
            }
            ImGuiEx.PopStyleHideButtonBg();
            ImGuiEx.ShowHoverTooltip("Lock this design to prevent editing (Depreciated).");

            ImGui.AlignTextToFramePadding();
            if (ImGui.Button("Edit"))
            {
                colorPopup.Load(data.Colors);
                colorPopup.OpenPopup = true;
            }
        }

        private static void ShowPartProperties(Design data, PartNameMapSelector? partNames)
        {
            void ShowPart(string label, AcParts4.PartComponent.PartCategory category, ref ushort id)
            {
                if (partNames == null)
                {
                    // If we have nothing, just let the user type
                    ImGuiEx.InputUInt16(label, ref id);
                    id = Math.Clamp(id, (ushort)0, (ushort)8999); // Only accept non-debug parts
                    return;
                }

                var ids = partNames.GetPartIdsByCategory(category);
                if (ids.Length < 1)
                {
                    // If we have nothing, just let the user type
                    ImGuiEx.InputUInt16(label, ref id);
                    id = Math.Clamp(id, (ushort)0, (ushort)8999); // Only accept non-debug parts
                    return;
                }

                // If we have something then show a combobox
                var names = partNames.GetPartNamesByCategory(category);
                string imguiNames = PartNameMapSelector.GetNamesForImGui(names);
                int index = ids.IndexOf(id);
                if (ImGui.Combo($"##{label}", ref index, imguiNames))
                {
                    bool invalid = index < 0 || index >= ids.Length;
                    if (!invalid)
                    {
                        if (ids[index] < 9000) // Only accept non-debug parts
                        {
                            id = ids[index];
                        }
                    }
                }
            }

            // Name Column
            ImGui.TableNextColumn();
            ImGui.AlignTextToFramePadding();
            ImGuiEx.RightAlignedColumnText("Head");
            ImGuiEx.ShowHoverTooltip("The Head part.");

            ImGui.AlignTextToFramePadding();
            ImGuiEx.RightAlignedColumnText("Core");
            ImGuiEx.ShowHoverTooltip("The Core part.");

            ImGui.AlignTextToFramePadding();
            ImGuiEx.RightAlignedColumnText("Arms");
            ImGuiEx.ShowHoverTooltip("The Arms part.");

            ImGui.AlignTextToFramePadding();
            ImGuiEx.RightAlignedColumnText("Legs");
            ImGuiEx.ShowHoverTooltip("The Legs part.");

            ImGui.AlignTextToFramePadding();
            ImGuiEx.RightAlignedColumnText("Fcs");
            ImGuiEx.ShowHoverTooltip("The Fcs part.");

            ImGui.AlignTextToFramePadding();
            ImGuiEx.RightAlignedColumnText("Generator");
            ImGuiEx.ShowHoverTooltip("The Generator part.");

            ImGui.AlignTextToFramePadding();
            ImGuiEx.RightAlignedColumnText("MainBooster");
            ImGuiEx.ShowHoverTooltip("The MainBooster part.");

            ImGui.AlignTextToFramePadding();
            ImGuiEx.RightAlignedColumnText("BackBooster");
            ImGuiEx.ShowHoverTooltip("The BackBooster part.");

            ImGui.AlignTextToFramePadding();
            ImGuiEx.RightAlignedColumnText("SideBooster");
            ImGuiEx.ShowHoverTooltip("The SideBooster part.");

            ImGui.AlignTextToFramePadding();
            ImGuiEx.RightAlignedColumnText("OveredBooster");
            ImGuiEx.ShowHoverTooltip("The OveredBooster part.");

            ImGui.AlignTextToFramePadding();
            ImGuiEx.RightAlignedColumnText("LeftArmUnit");
            ImGuiEx.ShowHoverTooltip("The LeftArmUnit part.");

            ImGui.AlignTextToFramePadding();
            ImGuiEx.RightAlignedColumnText("LeftArmUnit");
            ImGuiEx.ShowHoverTooltip("The LeftArmUnit part.");

            ImGui.AlignTextToFramePadding();
            ImGuiEx.RightAlignedColumnText("RightBackUnit");
            ImGuiEx.ShowHoverTooltip("The RightBackUnit part.");

            ImGui.AlignTextToFramePadding();
            ImGuiEx.RightAlignedColumnText("LeftBackUnit");
            ImGuiEx.ShowHoverTooltip("The LeftBackUnit part.");

            ImGui.AlignTextToFramePadding();
            ImGuiEx.RightAlignedColumnText("ShoulderUnit");
            ImGuiEx.ShowHoverTooltip("The ShoulderUnit part.");

            ImGui.AlignTextToFramePadding();
            ImGuiEx.RightAlignedColumnText("StabilizerHeadTop");
            ImGuiEx.ShowHoverTooltip("The StabilizerHeadTop part.");

            ImGui.AlignTextToFramePadding();
            ImGuiEx.RightAlignedColumnText("StabilizerHeadRight");
            ImGuiEx.ShowHoverTooltip("The StabilizerHeadRight part.");

            ImGui.AlignTextToFramePadding();
            ImGuiEx.RightAlignedColumnText("StabilizerHeadLeft");
            ImGuiEx.ShowHoverTooltip("The StabilizerHeadLeft part.");

            ImGui.AlignTextToFramePadding();
            ImGuiEx.RightAlignedColumnText("StabilizerCoreUpperRight");
            ImGuiEx.ShowHoverTooltip("The StabilizerCoreUpperRight part.");

            ImGui.AlignTextToFramePadding();
            ImGuiEx.RightAlignedColumnText("StabilizerCoreUpperLeft");
            ImGuiEx.ShowHoverTooltip("The StabilizerCoreUpperLeft part.");

            ImGui.AlignTextToFramePadding();
            ImGuiEx.RightAlignedColumnText("StabilizerCoreLowerRight");
            ImGuiEx.ShowHoverTooltip("The StabilizerCoreLowerRight part.");

            ImGui.AlignTextToFramePadding();
            ImGuiEx.RightAlignedColumnText("StabilizerCoreLowerLeft");
            ImGuiEx.ShowHoverTooltip("The StabilizerCoreLowerLeft part.");

            ImGui.AlignTextToFramePadding();
            ImGuiEx.RightAlignedColumnText("StabilizerArmRight");
            ImGuiEx.ShowHoverTooltip("The StabilizerArmRight part.");

            ImGui.AlignTextToFramePadding();
            ImGuiEx.RightAlignedColumnText("StabilizerArmLeft");
            ImGuiEx.ShowHoverTooltip("The StabilizerArmLeft part.");

            ImGui.AlignTextToFramePadding();
            ImGuiEx.RightAlignedColumnText("StabilizerLegsBack");
            ImGuiEx.ShowHoverTooltip("The StabilizerLegsBack part.");

            ImGui.AlignTextToFramePadding();
            ImGuiEx.RightAlignedColumnText("StabilizerLegsUpperRight");
            ImGuiEx.ShowHoverTooltip("The StabilizerLegsUpperRight part.");

            ImGui.AlignTextToFramePadding();
            ImGuiEx.RightAlignedColumnText("StabilizerLegsUpperLeft");
            ImGuiEx.ShowHoverTooltip("The StabilizerLegsUpperLeft part.");

            ImGui.AlignTextToFramePadding();
            ImGuiEx.RightAlignedColumnText("StabilizerLegsUpperRightBack");
            ImGuiEx.ShowHoverTooltip("The StabilizerLegsUpperRightBack part.");

            ImGui.AlignTextToFramePadding();
            ImGuiEx.RightAlignedColumnText("StabilizerLegsUpperLeftBack");
            ImGuiEx.ShowHoverTooltip("The StabilizerLegsUpperLeftBack part.");

            ImGui.AlignTextToFramePadding();
            ImGuiEx.RightAlignedColumnText("StabilizerLegsMiddleRight");
            ImGuiEx.ShowHoverTooltip("The StabilizerLegsMiddleRight part.");

            ImGui.AlignTextToFramePadding();
            ImGuiEx.RightAlignedColumnText("StabilizerLegsMiddleLeft");
            ImGuiEx.ShowHoverTooltip("The StabilizerLegsMiddleLeft part.");

            ImGui.AlignTextToFramePadding();
            ImGuiEx.RightAlignedColumnText("StabilizerLegsMiddleRightBack");
            ImGuiEx.ShowHoverTooltip("The StabilizerLegsMiddleRightBack part.");

            ImGui.AlignTextToFramePadding();
            ImGuiEx.RightAlignedColumnText("StabilizerLegsMiddleLeftBack");
            ImGuiEx.ShowHoverTooltip("The StabilizerLegsMiddleLeftBack part.");

            ImGui.AlignTextToFramePadding();
            ImGuiEx.RightAlignedColumnText("StabilizerLegsLowerRight");
            ImGuiEx.ShowHoverTooltip("The StabilizerLegsLowerRight part.");

            ImGui.AlignTextToFramePadding();
            ImGuiEx.RightAlignedColumnText("StabilizerLegsLowerLeft");
            ImGuiEx.ShowHoverTooltip("The StabilizerLegsLowerLeft part.");

            ImGui.AlignTextToFramePadding();
            ImGuiEx.RightAlignedColumnText("StabilizerLegsLowerRightBack");
            ImGuiEx.ShowHoverTooltip("The StabilizerLegsLowerRightBack part.");

            ImGui.AlignTextToFramePadding();
            ImGuiEx.RightAlignedColumnText("StabilizerLegsLowerLeftBack");
            ImGuiEx.ShowHoverTooltip("The StabilizerLegsLowerLeftBack part.");


            // Value Column
            ImGui.TableNextColumn();

            var colWidth = ImGui.GetColumnWidth();
            ImGui.AlignTextToFramePadding();
            ImGui.SetNextItemWidth(colWidth);
            ushort partId = data.Parts.Head;
            ShowPart("Head", AcParts4.PartComponent.PartCategory.Head, ref partId);
            data.Parts.Head = partId;

            ImGui.AlignTextToFramePadding();
            ImGui.SetNextItemWidth(colWidth);
            partId = data.Parts.Core;
            ShowPart("Core", AcParts4.PartComponent.PartCategory.Core, ref partId);
            data.Parts.Core = partId;

            ImGui.AlignTextToFramePadding();
            ImGui.SetNextItemWidth(colWidth);
            partId = data.Parts.Arms;
            ShowPart("Arms", AcParts4.PartComponent.PartCategory.Arms, ref partId);
            data.Parts.Arms = partId;

            ImGui.AlignTextToFramePadding();
            ImGui.SetNextItemWidth(colWidth);
            partId = data.Parts.Legs;
            ShowPart("Legs", AcParts4.PartComponent.PartCategory.Legs, ref partId);
            data.Parts.Legs = partId;

            ImGui.AlignTextToFramePadding();
            ImGui.SetNextItemWidth(colWidth);
            partId = data.Parts.Fcs;
            ShowPart("Fcs", AcParts4.PartComponent.PartCategory.FCS, ref partId);
            data.Parts.Fcs = partId;

            ImGui.AlignTextToFramePadding();
            ImGui.SetNextItemWidth(colWidth);
            partId = data.Parts.Generator;
            ShowPart("Generator", AcParts4.PartComponent.PartCategory.Generator, ref partId);
            data.Parts.Generator = partId;

            ImGui.AlignTextToFramePadding();
            ImGui.SetNextItemWidth(colWidth);
            partId = data.Parts.MainBooster;
            ShowPart("MainBooster", AcParts4.PartComponent.PartCategory.MainBooster, ref partId);
            data.Parts.MainBooster = partId;

            ImGui.AlignTextToFramePadding();
            ImGui.SetNextItemWidth(colWidth);
            partId = data.Parts.BackBooster;
            ShowPart("BackBooster", AcParts4.PartComponent.PartCategory.BackBooster, ref partId);
            data.Parts.BackBooster = partId;

            ImGui.AlignTextToFramePadding();
            ImGui.SetNextItemWidth(colWidth);
            partId = data.Parts.SideBooster;
            ShowPart("SideBooster", AcParts4.PartComponent.PartCategory.SideBooster, ref partId);
            data.Parts.SideBooster = partId;

            ImGui.AlignTextToFramePadding();
            ImGui.SetNextItemWidth(colWidth);
            partId = data.Parts.OveredBooster;
            ShowPart("OveredBooster", AcParts4.PartComponent.PartCategory.OveredBooster, ref partId);
            data.Parts.OveredBooster = partId;

            ImGui.AlignTextToFramePadding();
            ImGui.SetNextItemWidth(colWidth);
            partId = data.Parts.LeftArmUnit;
            ShowPart("RightArmUnit", AcParts4.PartComponent.PartCategory.ArmUnit, ref partId);
            data.Parts.LeftArmUnit = partId;

            ImGui.AlignTextToFramePadding();
            ImGui.SetNextItemWidth(colWidth);
            partId = data.Parts.LeftArmUnit;
            ShowPart("LeftArmUnit", AcParts4.PartComponent.PartCategory.ArmUnit, ref partId);
            data.Parts.LeftArmUnit = partId;

            ImGui.AlignTextToFramePadding();
            ImGui.SetNextItemWidth(colWidth);
            partId = data.Parts.RightBackUnit;
            ShowPart("RightBackUnit", AcParts4.PartComponent.PartCategory.BackUnit, ref partId);
            data.Parts.RightBackUnit = partId;

            ImGui.AlignTextToFramePadding();
            ImGui.SetNextItemWidth(colWidth);
            partId = data.Parts.LeftBackUnit;
            ShowPart("LeftBackUnit", AcParts4.PartComponent.PartCategory.BackUnit, ref partId);
            data.Parts.LeftBackUnit = partId;

            ImGui.AlignTextToFramePadding();
            ImGui.SetNextItemWidth(colWidth);
            partId = data.Parts.ShoulderUnit;
            ShowPart("ShoulderUnit", AcParts4.PartComponent.PartCategory.ShoulderUnit, ref partId);
            data.Parts.ShoulderUnit = partId;

            ImGui.AlignTextToFramePadding();
            ImGui.SetNextItemWidth(colWidth);
            partId = data.Parts.StabilizerHeadTop;
            ShowPart("StabilizerHeadTop", AcParts4.PartComponent.PartCategory.HeadTopStabilizer, ref partId);
            data.Parts.StabilizerHeadTop = partId;

            ImGui.AlignTextToFramePadding();
            ImGui.SetNextItemWidth(colWidth);
            partId = data.Parts.StabilizerHeadRight;
            ShowPart("StabilizerHeadRight", AcParts4.PartComponent.PartCategory.HeadSideStabilizer, ref partId);
            data.Parts.StabilizerHeadRight = partId;

            ImGui.AlignTextToFramePadding();
            ImGui.SetNextItemWidth(colWidth);
            partId = data.Parts.StabilizerHeadLeft;
            ShowPart("StabilizerHeadLeft", AcParts4.PartComponent.PartCategory.HeadSideStabilizer, ref partId);
            data.Parts.StabilizerHeadLeft = partId;

            ImGui.AlignTextToFramePadding();
            ImGui.SetNextItemWidth(colWidth);
            partId = data.Parts.StabilizerCoreUpperRight;
            ShowPart("StabilizerCoreUpperRight", AcParts4.PartComponent.PartCategory.CoreUpperSideStabilizer, ref partId);
            data.Parts.StabilizerCoreUpperRight = partId;

            ImGui.AlignTextToFramePadding();
            ImGui.SetNextItemWidth(colWidth);
            partId = data.Parts.StabilizerCoreUpperLeft;
            ShowPart("StabilizerCoreUpperLeft", AcParts4.PartComponent.PartCategory.CoreUpperSideStabilizer, ref partId);
            data.Parts.StabilizerCoreUpperLeft = partId;

            ImGui.AlignTextToFramePadding();
            ImGui.SetNextItemWidth(colWidth);
            partId = data.Parts.StabilizerCoreLowerRight;
            ShowPart("StabilizerCoreLowerRight", AcParts4.PartComponent.PartCategory.CoreLowerSideStabilizer, ref partId);
            data.Parts.StabilizerCoreLowerRight = partId;

            ImGui.AlignTextToFramePadding();
            ImGui.SetNextItemWidth(colWidth);
            partId = data.Parts.StabilizerCoreLowerLeft;
            ShowPart("StabilizerCoreLowerLeft", AcParts4.PartComponent.PartCategory.CoreLowerSideStabilizer, ref partId);
            data.Parts.StabilizerCoreLowerLeft = partId;

            ImGui.AlignTextToFramePadding();
            ImGui.SetNextItemWidth(colWidth);
            partId = data.Parts.StabilizerArmRight;
            ShowPart("StabilizerArmRight", AcParts4.PartComponent.PartCategory.ArmStabilizer, ref partId);
            data.Parts.StabilizerArmRight = partId;

            ImGui.AlignTextToFramePadding();
            ImGui.SetNextItemWidth(colWidth);
            partId = data.Parts.StabilizerArmLeft;
            ShowPart("StabilizerArmLeft", AcParts4.PartComponent.PartCategory.ArmStabilizer, ref partId);
            data.Parts.StabilizerArmLeft = partId;

            ImGui.AlignTextToFramePadding();
            ImGui.SetNextItemWidth(colWidth);
            partId = data.Parts.StabilizerLegsBack;
            ShowPart("StabilizerLegsBack", AcParts4.PartComponent.PartCategory.LegBackStabilizer, ref partId);
            data.Parts.StabilizerLegsBack = partId;

            ImGui.AlignTextToFramePadding();
            ImGui.SetNextItemWidth(colWidth);
            partId = data.Parts.StabilizerLegsUpperRight;
            ShowPart("StabilizerLegsUpperRight", AcParts4.PartComponent.PartCategory.LegUpperStabilizer, ref partId);
            data.Parts.StabilizerLegsUpperRight = partId;

            ImGui.AlignTextToFramePadding();
            ImGui.SetNextItemWidth(colWidth);
            partId = data.Parts.StabilizerLegsUpperLeft;
            ShowPart("StabilizerLegsUpperLeft", AcParts4.PartComponent.PartCategory.LegUpperStabilizer, ref partId);
            data.Parts.StabilizerLegsUpperLeft = partId;

            ImGui.AlignTextToFramePadding();
            ImGui.SetNextItemWidth(colWidth);
            partId = data.Parts.StabilizerLegsUpperRightBack;
            ShowPart("StabilizerLegsUpperRightBack", AcParts4.PartComponent.PartCategory.LegUpperStabilizer, ref partId);
            data.Parts.StabilizerLegsUpperRightBack = partId;

            ImGui.AlignTextToFramePadding();
            ImGui.SetNextItemWidth(colWidth);
            partId = data.Parts.StabilizerLegsUpperLeftBack;
            ShowPart("StabilizerLegsUpperLeftBack", AcParts4.PartComponent.PartCategory.LegUpperStabilizer, ref partId);
            data.Parts.StabilizerLegsUpperLeftBack = partId;

            ImGui.AlignTextToFramePadding();
            ImGui.SetNextItemWidth(colWidth);
            partId = data.Parts.StabilizerLegsMiddleRight;
            ShowPart("StabilizerLegsMiddleRight", AcParts4.PartComponent.PartCategory.LegMiddleStabilizer, ref partId);
            data.Parts.StabilizerLegsMiddleRight = partId;

            ImGui.AlignTextToFramePadding();
            ImGui.SetNextItemWidth(colWidth);
            partId = data.Parts.StabilizerLegsMiddleLeft;
            ShowPart("StabilizerLegsMiddleLeft", AcParts4.PartComponent.PartCategory.LegMiddleStabilizer, ref partId);
            data.Parts.StabilizerLegsMiddleLeft = partId;

            ImGui.AlignTextToFramePadding();
            ImGui.SetNextItemWidth(colWidth);
            partId = data.Parts.StabilizerLegsMiddleRightBack;
            ShowPart("StabilizerLegsMiddleRightBack", AcParts4.PartComponent.PartCategory.LegMiddleStabilizer, ref partId);
            data.Parts.StabilizerLegsMiddleRightBack = partId;

            ImGui.AlignTextToFramePadding();
            ImGui.SetNextItemWidth(colWidth);
            partId = data.Parts.StabilizerLegsMiddleLeftBack;
            ShowPart("StabilizerLegsMiddleLeftBack", AcParts4.PartComponent.PartCategory.LegMiddleStabilizer, ref partId);
            data.Parts.StabilizerLegsMiddleLeftBack = partId;

            ImGui.AlignTextToFramePadding();
            ImGui.SetNextItemWidth(colWidth);
            partId = data.Parts.StabilizerLegsLowerRight;
            ShowPart("StabilizerLegsLowerRight", AcParts4.PartComponent.PartCategory.LegLowerStabilizer, ref partId);
            data.Parts.StabilizerLegsLowerRight = partId;

            ImGui.AlignTextToFramePadding();
            ImGui.SetNextItemWidth(colWidth);
            partId = data.Parts.StabilizerLegsLowerLeft;
            ShowPart("StabilizerLegsLowerLeft", AcParts4.PartComponent.PartCategory.LegLowerStabilizer, ref partId);
            data.Parts.StabilizerLegsLowerLeft = partId;

            ImGui.AlignTextToFramePadding();
            ImGui.SetNextItemWidth(colWidth);
            partId = data.Parts.StabilizerLegsLowerRightBack;
            ShowPart("StabilizerLegsLowerRightBack", AcParts4.PartComponent.PartCategory.LegLowerStabilizer, ref partId);
            data.Parts.StabilizerLegsLowerRightBack = partId;

            ImGui.AlignTextToFramePadding();
            ImGui.SetNextItemWidth(colWidth);
            partId = data.Parts.StabilizerLegsLowerLeftBack;
            ShowPart("StabilizerLegsLowerLeftBack", AcParts4.PartComponent.PartCategory.LegLowerStabilizer, ref partId);
            data.Parts.StabilizerLegsLowerLeftBack = partId;
        }

        private static void ShowTuningProperties(Design data)
        {
            // Variables
            int consumption = 0;
            int remaining = 0;
            CalculateFrs(data.Tuning, ref consumption, ref remaining);

            // Name column
            ImGui.TableNextColumn();
            ImGui.AlignTextToFramePadding();
            ImGuiEx.RightAlignedColumnText("EnOutput");
            ImGuiEx.ShowHoverTooltip("EnOutput tuning.");

            ImGui.AlignTextToFramePadding();
            ImGuiEx.RightAlignedColumnText("EnCapacity");
            ImGuiEx.ShowHoverTooltip("EnCapacity tuning.");

            ImGui.AlignTextToFramePadding();
            ImGuiEx.RightAlignedColumnText("KpOutput");
            ImGuiEx.ShowHoverTooltip("KpOutput tuning.");

            ImGui.AlignTextToFramePadding();
            ImGuiEx.RightAlignedColumnText("Load");
            ImGuiEx.ShowHoverTooltip("Load tuning.");

            ImGui.AlignTextToFramePadding();
            ImGuiEx.RightAlignedColumnText("EnWeaponSkill");
            ImGuiEx.ShowHoverTooltip("EnWeaponSkill tuning.");

            ImGui.AlignTextToFramePadding();
            ImGuiEx.RightAlignedColumnText("Maneuverability");
            ImGuiEx.ShowHoverTooltip("Maneuverability tuning.");

            ImGui.AlignTextToFramePadding();
            ImGuiEx.RightAlignedColumnText("FiringStability");
            ImGuiEx.ShowHoverTooltip("FiringStability tuning.");

            ImGui.AlignTextToFramePadding();
            ImGuiEx.RightAlignedColumnText("AimPrecision");
            ImGuiEx.ShowHoverTooltip("AimPrecision tuning.");

            ImGui.AlignTextToFramePadding();
            ImGuiEx.RightAlignedColumnText("LockSpeed");
            ImGuiEx.ShowHoverTooltip("LockSpeed tuning.");

            ImGui.AlignTextToFramePadding();
            ImGuiEx.RightAlignedColumnText("MissileLockSpeed");
            ImGuiEx.ShowHoverTooltip("MissileLockSpeed tuning.");

            ImGui.AlignTextToFramePadding();
            ImGuiEx.RightAlignedColumnText("RadarRefreshRate");
            ImGuiEx.ShowHoverTooltip("RadarRefreshRate tuning.");

            ImGui.AlignTextToFramePadding();
            ImGuiEx.RightAlignedColumnText("EcmResistance");
            ImGuiEx.ShowHoverTooltip("EcmResistance tuning.");

            ImGui.AlignTextToFramePadding();
            ImGuiEx.RightAlignedColumnText("RectificationHead");
            ImGuiEx.ShowHoverTooltip("RectificationHead tuning.");

            ImGui.AlignTextToFramePadding();
            ImGuiEx.RightAlignedColumnText("RectificationCore");
            ImGuiEx.ShowHoverTooltip("RectificationCore tuning.");

            ImGui.AlignTextToFramePadding();
            ImGuiEx.RightAlignedColumnText("RectificationArm");
            ImGuiEx.ShowHoverTooltip("RectificationArm tuning.");

            ImGui.AlignTextToFramePadding();
            ImGuiEx.RightAlignedColumnText("RectificationLeg");
            ImGuiEx.ShowHoverTooltip("RectificationLeg tuning.");

            ImGui.AlignTextToFramePadding();
            ImGuiEx.RightAlignedColumnText("HorizontalThrustMain");
            ImGuiEx.ShowHoverTooltip("HorizontalThrustMain tuning.");

            ImGui.AlignTextToFramePadding();
            ImGuiEx.RightAlignedColumnText("VerticalThrust");
            ImGuiEx.ShowHoverTooltip("VerticalThrust tuning.");

            ImGui.AlignTextToFramePadding();
            ImGuiEx.RightAlignedColumnText("HorizontalThrustSide");
            ImGuiEx.ShowHoverTooltip("HorizontalThrustSide tuning.");

            ImGui.AlignTextToFramePadding();
            ImGuiEx.RightAlignedColumnText("HorizontalThrustBack");
            ImGuiEx.ShowHoverTooltip("HorizontalThrustBack tuning.");

            ImGui.AlignTextToFramePadding();
            ImGuiEx.RightAlignedColumnText("QuickBoostMain");
            ImGuiEx.ShowHoverTooltip("QuickBoostMain tuning.");

            ImGui.AlignTextToFramePadding();
            ImGuiEx.RightAlignedColumnText("QuickBoostSide");
            ImGuiEx.ShowHoverTooltip("QuickBoostSide tuning.");

            ImGui.AlignTextToFramePadding();
            ImGuiEx.RightAlignedColumnText("QuickBoostBack");
            ImGuiEx.ShowHoverTooltip("QuickBoostBack tuning.");

            ImGui.AlignTextToFramePadding();
            ImGuiEx.RightAlignedColumnText("OveredBoostThrust");
            ImGuiEx.ShowHoverTooltip("OveredBoostThrust tuning.");

            ImGui.AlignTextToFramePadding();
            ImGuiEx.RightAlignedColumnText("TurningAbility");
            ImGuiEx.ShowHoverTooltip("TurningAbility tuning.");

            ImGui.AlignTextToFramePadding();
            ImGuiEx.RightAlignedColumnText("StabilityHead");
            ImGuiEx.ShowHoverTooltip("StabilityHead tuning.");

            ImGui.AlignTextToFramePadding();
            ImGuiEx.RightAlignedColumnText("StabilityCore");
            ImGuiEx.ShowHoverTooltip("StabilityCore tuning.");

            ImGui.AlignTextToFramePadding();
            ImGuiEx.RightAlignedColumnText("StabilityLegs");
            ImGuiEx.ShowHoverTooltip("StabilityLegs tuning.");

            // Value column
            ImGui.TableNextColumn();

            var colWidth = ImGui.GetColumnWidth();
            ImGui.AlignTextToFramePadding();
            ImGui.SetNextItemWidth(colWidth);
            byte tune = data.Tuning.EnOutput;
            if (ImGuiEx.InputByte("##EnOutput", ref tune) && remaining > 0)
            {
                tune = Math.Clamp(tune, (byte)0, (byte)Math.Min(remaining, 50));
                data.Tuning.EnOutput = tune;
                CalculateFrs(data.Tuning, ref consumption, ref remaining);
            }

            ImGui.AlignTextToFramePadding();
            ImGui.SetNextItemWidth(colWidth);
            tune = data.Tuning.EnCapacity;
            if (ImGuiEx.InputByte("##EnCapacity", ref tune) && remaining > 0)
            {
                tune = Math.Clamp(tune, (byte)0, (byte)Math.Min(remaining, 50));
                data.Tuning.EnCapacity = tune;
                CalculateFrs(data.Tuning, ref consumption, ref remaining);
            }

            ImGui.AlignTextToFramePadding();
            ImGui.SetNextItemWidth(colWidth);
            tune = data.Tuning.KpOutput;
            if (ImGuiEx.InputByte("##KpOutput", ref tune) && remaining > 0)
            {
                tune = Math.Clamp(tune, (byte)0, (byte)Math.Min(remaining, 50));
                data.Tuning.KpOutput = tune;
                CalculateFrs(data.Tuning, ref consumption, ref remaining);
            }

            ImGui.AlignTextToFramePadding();
            ImGui.SetNextItemWidth(colWidth);
            tune = data.Tuning.Load;
            if (ImGuiEx.InputByte("##Load", ref tune) && remaining > 0)
            {
                tune = Math.Clamp(tune, (byte)0, (byte)Math.Min(remaining, 50));
                data.Tuning.Load = tune;
                CalculateFrs(data.Tuning, ref consumption, ref remaining);
            }

            ImGui.AlignTextToFramePadding();
            ImGui.SetNextItemWidth(colWidth);
            tune = data.Tuning.EnWeaponSkill;
            if (ImGuiEx.InputByte("##EnWeaponSkill", ref tune) && remaining > 0)
            {
                tune = Math.Clamp(tune, (byte)0, (byte)Math.Min(remaining, 50));
                data.Tuning.EnWeaponSkill = tune;
                CalculateFrs(data.Tuning, ref consumption, ref remaining);
            }

            ImGui.AlignTextToFramePadding();
            ImGui.SetNextItemWidth(colWidth);
            tune = data.Tuning.Maneuverability;
            if (ImGuiEx.InputByte("##Maneuverability", ref tune) && remaining > 0)
            {
                tune = Math.Clamp(tune, (byte)0, (byte)Math.Min(remaining, 50));
                data.Tuning.Maneuverability = tune;
                CalculateFrs(data.Tuning, ref consumption, ref remaining);
            }

            ImGui.AlignTextToFramePadding();
            ImGui.SetNextItemWidth(colWidth);
            tune = data.Tuning.FiringStability;
            if (ImGuiEx.InputByte("##FiringStability", ref tune) && remaining > 0)
            {
                tune = Math.Clamp(tune, (byte)0, (byte)Math.Min(remaining, 50));
                data.Tuning.FiringStability = tune;
                CalculateFrs(data.Tuning, ref consumption, ref remaining);
            }

            ImGui.AlignTextToFramePadding();
            ImGui.SetNextItemWidth(colWidth);
            tune = data.Tuning.AimPrecision;
            if (ImGuiEx.InputByte("##AimPrecision", ref tune) && remaining > 0)
            {
                tune = Math.Clamp(tune, (byte)0, (byte)Math.Min(remaining, 50));
                data.Tuning.AimPrecision = tune;
                CalculateFrs(data.Tuning, ref consumption, ref remaining);
            }

            ImGui.AlignTextToFramePadding();
            ImGui.SetNextItemWidth(colWidth);
            tune = data.Tuning.LockSpeed;
            if (ImGuiEx.InputByte("##LockSpeed", ref tune) && remaining > 0)
            {
                tune = Math.Clamp(tune, (byte)0, (byte)Math.Min(remaining, 50));
                data.Tuning.LockSpeed = tune;
                CalculateFrs(data.Tuning, ref consumption, ref remaining);
            }

            ImGui.AlignTextToFramePadding();
            ImGui.SetNextItemWidth(colWidth);
            tune = data.Tuning.MissileLockSpeed;
            if (ImGuiEx.InputByte("##MissileLockSpeed", ref tune) && remaining > 0)
            {
                tune = Math.Clamp(tune, (byte)0, (byte)Math.Min(remaining, 50));
                data.Tuning.MissileLockSpeed = tune;
                CalculateFrs(data.Tuning, ref consumption, ref remaining);
            }

            ImGui.AlignTextToFramePadding();
            ImGui.SetNextItemWidth(colWidth);
            tune = data.Tuning.RadarRefreshRate;
            if (ImGuiEx.InputByte("##RadarRefreshRate", ref tune) && remaining > 0)
            {
                tune = Math.Clamp(tune, (byte)0, (byte)Math.Min(remaining, 50));
                data.Tuning.RadarRefreshRate = tune;
                CalculateFrs(data.Tuning, ref consumption, ref remaining);
            }

            ImGui.AlignTextToFramePadding();
            ImGui.SetNextItemWidth(colWidth);
            tune = data.Tuning.EcmResistance;
            if (ImGuiEx.InputByte("##EcmResistance", ref tune) && remaining > 0)
            {
                tune = Math.Clamp(tune, (byte)0, (byte)Math.Min(remaining, 50));
                data.Tuning.EcmResistance = tune;
                CalculateFrs(data.Tuning, ref consumption, ref remaining);
            }

            ImGui.AlignTextToFramePadding();
            ImGui.SetNextItemWidth(colWidth);
            tune = data.Tuning.RectificationHead;
            if (ImGuiEx.InputByte("##RectificationHead", ref tune) && remaining > 0)
            {
                tune = Math.Clamp(tune, (byte)0, (byte)Math.Min(remaining, 50));
                data.Tuning.RectificationHead = tune;
                CalculateFrs(data.Tuning, ref consumption, ref remaining);
            }

            ImGui.AlignTextToFramePadding();
            ImGui.SetNextItemWidth(colWidth);
            tune = data.Tuning.RectificationCore;
            if (ImGuiEx.InputByte("##RectificationCore", ref tune) && remaining > 0)
            {
                tune = Math.Clamp(tune, (byte)0, (byte)Math.Min(remaining, 50));
                data.Tuning.RectificationCore = tune;
                CalculateFrs(data.Tuning, ref consumption, ref remaining);
            }

            ImGui.AlignTextToFramePadding();
            ImGui.SetNextItemWidth(colWidth);
            tune = data.Tuning.RectificationArm;
            if (ImGuiEx.InputByte("##RectificationArm", ref tune) && remaining > 0)
            {
                tune = Math.Clamp(tune, (byte)0, (byte)Math.Min(remaining, 50));
                data.Tuning.RectificationArm = tune;
                CalculateFrs(data.Tuning, ref consumption, ref remaining);
            }

            ImGui.AlignTextToFramePadding();
            ImGui.SetNextItemWidth(colWidth);
            tune = data.Tuning.RectificationLeg;
            if (ImGuiEx.InputByte("##RectificationLeg", ref tune) && remaining > 0)
            {
                tune = Math.Clamp(tune, (byte)0, (byte)Math.Min(remaining, 50));
                data.Tuning.RectificationLeg = tune;
                CalculateFrs(data.Tuning, ref consumption, ref remaining);
            }

            ImGui.AlignTextToFramePadding();
            ImGui.SetNextItemWidth(colWidth);
            tune = data.Tuning.HorizontalThrustMain;
            if (ImGuiEx.InputByte("##HorizontalThrustMain", ref tune) && remaining > 0)
            {
                tune = Math.Clamp(tune, (byte)0, (byte)Math.Min(remaining, 50));
                data.Tuning.HorizontalThrustMain = tune;
                CalculateFrs(data.Tuning, ref consumption, ref remaining);
            }

            ImGui.AlignTextToFramePadding();
            ImGui.SetNextItemWidth(colWidth);
            tune = data.Tuning.VerticalThrust;
            if (ImGuiEx.InputByte("##VerticalThrust", ref tune) && remaining > 0)
            {
                tune = Math.Clamp(tune, (byte)0, (byte)Math.Min(remaining, 50));
                data.Tuning.VerticalThrust = tune;
                CalculateFrs(data.Tuning, ref consumption, ref remaining);
            }

            ImGui.AlignTextToFramePadding();
            ImGui.SetNextItemWidth(colWidth);
            tune = data.Tuning.HorizontalThrustSide;
            if (ImGuiEx.InputByte("##HorizontalThrustSide", ref tune) && remaining > 0)
            {
                tune = Math.Clamp(tune, (byte)0, (byte)Math.Min(remaining, 50));
                data.Tuning.HorizontalThrustSide = tune;
                CalculateFrs(data.Tuning, ref consumption, ref remaining);
            }

            ImGui.AlignTextToFramePadding();
            ImGui.SetNextItemWidth(colWidth);
            tune = data.Tuning.HorizontalThrustBack;
            if (ImGuiEx.InputByte("##HorizontalThrustBack", ref tune) && remaining > 0)
            {
                tune = Math.Clamp(tune, (byte)0, (byte)Math.Min(remaining, 50));
                data.Tuning.HorizontalThrustBack = tune;
                CalculateFrs(data.Tuning, ref consumption, ref remaining);
            }

            ImGui.AlignTextToFramePadding();
            ImGui.SetNextItemWidth(colWidth);
            tune = data.Tuning.QuickBoostMain;
            if (ImGuiEx.InputByte("##QuickBoostMain", ref tune) && remaining > 0)
            {
                tune = Math.Clamp(tune, (byte)0, (byte)Math.Min(remaining, 50));
                data.Tuning.QuickBoostMain = tune;
                CalculateFrs(data.Tuning, ref consumption, ref remaining);
            }

            ImGui.AlignTextToFramePadding();
            ImGui.SetNextItemWidth(colWidth);
            tune = data.Tuning.QuickBoostSide;
            if (ImGuiEx.InputByte("##QuickBoostSide", ref tune) && remaining > 0)
            {
                tune = Math.Clamp(tune, (byte)0, (byte)Math.Min(remaining, 50));
                data.Tuning.QuickBoostSide = tune;
                CalculateFrs(data.Tuning, ref consumption, ref remaining);
            }

            ImGui.AlignTextToFramePadding();
            ImGui.SetNextItemWidth(colWidth);
            tune = data.Tuning.QuickBoostBack;
            if (ImGuiEx.InputByte("##QuickBoostBack", ref tune) && remaining > 0)
            {
                tune = Math.Clamp(tune, (byte)0, (byte)Math.Min(remaining, 50));
                data.Tuning.QuickBoostBack = tune;
                CalculateFrs(data.Tuning, ref consumption, ref remaining);
            }

            ImGui.AlignTextToFramePadding();
            ImGui.SetNextItemWidth(colWidth);
            tune = data.Tuning.OveredBoostThrust;
            if (ImGuiEx.InputByte("##OveredBoostThrust", ref tune) && remaining > 0)
            {
                tune = Math.Clamp(tune, (byte)0, (byte)Math.Min(remaining, 50));
                data.Tuning.OveredBoostThrust = tune;
                CalculateFrs(data.Tuning, ref consumption, ref remaining);
            }

            ImGui.AlignTextToFramePadding();
            ImGui.SetNextItemWidth(colWidth);
            tune = data.Tuning.TurningAbility;
            if (ImGuiEx.InputByte("##TurningAbility", ref tune) && remaining > 0)
            {
                tune = Math.Clamp(tune, (byte)0, (byte)Math.Min(remaining, 50));
                data.Tuning.TurningAbility = tune;
                CalculateFrs(data.Tuning, ref consumption, ref remaining);
            }

            ImGui.AlignTextToFramePadding();
            ImGui.SetNextItemWidth(colWidth);
            tune = data.Tuning.StabilityHead;
            if (ImGuiEx.InputByte("##StabilityHead", ref tune) && remaining > 0)
            {
                tune = Math.Clamp(tune, (byte)0, (byte)Math.Min(remaining, 50));
                data.Tuning.StabilityHead = tune;
                CalculateFrs(data.Tuning, ref consumption, ref remaining);
            }

            ImGui.AlignTextToFramePadding();
            ImGui.SetNextItemWidth(colWidth);
            tune = data.Tuning.StabilityCore;
            if (ImGuiEx.InputByte("##StabilityCore", ref tune) && remaining > 0)
            {
                tune = Math.Clamp(tune, (byte)0, (byte)Math.Min(remaining, 50));
                data.Tuning.StabilityCore = tune;
                CalculateFrs(data.Tuning, ref consumption, ref remaining);
            }

            ImGui.AlignTextToFramePadding();
            ImGui.SetNextItemWidth(colWidth);
            tune = data.Tuning.StabilityLegs;
            if (ImGuiEx.InputByte("##StabilityLegs", ref tune) && remaining > 0)
            {
                tune = Math.Clamp(tune, (byte)0, (byte)Math.Min(remaining, 50));
                data.Tuning.StabilityLegs = tune;
                CalculateFrs(data.Tuning, ref consumption, ref remaining);
            }
        }

        private static void ThumbnailContextMenu(Design data, out bool thumbnailUpdate)
        {
            thumbnailUpdate = false;
            if (ImGui.Button("Export"))
            {
                ExportThumbnail(data);
            }

            if (ImGui.Button("Import"))
            {
                ImportThumbnail(data, out thumbnailUpdate);
            }
        }

        private static void CalculateFrs(Design.DesignTuning tuning , ref int consumption, ref int remaining)
        {
            consumption = tuning.EnOutput;
            consumption += tuning.EnCapacity;
            consumption += tuning.KpOutput;
            consumption += tuning.Load;
            consumption += tuning.EnWeaponSkill;
            consumption += tuning.Maneuverability;
            consumption += tuning.FiringStability;
            consumption += tuning.AimPrecision;
            consumption += tuning.LockSpeed;
            consumption += tuning.MissileLockSpeed;
            consumption += tuning.RadarRefreshRate;
            consumption += tuning.EcmResistance;
            consumption += tuning.RectificationHead;
            consumption += tuning.RectificationCore;
            consumption += tuning.RectificationArm;
            consumption += tuning.RectificationLeg;
            consumption += tuning.HorizontalThrustMain;
            consumption += tuning.VerticalThrust;
            consumption += tuning.HorizontalThrustSide;
            consumption += tuning.HorizontalThrustBack;
            consumption += tuning.QuickBoostMain;
            consumption += tuning.QuickBoostSide;
            consumption += tuning.QuickBoostBack;
            consumption += tuning.OveredBoostThrust;
            consumption += tuning.TurningAbility;
            consumption += tuning.StabilityHead;
            consumption += tuning.StabilityCore;
            consumption += tuning.StabilityLegs;
            remaining = 442 - consumption;
        }

        #endregion

        #region IO

        public void Load(string path)
        {
            try
            {
                bool utf16;
                if (AppConfig.Current.AutoDetectEncoding)
                {
                    utf16 = DetectUTF16(path);
                    Log.WriteLine($"Detected design document encoding: {(utf16 ? "UTF16" : "ShiftJIS")}");
                }
                else
                {
                    utf16 = AppConfig.Current.IsUtf16;
                }

                bool xbox360;
                if (AppConfig.Current.AutoDetectPlatform)
                {
                    xbox360 = DetectXbox360(path);
                    Log.WriteLine($"Detected design document platform: {(xbox360 ? "Xbox 360" : "PS3")}");
                }
                else
                {
                    xbox360 = AppConfig.Current.IsXbox360;
                }

                var data = Design.Read(path, utf16, xbox360);
                Load(data);
            }
            catch (Exception ex)
            {
                Log.WriteLine($"Error: Design load failed: {ex.Message}");
            }
        }

        public void Load(Design data)
        {
            DesignValidator.Validate(data);
            Data = data;
        }

        public void LoadRegulations(OptionsSettings oset)
        {
            try
            {
                const StringComparison strComp = StringComparison.InvariantCultureIgnoreCase;
                string regPath = string.Empty;
                if (Directory.Exists(AppConfig.Current.AcfaInstallDirectory))
                {
                    regPath = Path.Combine(AppConfig.Current.AcfaInstallDirectory, "regulation.bin");
                }
                else if (Directory.Exists(AppConfig.Current.AcfaDiscDirectory))
                {
                    regPath = Path.Combine(AppConfig.Current.AcfaDiscDirectory, "param", "regulation.bin");
                }

                if (!File.Exists(regPath))
                {
                    return;
                }

                AcParts4? parts = null;
                AcParts4? stabilizers = null;
                var regulations = BND3.Read(regPath);
                for (int i = 0; i < regulations.Files.Count; i++)
                {
                    var regFile = regulations.Files[i];
                    if (regFile.Name.Equals($"{oset.Regulation}.bin", strComp))
                    {
                        var reg = BND3.Read(regFile.Bytes);
                        foreach (var file in reg.Files)
                        {
                            if (file.Name.Equals("AcParts.bin", strComp))
                            {
                                parts = AcParts4.Read(file.Bytes, AcParts4.AcParts4Version.ACFA);
                            }
                            else if (file.Name.Equals("Stabilizer.bin", strComp))
                            {
                                stabilizers = AcParts4.Read(file.Bytes, AcParts4.AcParts4Version.ACFA);
                            }
                        }

                        break;
                    }
                }

                if (parts != null || stabilizers != null)
                {
                    PartNames = new PartNameMapSelector(parts, stabilizers);
                }
            }
            catch (Exception ex)
            {
                Log.WriteLine($"Error: Regulation load failed: {ex.Message}");
            }
        }

        public Design GetData()
            => Data;

        #endregion

        #region Detection

        private static bool DetectUTF16(string file)
        {
            if (AppConfig.Current.AutoDetectEncoding)
            {
                var fileInfo = new FileInfo(file);
                long length = fileInfo.Length;
                if (length == 24280)
                {
                    // A 2-byte encoding is being used
                    // Which should be UTF16
                    return true;
                }
                else if (length == 24184)
                {
                    // A 1-byte encoding is being used
                    // Which should be ShiftJIS
                    return false;
                }
            }

            // Encoding state could not be determined automatically or we choose to manually override it
            return AppConfig.Current.IsUtf16;
        }

        private static bool DetectXbox360(string file)
        {
            // Design data won't be purely alone on Xbox 360 like it is on PS3
            return false;
        }

        #endregion

        #region Thumbnail IO

        private static void ExportThumbnail(Design data)
        {
            const StringComparison comp = StringComparison.InvariantCultureIgnoreCase;
            string? path = FileDialog.GetSaveFilePath("png;jpg;bmp;dds");
            if (!string.IsNullOrWhiteSpace(path) && !Directory.Exists(path))
            {
                if (path.EndsWith(".png", comp))
                {
                    TextureExporter.ExportPng(path, data.Thumbnail.GetDdsBytes());
                }
                else if (path.EndsWith(".jpg", comp) || path.EndsWith(".jpeg", comp))
                {
                    TextureExporter.ExportJpeg(path, data.Thumbnail.GetDdsBytes());
                }
                else if (path.EndsWith(".bmp", comp))
                {
                    TextureExporter.ExportBmp(path, data.Thumbnail.GetDdsBytes());
                }
                else if (path.EndsWith(".dds", comp))
                {
                    TextureExporter.ExportDds(path, data.Thumbnail.GetDdsBytes());
                }
                else
                {
                    // TODO: Figure out how to determine the selected filter from the filter list
                    // Fallback on forcing png for now
                    // Otherwise nothing is saved
                    path += ".png";
                    TextureExporter.ExportPng(path, data.Thumbnail.GetDdsBytes());
                }
            }
        }

        private static void ImportThumbnail(Design data, out bool thumbnailUpdate)
        {
            thumbnailUpdate = false;
#if !DEBUG
            try
            {
#endif
            string? path = FileDialog.OpenFile("png;jpg;jpeg;dds;bin");
            if (!string.IsNullOrWhiteSpace(path) && File.Exists(path))
            {
                if (DesignThumbnailImporter.ImportThumbnail(path, AppConfig.Current.IsXbox360, data.Thumbnail, out Thumbnail? output))
                {
                    data.Thumbnail = output;
                    thumbnailUpdate = true;
                }
            }
#if !DEBUG
            }
            catch (Exception ex)
            {
                Log.WriteLine($"Error: Thumbnail import failed: {ex.Message}");
            }
#endif
        }

        #endregion

        #region Thumbnail

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void DestroyThumbnail()
        {
            ThumbnailCache.Dispose();
        }

        private void ReloadThumbnail()
        {
            DestroyThumbnail();
            ThumbnailCache = ResourceHandler.LoadDDS(Data.Thumbnail.GetDdsBytes());
        }

        private static Thumbnail GetDefaultThumbnail()
        {
            var defaultThumbnailPath = AssetPath.GetImagePath(Path.Combine("ArmoredCoreForAnswer", "thumb4026.bin"));
            var defaultThumbnail = Thumbnail.Read(defaultThumbnailPath, false);
            return defaultThumbnail;
        }

        #endregion

        #region IDisposable

        protected virtual void Dispose(bool disposing)
        {
            if (!disposedValue)
            {
                if (disposing)
                {
                    DestroyThumbnail();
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
