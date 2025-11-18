using SoulsFormats;
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace AcQuickDesign.Editors.AcfaEditor.Utilities
{
    internal class PartNameMapSelector
    {
        private readonly Dictionary<AcParts4.PartComponent.PartCategory, Range> PartCategoryRangeMap;
        public readonly ushort[] Ids;
        public readonly string[] Names;

        public PartNameMapSelector(AcParts4? parts, AcParts4? stabilizers)
        {
            PartCategoryRangeMap = new Dictionary<AcParts4.PartComponent.PartCategory, Range>(22);

            int count = 0;
            if (parts != null)
                count += parts.Count();
            
            if (stabilizers != null)
                count += stabilizers.Count();

            Ids = new ushort[count];
            Names = new string[count];
            AcParts4.PartComponent.PartCategory category = AcParts4.PartComponent.PartCategory.Head;
            int categoryStart = 0;
            int categoryEnd = -1;
            int index = 0;
            if (parts != null)
            {
                foreach (var part in parts.EnumerateParts())
                {
                    if (category != part.PartComponent.Category)
                    {
                        if (!PartCategoryRangeMap.TryAdd(category, new Range(categoryStart, categoryEnd)))
                        {
                            throw new Exception($"Same part category encountered twice for two separate ranges of parts: \"{category}\"");
                        }

                        category = part.PartComponent.Category;
                        categoryStart = index;
                    }

                    Ids[index] = part.PartComponent.PartID;
                    Names[index] = $"{part.PartComponent.Name} ({part.PartComponent.PartID})";
                    index++;
                    categoryEnd = index;
                }
            }

            if (stabilizers != null)
            {
                foreach (var part in stabilizers.EnumerateParts())
                {
                    if (category != part.PartComponent.Category)
                    {
                        if (!PartCategoryRangeMap.TryAdd(category, new Range(categoryStart, categoryEnd)))
                        {
                            throw new Exception($"Same part category encountered twice for two separate ranges of parts: \"{category}\"");
                        }

                        category = part.PartComponent.Category;
                        categoryStart = index;
                    }

                    Ids[index] = part.PartComponent.PartID;
                    Names[index] = $"{part.PartComponent.Name} ({part.PartComponent.PartID})";
                    index++;
                    categoryEnd = index;
                }

                if (!PartCategoryRangeMap.TryAdd(category, new Range(categoryStart, categoryEnd)))
                {
                    throw new Exception($"Same part category encountered twice for two separate ranges of parts: \"{category}\"");
                }
            }
            else
            {
                // For previous parts
                if (!PartCategoryRangeMap.TryAdd(category, new Range(categoryStart, categoryEnd)))
                {
                    throw new Exception($"Same part category encountered twice for two separate ranges of parts: \"{category}\"");
                }
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private Range GetPartCategoryRange(AcParts4.PartComponent.PartCategory category)
        {
            if (!PartCategoryRangeMap.TryGetValue(category, out Range range))
            {
                throw new Exception($"Unknown part category: {category}");
            }

            return range;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Span<ushort> GetPartIdsByCategory(AcParts4.PartComponent.PartCategory category)
            => Ids[GetPartCategoryRange(category)];

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Span<string> GetPartNamesByCategory(AcParts4.PartComponent.PartCategory category)
            => Names[GetPartCategoryRange(category)];

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static string GetNamesForImGui(Span<string> names)
        {
            string imguiNames = string.Empty;
            for (int i = 0; i < names.Length; i++)
            {
                imguiNames += names[i] + '\0';
            }
            return imguiNames;
        }
    }
}
