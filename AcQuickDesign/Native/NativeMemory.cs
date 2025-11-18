using AcQuickDesign.Native.Linux;
using AcQuickDesign.Native.Windows;
using System;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace AcQuickDesign.Native
{
    internal static class NativeMemory
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool IsWindows()
            => OperatingSystem.IsWindows();

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool IsLinux()
            => OperatingSystem.IsLinux();

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static unsafe bool ReadProcessMemory(nint processHandle, nuint location, void* buffer, nuint numBytes)
        {
            if (IsWindows())
                return Kernel32.ReadProcessMemory(processHandle, location, (nuint)buffer, numBytes, out _);

            if (IsLinux())
                return Posix.process_vm_readv_win(processHandle, location, (nuint)buffer, numBytes);

            ThrowPlatformNotSupported();
            return false;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static unsafe bool WriteProcessMemory(nint processHandle, nuint offset, byte* bytePtr, nuint length)
        {
            if (IsWindows())
                return Kernel32.WriteProcessMemory(processHandle, offset, (nuint)bytePtr, length, out _);

            if (IsLinux())
                return Posix.process_vm_writev_win(processHandle, offset, (nuint)bytePtr, length);

            ThrowPlatformNotSupported();
            return false;
        }

        public static nint GetProcessHandle(Process process)
        {
            if (IsWindows())
                return process.Handle;

            if (IsLinux())
                return process.Id;

            ThrowPlatformNotSupported();
            return 0;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static void ThrowPlatformNotSupported()
            => throw new PlatformNotSupportedException($"Platform not supported for memory operations: \"{RuntimeInformation.OSDescription}\"");
    }
}
