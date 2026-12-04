using System;
using System.Collections.Concurrent;
using System.IO;
using System.Runtime.InteropServices;

namespace DiskSpace;

// Computes Windows "size on disk" (allocated bytes), not just logical file length.
public static class SizeOnDiskCalculator
{
    private const uint InvalidFileSize = 0xFFFFFFFF;
    private const int DefaultClusterSize = 4096;

    // cluster size per volume root
    private static readonly ConcurrentDictionary<string, int> ClusterSizeCache = new(StringComparer.OrdinalIgnoreCase);

    // cluster size (bytes) for the volume containing `anyPathOnVolume`. Default 4096.
    public static int GetClusterSize(string anyPathOnVolume)
    {
        string key = VolumeRoot(anyPathOnVolume);
        return ClusterSizeCache.GetOrAdd(key, root =>
        {
            try
            {
                if (NativeMethods.GetDiskFreeSpaceW(root, out uint sectorsPerCluster, out uint bytesPerSector, out _, out _))
                {
                    long size = (long)sectorsPerCluster * bytesPerSector;
                    if (size > 0 && size <= int.MaxValue)
                        return (int)size;
                }
            }
            catch { /* fall through to default */ }
            return DefaultClusterSize;
        });
    }

    // Size on disk for one file: actual stored size, rounded up to `clusterSize`. 0 for empty.
    public static long GetFileSizeOnDisk(string path, long logicalLength, int clusterSize)
    {
        long actual = TryGetActualSize(path, out long value) ? value : logicalLength; // fallback to logical length
        if (actual < 0) actual = 0;
        return RoundUpToCluster(actual, clusterSize);
    }

    // Round `size` up to a multiple of `clusterSize`. 0 -> 0. Invalid cluster -> 4096.
    public static long RoundUpToCluster(long size, int clusterSize)
    {
        if (size <= 0) return 0;
        if (clusterSize <= 0) clusterSize = DefaultClusterSize;
        long clusters = (size + clusterSize - 1) / clusterSize;
        return clusters * clusterSize;
    }

    // Actual stored size via GetCompressedFileSizeW (handles compression/sparse). false if unavailable.
    private static bool TryGetActualSize(string path, out long value)
    {
        value = 0;
        try
        {
            uint low = NativeMethods.GetCompressedFileSizeW(path, out uint high);
            if (low == InvalidFileSize && Marshal.GetLastWin32Error() != 0)
                return false;

            value = ((long)high << 32) | low;
            return true;
        }
        catch
        {
            return false;
        }
    }

    // Volume root like "C:\" for `path`.
    private static string VolumeRoot(string path)
    {
        try
        {
            string full = Path.GetFullPath(path);
            string? root = Path.GetPathRoot(full);
            if (!string.IsNullOrEmpty(root))
            {
                if (!root.EndsWith(Path.DirectorySeparatorChar))
                    root += Path.DirectorySeparatorChar;
                return root;
            }
        }
        catch { /* ignore */ }
        return path;
    }

    // Win32 kernel32.
    private static class NativeMethods
    {
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern uint GetCompressedFileSizeW(string lpFileName, out uint lpFileSizeHigh);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern bool GetDiskFreeSpaceW(
            string lpRootPathName,
            out uint lpSectorsPerCluster,
            out uint lpBytesPerSector,
            out uint lpNumberOfFreeClusters,
            out uint lpTotalNumberOfClusters);
    }
}
