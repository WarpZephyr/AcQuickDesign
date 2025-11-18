using System.CodeDom.Compiler;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace AcQuickDesign.Native.Windows
{
    internal unsafe static class Kernel32
    {
        [GeneratedCodeAttribute("Microsoft.Interop.LibraryImportGenerator", "8.0.12.36514")]
        public static bool ReadProcessMemory(nint hProcess, nuint lpBaseAddress, nuint lpBuffer, nuint nSize, out nuint lpNumberOfBytesRead)
        {
            int __lastError;
            Unsafe.SkipInit(out lpNumberOfBytesRead);
            bool __retVal;
            int __retVal_native;
            // Pin - Pin data in preparation for calling the P/Invoke.
            fixed (nuint* __lpNumberOfBytesRead_native = &lpNumberOfBytesRead)
            {
                Marshal.SetLastSystemError(0);
                __retVal_native = __PInvoke(hProcess, lpBaseAddress, lpBuffer, nSize, __lpNumberOfBytesRead_native);
                __lastError = Marshal.GetLastSystemError();
            }

            // Unmarshal - Convert native data to managed data.
            __retVal = __retVal_native != 0;
            Marshal.SetLastPInvokeError(__lastError);
            return __retVal;
            // Local P/Invoke
            [DllImportAttribute("kernel32.dll", EntryPoint = "ReadProcessMemory", ExactSpelling = true)]
            [SuppressGCTransitionAttribute]
            static extern unsafe int __PInvoke(nint __hProcess_native, nuint __lpBaseAddress_native, nuint __lpBuffer_native, nuint __nSize_native, nuint* __lpNumberOfBytesRead_native);
        }

        [GeneratedCodeAttribute("Microsoft.Interop.LibraryImportGenerator", "8.0.12.36514")]
        public static bool WriteProcessMemory(nint hProcess, nuint lpBaseAddress, nuint lpBuffer, nuint nSize, out nuint lpNumberOfBytesWritten)
        {
            int __lastError;
            Unsafe.SkipInit(out lpNumberOfBytesWritten);
            bool __retVal;
            int __retVal_native;
            // Pin - Pin data in preparation for calling the P/Invoke.
            fixed (nuint* __lpNumberOfBytesWritten_native = &lpNumberOfBytesWritten)
            {
                Marshal.SetLastSystemError(0);
                __retVal_native = __PInvoke(hProcess, lpBaseAddress, lpBuffer, nSize, __lpNumberOfBytesWritten_native);
                __lastError = Marshal.GetLastSystemError();
            }

            // Unmarshal - Convert native data to managed data.
            __retVal = __retVal_native != 0;
            Marshal.SetLastPInvokeError(__lastError);
            return __retVal;
            // Local P/Invoke
            [DllImportAttribute("kernel32.dll", EntryPoint = "WriteProcessMemory", ExactSpelling = true)]
            [SuppressGCTransitionAttribute]
            static extern unsafe int __PInvoke(nint __hProcess_native, nuint __lpBaseAddress_native, nuint __lpBuffer_native, nuint __nSize_native, nuint* __lpNumberOfBytesWritten_native);
        }
    }
}
