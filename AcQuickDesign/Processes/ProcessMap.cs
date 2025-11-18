using AcQuickDesign.Native;
using System;
using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace AcQuickDesign.Processes
{
    public class ProcessMap
    {
        private readonly nint ProcessHandle;

        public ProcessMap(Process process)
        {
            ProcessHandle = NativeMemory.GetProcessHandle(process);
        }

        public unsafe bool Read(nuint offset, Span<byte> buffer)
        {
            fixed (byte* pBuffer = buffer)
            {
                return NativeMemory.ReadProcessMemory(ProcessHandle, offset, pBuffer, (nuint)buffer.Length);
            }
        }

        public unsafe bool Write(nuint offset, Span<byte> buffer)
        {
            fixed (byte* pBuffer = buffer)
            {
                return NativeMemory.WriteProcessMemory(ProcessHandle, offset, pBuffer, (nuint)buffer.Length);
            }
        }

        public unsafe bool TryRead<T>(nuint offset, out T result) where T : unmanaged
        {
            result = default;
            void* bufferPtr = Unsafe.AsPointer(ref result);
            return NativeMemory.ReadProcessMemory(ProcessHandle, offset, bufferPtr, (nuint)sizeof(T));
        }

        public unsafe bool TryWrite<T>(nuint offset, T value) where T : unmanaged
        {
            void* bufferPtr = Unsafe.AsPointer(ref value);
            return NativeMemory.WriteProcessMemory(ProcessHandle, offset, (byte*)bufferPtr, (nuint)sizeof(T));
        }
    }
}
