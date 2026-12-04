using System;
using System.Globalization;

namespace DiskSpace;

// One row in the list: a file or folder inside the current folder. Bound by XAML.
public sealed class DiskSpaceEntry
{
    public required string Name { get; init; }           // display name
    public required string FullPath { get; init; }        // absolute path
    public required bool IsDirectory { get; init; }       // folder vs file
    public required long SizeOnDisk { get; init; }        // size on disk; folders recursive
    public required string Type { get; init; }            // "Folder" / extension / "File"
    public required DateTime? LastModified { get; init; } // last write time
    public required double PercentOfTotal { get; init; }  // share of current folder total, 0-100

    // Display strings used by the grid.
    public string SizeOnDiskDisplay => SizeFormatter.Format(SizeOnDisk);
    public string PercentDisplay => PercentOfTotal.ToString("0.0", CultureInfo.CurrentCulture) + "%";
    public double ShareFraction => Math.Clamp(PercentOfTotal / 100.0, 0, 1);
    public string LastModifiedDisplay => LastModified?.ToString("yyyy-MM-dd HH:mm") ?? "";
    public string TypeDisplay => Type;
}
