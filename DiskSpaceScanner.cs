using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;

namespace DiskSpace;

// Recursively scans a folder and builds a FolderNode tree with size-on-disk totals.
public static class DiskSpaceScanner
{
    // Enumerate one level at a time; skip inaccessible + reparse-point entries.
    private static readonly EnumerationOptions Options = new()
    {
        IgnoreInaccessible = true,
        RecurseSubdirectories = false,
        AttributesToSkip = FileAttributes.ReparsePoint, // skip symlinks/junctions: no loops + no double counting
        ReturnSpecialDirectories = false,
    };

    // Scan `rootPath` and return the root FolderNode.
    public static FolderNode Scan(string rootPath, CancellationToken ct = default)
    {
        rootPath = Path.GetFullPath(rootPath);
        int clusterSize = SizeOnDiskCalculator.GetClusterSize(rootPath); // one cluster size for the volume

        // Name the root after its folder; a drive root uses its full path.
        string name = Path.GetFileName(rootPath.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
        if (string.IsNullOrEmpty(name))
            name = rootPath; // e.g. "C:\"

        var root = new FolderNode { Name = name, FullPath = rootPath };
        ScanInto(root, clusterSize, ct);
        return root;
    }

    // Fill `node` with its children, then sum sizes + counts. Inaccessible items are skipped.
    private static void ScanInto(FolderNode node, int clusterSize, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        List<FileSystemInfo> infos;
        try
        {
            infos = new DirectoryInfo(node.FullPath)
                .EnumerateFileSystemInfos("*", Options)
                .ToList();
        }
        catch (UnauthorizedAccessException) { node.TotalSizeOnDisk = 0; return; }
        catch (IOException) { node.TotalSizeOnDisk = 0; return; } // includes DirectoryNotFound

        long total = 0;

        foreach (FileSystemInfo info in infos)
        {
            ct.ThrowIfCancellationRequested();

            FileAttributes attrs;
            try { attrs = info.Attributes; }
            catch { continue; } // can't read attributes -> skip

            if ((attrs & FileAttributes.ReparsePoint) != 0)
                continue; // don't follow links/junctions

            DateTime? lastModified = TryGetLastWriteTime(info);

            if (info is FileInfo file)
            {
                long logical;
                try { logical = file.Length; }
                catch { continue; } // can't read size -> skip

                // Size on disk = allocated bytes (not just logical length).
                long sizeOnDisk = SizeOnDiskCalculator.GetFileSizeOnDisk(file.FullName, logical, clusterSize);
                string ext = Path.GetExtension(file.Name);
                string type = string.IsNullOrEmpty(ext) ? "File" : ext.TrimStart('.').ToUpperInvariant();

                node.Files.Add(new ScannedFile
                {
                    Name = file.Name,
                    FullPath = file.FullName,
                    SizeOnDisk = sizeOnDisk,
                    Type = type,
                    LastModified = lastModified,
                });
                total += sizeOnDisk;
            }
            else if (info is DirectoryInfo subdir)
            {
                // Recurse, then add the child's total.
                var child = new FolderNode
                {
                    Name = subdir.Name,
                    FullPath = subdir.FullName,
                    Parent = node,
                };
                ScanInto(child, clusterSize, ct);
                node.Folders.Add(child);
                total += child.TotalSizeOnDisk;
            }
        }

        node.TotalSizeOnDisk = total;
        node.FileCount = node.Files.Count + node.Folders.Sum(f => f.FileCount);
        node.FolderCount = node.Folders.Count + node.Folders.Sum(f => f.FolderCount);
    }

    private static DateTime? TryGetLastWriteTime(FileSystemInfo info)
    {
        try { return info.LastWriteTime; }
        catch { return null; }
    }
}
