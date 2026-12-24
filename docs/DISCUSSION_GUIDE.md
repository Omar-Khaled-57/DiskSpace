# Discussion & demo guide

A student-friendly script for **discussing and demonstrating DiskSpace to a college professor**. Keep it short, concrete, and honest about what works and what doesn't. Code has clear, simple comments on **what each part does**.

## App in one sentence

DiskSpace is a **simple WPF app** that shows a folder's **size on disk**, **what is taking that space** (children sorted largest-first with a share bar), and lets you **delete a file/folder if possible** after confirmation.

## Suggested discussion order

1. **What it does** (30s) — app summary above.
2. **Live demo** (2-3 min) — follow [Demo script](#demo-script).
3. **Code walkthrough** (3-5 min) — follow [What to point at in code](#what-to-point-at-in-code).
4. **Key concepts** (2-3 min) — follow [Key concepts](#key-concepts).
5. **Q&A** — professor questions in [Professor questions & answers](#professor-questions--answers).
6. **Limitations** — [Limitations](#limitations).

## Demo script

Build first:

From the repo root (`DiskSpace/`):

```powershell
dotnet build DiskSpace.csproj -c Release
dotnet run --project DiskSpace.csproj
# or watch while discussing:
dotnet watch run --project DiskSpace.csproj
```

The project file is `DiskSpace.csproj`. From `D:\here comes the workshop`, use `Piss\DiskSpace\DiskSpace.csproj`. In this session, watch is:

```powershell
dotnet watch run --project DiskSpace.csproj
```

1. **On launch** — it scans your user profile; `Scanning…`, then `Ready`.
2. **Browse…** — pick a **small, safe test folder** (not `C:\`, not `Windows`, not a system folder). Show `SIZE ON DISK`, `DRIVE FREE`, `DRIVE USED`, `ITEMS`.
3. **What is taking space** — list is largest-first; `SIZE ON DISK`, `%`, `SHARE` bar. Note a tiny file in a huge folder = `0.0%`.
4. **Drill in** — double-click a folder. Show nested totals. **↑ Up** returns to the parent; disabled at scan root. `Browse…`/`Refresh` still available.
5. **Refresh** — rescan the same root. Note `DRIVE FREE` and totals.
6. **Delete safely** — **make a throwaway temp folder with dummy files first.** Click `Delete`. Show confirmation (name, path, size, **cannot be undone**, default **No**). **Cancel** once. **Confirm** once on a dummy file. Show row removed, totals recomputed, `DRIVE FREE` updated. Explain **permanent, not Recycle Bin**, to reclaim space.
7. **Failure case** — if possible, delete something inaccessible or locked; show `Delete failed` + reason + row stays. Nothing crashes.
8. **App icon** — taskbar + window + `Assets/App.ico`.
9. **Docs** — `README.md`, `docs/`.

**Do not** demonstrate permanent delete on real files. Use a temp copy.

## What to point at in code

| File | What it does | Good discussion point |
|---|---|---|
| `MainWindow.xaml` | Layout matching `dev/prototype.html`; toolbar + blue loading bar; summary; `GridView`; pill share bar (`ShareWidthConverter`, no `ProgressBar`); `Delete`. | WPF XAML; styles; `↑` `UpButton`; hover `Foreground=Black` on `Refresh`. |
| `MainWindow.xaml.cs` | Owns state; `RescanAsync`; `RefreshEntries`; `UpdateSummary`; `UpdateDrive`; `DeleteEntryAsync`. | UI thread vs `Task.Run`; `ObservableCollection`; sorting; confirmation; `RecalcTotals`. |
| `DiskSpaceScanner.cs` | One recursive pass; `FolderNode` tree; `EnumerationOptions`; skip inaccessible + reparse; `CancellationToken`. | What `TotalSizeOnDisk` means; why skip symlinks/junctions; why `IgnoreInaccessible`. |
| `SizeOnDiskCalculator.cs` | **Size on disk**: `GetCompressedFileSizeW` + round up to cluster size (`GetDiskFreeSpaceW`; 4096); `RoundUpToCluster`. | Size on disk vs logical length; cluster rounding; NTFS compression/sparse; known hard-link simplification. |
| `FolderNode.cs` | `FolderNode` + `ScannedFile`. | Tree shape; `Parent`; recursive totals. |
| `DiskSpaceEntry.cs` | Bindable row + display strings. | `PercentOfTotal`; `ShareFraction`; `Type`; `SizeOnDiskDisplay`. |
| `SizeFormatter.cs` | Human-readable bytes. | 1024 vs 1000; formatting. |
| `Deleter.cs` | Permanent best-effort delete; `DeleteResult`; clear `ReadOnly`; recursive; never throws. | "delete if possible"; exceptions; no Recycle Bin. |
| `Assets/App.ico` | App + window icon. | `ApplicationIcon`, `Window.Icon`, `Resource`. |
| `DiskSpace.csproj` | `net10.0-windows`, `UseWPF`, no packages. | WPF + Windows-only. |

**Simple comments** in code explain what each type/field/method does; useful for a code walkthrough.

## Key concepts

### Size on disk vs file size
- **Logical length** (`FileInfo.Length`) vs **size on disk** (allocated). `SizeOnDiskCalculator` uses `GetCompressedFileSizeW` + **cluster rounding**. Empty = 0. Folders = sum of contents; a folder's own directory entry isn't added. See [SIZE_ON_DISK](SIZE_ON_DISK.md).

### What is taking space
- Current folder children, **largest first**. `PercentOfTotal = size*100/total`. Folders recursive. **ITEMS** recursive. **N items** current view.

### Inaccessible + links
- `IgnoreInaccessible`, per-item try/catch. **Reparse points skipped** (no loops/double count). **Hard links counted per link** (known simplification). No admin/elevation.

### Scanning
- `Task.Run`, `CancellationToken`, cancel previous. One tree per scan. No live watching; `Refresh`. `SetBusy`.

### WPF architecture
- Single window, code-behind, `ObservableCollection`, no external packages, no MVVM framework. Bindings `Name`, `SizeOnDiskDisplay`, `PercentDisplay`, `PercentOfTotal`, `ShareFraction`, etc. Pill share bar width = `ShareFraction` (0–1) × 150 px (min 8px when nonzero) via `ShareWidthConverter`; blue header loading bar (`dev/loading bar.txt` style) trickles via `DispatcherTimer` + `DoubleAnimation` during `SetBusy`. `Segoe UI` + `Segoe MDL2 Assets`. `OpenFolderDialog`. `DriveInfo`.

### Deletion safety
- Explicit `YesNo`, default `No`, `MessageBoxImage.Warning`. Permanent. Confirmation shows path + size + **cannot be undone**. **Never** auto-delete. **Refuse** scan root / current folder. Failure doesn't change list. `ReadOnly` cleared best-effort. No Recycle Bin. No Undo. See [DELETION](DELETION.md).

### Testing & quality
- `dotnet build` clean. `dotnet watch run`. No unit tests included. Core scanner/size/format are `public`. `docs`. No `TODO`/`NotImplemented`. No warnings.

## Professor questions & answers

**What's a "size on disk"?** Allocated bytes, not logical length. `GetCompressedFileSizeW` + round up to cluster size. See `SizeOnDiskCalculator`.

**How do you compute totals?** Bottom-up recursion in `DiskSpaceScanner.ScanInto`. `TotalSizeOnDisk`, `FileCount`, `FolderCount`. On delete, `RecalcTotals` up `Parent`.

**What is taking space?** Children sorted descending by `SizeOnDisk`. `PercentOfTotal`. Folders recursive.

**How is scanning kept responsive?** `Task.Run`, `CancellationToken`, `IgnoreInaccessible`, no UI updates during scan, `SetBusy`. List virtualization. `DriveInfo` after.

**What about permission errors?** `UnauthorizedAccessException`/`IOException`; `IgnoreInaccessible`; skip; don't crash. Inaccessible not shown/counted.

**Symlinks/junctions?** `FileAttributes.ReparsePoint` skipped. No loops/double count. Not followed. On delete, cleanup skips reparse; `Directory.Delete` doesn't follow targets. Hard links not de-duplicated.

**Hard links?** Counted per link. Not by file index. Known simplification.

**Deletion safety?** Confirmation, default No, cannot-undo, permanent, refuse root/current, `try/catch`, `DeleteResult`, read-only cleared, no auto. Not Recycle Bin. See `Deleter`. Only deletes what user confirms.

**Permanent vs Recycle Bin?** Permanent to reclaim space. Explicit confirmation instead. Documented. No Recycle Bin mode.

**Up arrow?** `↑` returns to `_current.Parent`; disabled at scan root. `Browse…`, `Refresh`, double-click still. Can't go above scan root. Parent also used for totals.

**Refresh hover?** `IsMouseOver` → `Foreground=Black`. (Currently hover background lightens.)

**App icon?** `Assets/App.ico`, `ApplicationIcon`, `Window.Icon`, `Resource`. Proper `.ico`. 

**MVVM?** Simple app: code-behind + `ObservableCollection`. Trade-off. Logic separated (`DiskSpaceScanner`, `SizeOnDiskCalculator`, `Deleter`). Could refactor to MVVM.

**.NET/WPF?** `net10.0-windows`, WPF, `Microsoft.WindowsDesktop.App`, no packages. Windows only. `dotnet 10`. 

**Testing?** `dotnet build`. `dotnet watch`. Manual safe-demo. Public APIs. No test project. Could add xUnit for `RoundUpToCluster`, `SizeFormatter`, scanner on temp tree, `Deleter` on temp, refusal. Could test `RecalcTotals`. 

**Performance?** O(n) scan; recursive tree in memory; `IgnoreInaccessible`; reparse skip; `CancellationToken`; background; WPF virtualization. Large drives slower; no streaming. `GetCompressedFileSizeW` per file. Could optimize but keep simple. 

**Why no `Recycle Bin`?** Purpose = reclaim space. Confirmation. 

**What happens if a file is in use?** `IOException`; `Delete failed`; row stays. 

**What happens if root is inaccessible?** scanner returns empty; drive info independent; nothing fatal. 

**Known limitations?** below.

## Limitations

- Windows-only; no live updating; no Recycle Bin; no admin; no undo; hard links counted per link; reparse points skipped; folder's own directory entry not counted; no streaming for huge drives; no MVVM; no tests; no settings; pill share bar sized via `ShareWidthConverter` (not `ProgressBar`/`PART_Indicator`) + blue header loading bar during busy work. 
- `Directory.Delete(recursive)` can fail if child inaccessible/locked; reported. 
- No `CancellationToken` exposed in UI for cancel; rescan cancels previous. 
- No live `FileSystemWatcher`. 
- `DRIVE FREE/USED` whole volume; `SIZE ON DISK` current folder. 
- Size on disk is best-effort via `GetCompressedFileSizeW` + cluster rounding; falls back to logical length. 

## Student prep checklist

- [ ] `dotnet build` clean; `dotnet watch run`.
- [ ] Know the safe demo folder; **never** delete real files; **cancel** once + **confirm** once on dummy.
- [ ] Explain size on disk vs file size; cluster; `GetCompressedFileSizeW`.
- [ ] Explain recursion + totals; sorted; `PercentOfTotal`; `DriveInfo`.
- [ ] Explain reparse/inaccessible; hard-link simplification.
- [ ] Explain deletion safety; permanent; confirm; refuse root; `Deleter`.
- [ ] Locate `MainWindow`, `DiskSpaceScanner`, `SizeOnDiskCalculator`, `Deleter`, `FolderNode`, `DiskSpaceEntry`, `SizeFormatter`, `App.ico`, `DiskSpace.csproj`.
- [ ] Know `↑` up-arrow + refresh hover; no MVVM; no packages; `dotnet watch`.
- [ ] Know `README` + `docs` + `DISCUSSION_GUIDE`. 

## Honest reporting

State what works, what's not implemented, and known simplifications. If you didn't test something, say so. Deletion is permanent. `dev/` prototype is gitignored, not shipped. This app was built to match `dev/prototype.html`; later changes (`↑` up-arrow, icon) are reflected in `docs`.
