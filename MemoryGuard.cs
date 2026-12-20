using System.Runtime.InteropServices;
namespace LarmPdf.Core;
internal static class MemoryGuard
{
    [StructLayout(LayoutKind.Sequential)]
    private struct MemoryStatus
    {
        public uint Length, Load;
        public ulong TotalPhysical, AvailablePhysical, TotalPageFile, AvailablePageFile, TotalVirtual, AvailableVirtual, AvailableExtendedVirtual;
    }
    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GlobalMemoryStatusEx(ref MemoryStatus status);
    internal static string Advisory(long rawBytes)
    {
        var status = new MemoryStatus { Length = (uint)Marshal.SizeOf<MemoryStatus>() };
        if (!GlobalMemoryStatusEx(ref status)) return "RAM estimate unavailable; rendering will proceed.";
        ulong required = checked((ulong)rawBytes * 4UL);
        if (status.AvailablePhysical < required)
            return $"Advisory only: estimated peak {required / 1048576.0:F0} MiB, available physical RAM {status.AvailablePhysical / 1048576.0:F0} MiB. Rendering will proceed at requested DPI.";
        return $"Estimated peak {required / 1048576.0:F0} MiB; available physical RAM {status.AvailablePhysical / 1048576.0:F0} MiB.";
    }
}
