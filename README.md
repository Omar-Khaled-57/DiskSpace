# DiskSpace

A **simple WPF app** (.NET 10, Windows) that shows a folder's **size on disk** and **what is taking that space**, with the ability to **delete items if possible**.

- Pick any folder or drive (`Browse…`); it scans recursively off the UI thread.
- Children are sorted by size with a proportional **share** bar and **%** of the total.
- Double-click a folder to drill in.
- `Refresh` rescans; `Browse…` picks a new root.
- `Delete` on any row deletes a file/folder **permanently** after a confirmation; failures are reported, not fatal. See [Deletion](docs/DELETION.md).

> **Size on disk** = allocated bytes, not just logical length. See [Size on disk](docs/SIZE_ON_DISK.md).

## Requirements

- Windows 10/11
- [.NET 10 SDK](https://dotnet.microsoft.com/download) (`net10.0-windows`, WPF `Microsoft.WindowsDesktop.App`)
- No external NuGet packages

## Run

From `Piss/`:

```powershell
dotnet run --project app/DiskSpace.csproj
```

## Watch (rebuild + restart on changes)

```powershell
dotnet watch run --project app/DiskSpace.csproj
```

(If you `cd app`, use `dotnet watch run`.)

## Build

```powershell
dotnet build app/DiskSpace.csproj -c Release
```

## Layout

```
Piss/
  app/                 WPF project (DiskSpace, net10.0-windows, UseWPF)
    MainWindow.xaml(.cs)
    DiskSpaceScanner.cs
    SizeOnDiskCalculator.cs
    DiskSpaceEntry.cs
    FolderNode.cs
    SizeFormatter.cs
    Deleter.cs
    Assets/App.ico     application + window icon
    DiskSpace.csproj
  docs/                documentation (this folder)
  dev/                 gitignored planning + HTML prototype (not shipped)
    PLAN.md
    prototype.html
  .gitignore           ignores dev/, bin/, obj/, ...
  README.md
```

## Visual design

The UI matches the standalone prototype in `dev/prototype.html` (gitignored): same layout, columns, colors, labels, share bars, and `Delete` buttons. `dev/` is planning scratch, not part of the app.

## Docs

- [User guide](docs/USER_GUIDE.md)
- [Architecture](docs/ARCHITECTURE.md)
- [Development](docs/DEVELOPMENT.md)
- [Size on disk](docs/SIZE_ON_DISK.md)
- [Deletion safety](docs/DELETION.md)
- [Discussion & demo guide](docs/DISCUSSION_GUIDE.md)
- [Docs index](docs/README.md)

## License

Not specified.
