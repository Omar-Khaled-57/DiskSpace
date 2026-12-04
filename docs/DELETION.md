# Deletion safety

## Behavior

Clicking **Delete** on a row:

1. **Refuses** if target == scan root or current folder. (No partial root deletion.)
2. **Confirmation** `MessageBox` `YesNo`, default `No`, `MessageBoxImage.Warning`. Shows kind, name, full path, size on disk, **"This cannot be undone."** Only `Yes` proceeds.
3. **Permanent delete**, **not Recycle Bin**, so space is actually reclaimed:
   - file: clear `ReadOnly`, `File.Delete`.
   - folder: clear `ReadOnly` on folder + descendants (skipping reparse points), `Directory.Delete(path, recursive: true)`.
4. Runs on a background task. `SetBusy` "Deleting…" + disable `Browse…`/`Refresh`.
5. **If already removed**: success ("Already removed.").
6. **On failure**: `DeleteResult.Success=false` + message; `MessageBox` error; **row stays**; totals not changed. Never crashes.
7. **On success**: remove child from in-memory tree; `RecalcTotals(_current)` up `Parent` chain; `RefreshEntries`; `UpdateDrive`. Status `Deleted. Reclaimed X.`

## What can fail ("if possible")

`Deleter.Delete` never throws; returns `DeleteResult`. Caught:

- `UnauthorizedAccessException` ("Access denied.")
- `IOException` (in use, non-empty, I/O)
- `InvalidOperationException`
- `NotSupportedException`
- `System.Security.SecurityException`
- any `Exception`

`ClearReadOnly` / `ClearReadOnlyRecursive` are best-effort; failures ignored. `ReadOnly` is cleared where possible. Files locked by another process, system/protected items, insufficient permissions, or reparse-point oddities → reported, not forced. No admin/elevation; no `Recycle Bin` fallback; no forceful kill of locking processes.

## Not done

- No auto-delete. No delete of scan root / current folder. No deleting items in `dev/`. No shell `DEL`. No `Shift+Delete` permanent-bypass shortcut. No Undo/Redo. No Recycle Bin mode.

## Policy fit

- Confirmation + explicit "cannot be undone" + clear scope satisfies human-in-the-loop for a hard-to-undo action.
- **Permanent + confirmation** chosen over Recycle Bin because the app's purpose is reclaiming disk space; user explicitly asks to delete. Nothing happens without explicit `Yes`.
- Only what the user asks; refuse root/current.

## Note

`Directory.Delete(recursive: true)` on .NET does not follow reparse-point symlinks to delete targets; but a directory containing an inaccessible child can still throw `IOException`/`UnauthorizedAccessException`, reported.
