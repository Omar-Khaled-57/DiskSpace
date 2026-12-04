using System;
using System.Collections.Generic;

namespace DiskSpace;

// A scanned folder in the tree built by DiskSpaceScanner.
public sealed class FolderNode
{
    public required string Name { get; init; }     // display name
    public required string FullPath { get; init; } // absolute path
    public FolderNode? Parent { get; set; }         // for recomputing totals upward

    public List<FolderNode> Folders { get; } = new(); // child folders
    public List<ScannedFile> Files { get; } = new();  // files directly inside

    public long TotalSizeOnDisk { get; set; } // recursive size on disk
    public int FileCount { get; set; }         // recursive file count
    public int FolderCount { get; set; }        // recursive folder count
}

// A scanned file inside a FolderNode.
public sealed class ScannedFile
{
    public required string Name { get; init; }      // file name
    public required string FullPath { get; init; }  // absolute path
    public required long SizeOnDisk { get; init; }  // allocated bytes
    public required string Type { get; init; }      // extension uppercased, or "File"
    public required DateTime? LastModified { get; init; } // last write time, or null
}
