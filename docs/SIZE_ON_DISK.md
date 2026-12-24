# Size on disk

This app reports **size on disk**, not just logical file length.

## Definition

For each file, `sizeOnDisk` is the number of bytes **allocated** on the volume:

1. **Actual stored size**: `GetCompressedFileSizeW` (Win32 `kernel32`) if available, else `FileInfo.Length`. `GetCompressedFileSizeW` accounts for NTFS compression and sparse files where Windows can report it.
2. **Round up to cluster size**: `ceil(actual / clusterSize) * clusterSize`. `clusterSize = sectorsPerCluster * bytesPerSector` from `GetDiskFreeSpaceW` for the volume root; default **4096**; cached per volume. Empty file = **0**. Size 0 → 0.
3. **Reparse points** (symlinks/junctions/mount points) are **skipped**, not counted.
4. **Folders**: `TotalSizeOnDisk` = sum of contained files' `sizeOnDisk`, recursively. A folder's own directory-entry allocation is **not** added.
5. **Inaccessible** items contribute nothing (skipped).
6. **Hard links**: counted once per link (not de-duplicated by file index).

`SizeOnDiskCalculator.RoundUpToCluster(size, clusterSize)`:

```
if size <= 0: 0
clusters = (size + clusterSize - 1) / clusterSize
result   = clusters * clusterSize
```

## Formatting

`SizeFormatter.Format(bytes)`: non-negative, 1024-based, `B` integer, else `0.##` + `KB|MB|GB|TB|PB|EB`. e.g. `100 B`, `4.88 KB`, `1.42 GB`.

## Share

`PercentOfTotal = sizeOnDisk * 100 / totalOfCurrentFolder`. `totalOfCurrentFolder = current.TotalSizeOnDisk`. 0 if total=0. **%** shows `0.0` (`PercentOfTotal`, 0–100); **SHARE** pill bar length = `ShareFraction` = `clamp(PercentOfTotal / 100, 0, 1)` (0–1) converted to pixels by `ShareWidthConverter` (track width 150); tiny items show `0.0%`. Not "% of drive".

## Totals

- **SIZE ON DISK / Total size on disk**: `_current.TotalSizeOnDisk`.
- **ITEMS**: `FileCount + FolderCount`, recursive.
- **N items**: rows in current view.
- **DRIVE FREE / DRIVE USED**: `DriveInfo.TotalFreeSpace`, `TotalSize - TotalFreeSpace` for volume; `TotalFreeSpace` for free; `% used = used*100/total`. Refreshed after delete. AvailableFreeSpace not used; `IsReady` checked.

## Drive used/free vs folder size

Drive used/free is the **whole volume**, independent of the scanned folder's `SIZE ON DISK`. Deleting frees space → `DRIVE FREE` increases.

## Not counted

- Reparse-point targets; inaccessible; hard-link duplicates; folder's own directory entry; already-removed items after delete (removed in memory).
