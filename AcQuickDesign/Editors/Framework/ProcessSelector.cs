using AcQuickDesign.Processes;
using System.Diagnostics;

namespace AcQuickDesign.Editors.Framework
{
    internal class ProcessSelector
    {
        private Process[] Processes;
        private string[] ProcessNames;
        private int SelectedIndex;

        public ProcessSelector()
        {
            Processes = Process.GetProcesses();
            ProcessNames = new string[Processes.Length];
            for (int i = 0; i < Processes.Length; i++)
            {
                ProcessNames[i] = Processes[i].ProcessName;
            }

            SelectedIndex = -1;
        }

        public void Reload()
        {
            Processes = Process.GetProcesses();
            ProcessNames = new string[Processes.Length];
            for (int i = 0; i < Processes.Length; i++)
            {
                ProcessNames[i] = Processes[i].ProcessName;
            }

            SelectedIndex = -1;
        }

        public void Select(Process process)
        {
            for (int i = 0; i < Processes.Length; i++)
            {
                if (Processes[i] == process)
                {
                    SelectedIndex = i;
                    return;
                }
            }
        }

        public void Select(int index)
        {
            if (index > -1 && index < Processes.Length)
            {
                SelectedIndex = index;
            }
            else
            {
                SelectedIndex = -1;
            }
        }

        public void Select(string processName)
        {
            for (int i = 0; i < Processes.Length; i++)
            {
                if (Processes[i].ProcessName == processName)
                {
                    SelectedIndex = i;
                    return;
                }
            }
        }

        public Process[] GetProcesses()
            => Processes;

        public string[] GetProcessNames()
            => ProcessNames;

        public Process? GetSelectedProcess()
        {
            if (SelectedIndex > -1 && SelectedIndex < Processes.Length)
            {
                return Processes[SelectedIndex];
            }

            return null;
        }

        public ProcessMap? GetSelectedProcessMap()
        {
            if (SelectedIndex > -1 && SelectedIndex < Processes.Length)
            {
                return new ProcessMap(Processes[SelectedIndex]);
            }

            return null;
        }

        public int GetSelectedIndex()
            => SelectedIndex;
    }
}
