using AcQuickDesign.Processes;
using AcSaveFormats.ArmoredCoreForAnswer;
using System;

namespace AcQuickDesign.Editors.AcfaEditor.Utilities
{
    internal class MemorySaveLoad
    {
        private const ulong RPCS3_BASE_ADDRESS = 0x300000000U;
        private const ulong ACDES_ADDRESS = RPCS3_BASE_ADDRESS + 0x30F981F8U;
        private const ulong OSET_ADDRESS = RPCS3_BASE_ADDRESS + 0x30F9FC34U;
        private const int ACDES_LENGTH = 24280;
        private const int OSET_LENGTH = 204;

        private ProcessMap? ProcessMap;

        public MemorySaveLoad() { }

        public MemorySaveLoad(ProcessMap? processMap)
        {
            ProcessMap = processMap;
        }

        public void LoadProcess(ProcessMap processMap)
            => ProcessMap = processMap;

        public Design? LoadDesign(bool utf16, bool xbox)
        {
            if (ProcessMap == null)
                return null;

            byte[] buffer = new byte[ACDES_LENGTH];
            ProcessMap.Read(new UIntPtr(ACDES_ADDRESS), buffer);
            return Design.Read(buffer, utf16, xbox);
        }

        public void SaveDesign(Design design)
        {
            if (ProcessMap == null)
                return;

            byte[] buffer = design.Write();
            ProcessMap.Write(new UIntPtr(ACDES_ADDRESS), buffer);
        }

        public OptionsSettings? LoadOptionsSettings()
        {
            if (ProcessMap == null)
                return null;

            byte[] buffer = new byte[OSET_LENGTH];
            ProcessMap.Read(new UIntPtr(OSET_ADDRESS), buffer);
            return OptionsSettings.Read(buffer);
        }
    }
}
