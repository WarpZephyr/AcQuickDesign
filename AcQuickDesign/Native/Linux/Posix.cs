using System;
using System.Runtime.InteropServices;

namespace AcQuickDesign.Native.Linux
{
    internal unsafe partial class Posix
    {
        [StructLayout(LayoutKind.Sequential)]
        public struct IoVec(nuint iov_base, nuint iov_len)
        {
            /// <summary>
            /// Address to read from or write to.
            /// </summary>
            public nuint iov_base = iov_base;

            /// <summary>
            /// Length of memory at the specified address.
            /// </summary>
            public nuint iov_len = iov_len;
        }

        [LibraryImport("libc", EntryPoint = "process_vm_readv")]
        public static unsafe partial nint process_vm_readv(int pid, IoVec* local_iov, ulong liovcnt, IoVec* remote_iov, ulong riovcnt, ulong flags);

        [LibraryImport("libc", EntryPoint = "process_vm_writev")]
        public static unsafe partial nint process_vm_writev(int pid, IoVec* local_iov, ulong liovcnt, IoVec* remote_iov, ulong riovcnt, ulong flags);

        public static unsafe bool process_vm_readv_win(nint processId, nuint remoteIov, nuint localIov, nuint numBytes)
        {
            IoVec local = new IoVec(localIov, numBytes);
            IoVec remote = new IoVec(remoteIov, numBytes);
            return process_vm_readv((int)processId, &local, 1, &remote, 1, 0) != new IntPtr(-1);
        }

        public static unsafe bool process_vm_writev_win(nint processId, nuint remoteIov, nuint localIov, nuint numBytes)
        {
            IoVec remote = new IoVec(remoteIov, numBytes);
            IoVec local = new IoVec(localIov, numBytes);
            return process_vm_writev((int)processId, &local, 1, &remote, 1, 0) != new IntPtr(-1);
        }
    }
}
