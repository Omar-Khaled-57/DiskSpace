# User guide

## Window

```
Toolbar:    [path…] [Browse…] [Refresh]              Total size on disk: X
Summary:    [SIZE ON DISK] [DRIVE FREE] [DRIVE USED] [ITEMS]
List:       NAME | TYPE | SIZE ON DISK | % | SHARE | MODIFIED | Delete
Status:     N items · last scanned …                 message
```

On launch it scans your user profile. On Windows, a `Scanning…` message shows while it works.

![DiskSpace interface overview](../Assets/DiskSpace Windows Storage Explorer.png)

## Choosing a folder

- **Browse…** opens a folder picker; pick a folder or drive root (e.g. `C:\`). The app rescans it.
- **Refresh** rescans the current scan root.
- The read-only path box shows the current scan root. The current folder can change by drilling in (it stays under the scan root).

## Reading the list

- One row per child of the current folder: folders and files.
- **SIZE ON DISK** is allocated size; folders are recursive totals. See [Size on disk](SIZE_ON_DISK.md).
- Sorted **largest first**; tie-break alphabetically.
- **%** and **SHARE** bar are the child's share of the current folder's total size on disk. A tiny file in a huge folder shows `0.0%`.
- **TYPE**: `Folder`, or a file's extension uppercased (`PNG`, `MD`), or `File`.
- **MODIFIED**: last write time (`yyyy-MM-dd HH:mm`).
- `N items` in the status bar counts rows in the current view; **ITEMS** counts files + folders recursively under the current folder.
- **DRIVE FREE / DRIVE USED** are for the volume of the scan root. Free space updates after deletions.
- Inaccessible items are skipped; they don't appear and don't count. There is no "inaccessible" row.

## Navigating

- **Double-click** a folder to drill into it.
- **↑ Up** goes to the parent folder; it is disabled at the scan root. **Browse…** changes root; **Refresh** rescans.

## Deleting

- Click **Delete** on a row. See [Deletion safety](DELETION.md).
- A confirmation shows the name, full path, size on disk, and **"This cannot be undone."** Choose **Yes** to proceed.
- Permanent delete (not Recycle Bin) so space is reclaimed. On success the row is removed, totals recomputed, and drive free space refreshed. On failure a message shows the reason and the row stays.
- You cannot delete the scan root or the current folder.

## Not supported

- No live updating; use **Refresh**.
- No Recycle Bin mode.
- No admin/elevation prompt; inaccessible items are skipped + reported on delete.
