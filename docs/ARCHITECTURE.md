# Architecture

Simple WPF app, code-behind + `ObservableCollection`, no MVVM framework, no external packages. `net10.0-windows`, `UseWPF`, C# nullable enabled.

## Components

| File | Responsibility |
|---|---|
| `MainWindow.xaml` | Layout matching `dev/prototype.html`; styles; summary; `ListView`/`GridView`; share bar (`ScaleTransform` on a `Border`, bound to `ShareFraction`, 0–1); `Delete`. |
| `MainWindow.xaml.cs` | State, toolbar handlers, scan orchestration, list population, summary, status, delete flow, total recomputation. |
| `DiskSpaceScanner.cs` | Recursive scan building a `FolderNode` tree; `EnumerationOptions.IgnoreInaccessible`; skip `ReparsePoint`; per-node try/catch; `CancellationToken`. |
| `FolderNode.cs` | `FolderNode` (`Name`, `FullPath`, `Parent`, `Folders`, `Files`, `TotalSizeOnDisk`, `FileCount`, `FolderCount`) + `ScannedFile`. |
| `SizeOnDiskCalculator.cs` | Size on disk: `GetCompressedFileSizeW` + round up to cluster size (`GetDiskFreeSpaceW`, default 4096); `RoundUpToCluster`; per-volume cluster cache; reparse handling; `PInvoke`. |
| `SizeFormatter.cs` | Human-readable bytes (`B`, `KB`, `MB`, `GB`, `TB`, `PB`, `EB`, 1024-based, `0.##`). |
| `DiskSpaceEntry.cs` | Bindable row: `Name`, `FullPath`, `IsDirectory`, `SizeOnDisk`, `Type`, `LastModified`, `PercentOfTotal` + display props; `ShareFraction` (`PercentOfTotal`/100, clamped 0–1) drives the share bar. |
| `Deleter.cs` | Permanent best-effort delete; clear `ReadOnly`; `Directory.Delete(recursive)` / `File.Delete`; `DeleteResult`; never throws; skip reparse in cleanup. |
| `Assets/App.ico` | Application + window icon (`ApplicationIcon`, `Window.Icon`). |

## Data flow

1. `RescanAsync(root)` cancels any prior scan, `Task.Run(() => DiskSpaceScanner.Scan(root, ct))`.
2. `DiskSpaceScanner` returns a `FolderNode` tree. `TotalSizeOnDisk` is computed bottom-up; `FileCount`/`FolderCount` recursive.
3. `_root` = scanned tree; `_current` = current folder. `RefreshEntries()` flattens `_current.Folders` + `_current.Files` into sorted `DiskSpaceEntry` rows (`PercentOfTotal = size*100/total`).
4. Drill-in sets `_current` to a child `FolderNode`. **↑ Up** sets `_current` to `_current.Parent`, disabled at `_root`. Refresh rescans `_rootPath`. Browse rescans a new root.
5. `UpdateSummary()` reads `_current.TotalSizeOnDisk`, counts, and `DriveInfo` for the volume.
6. **Delete**: `Deleter.Delete(path, isDirectory)` on a background task → on success `RemoveChild`, `RecalcTotals(_current)` up the `Parent` chain, `RefreshEntries`, `UpdateDrive`. On failure `MessageBox`, row kept.

## Threading

- UI on dispatcher. Scanning + deletion on `Task.Run`. No `async void` except event handlers. `SetBusy` toggles wait cursor + disables `Browse…`/`Refresh`. `CancellationTokenSource` cancels a previous scan on rescan.

## Notable decisions

- **Size on disk** accurate allocation; see [SIZE_ON_DISK](SIZE_ON_DISK.md).
- **Permanent delete** + confirmation; see [DELETION](DELETION.md).
- **Skip reparse points** to avoid symlink/junction loops + double counting.
- **Inaccessible** items skipped, not fatal.
- **Hard links** counted per link (simplification).
- **Not** counting a folder's own directory-entry allocation.
- No MVVM/external deps; keeps it "simple".

## Known simplifications

- Single scan root; no live `FileSystemWatcher`.
- Tree built once per scan; deletions update in memory + rescan not required.
- Hard links, reparse points, network-of-hardlinks not de-duplicated.
- Share bar is a `ScaleTransform`-scaled `Border` bound to `ShareFraction` (0–1), not a `ProgressBar`; no `PART_Indicator`.
