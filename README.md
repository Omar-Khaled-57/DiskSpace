# <img src="Assets/App.png" alt="" width="48" align="center"> DiskSpace

<p>
  <strong>A fast, focused disk usage explorer for Windows.</strong><br>
  Find out what is taking space on your drive and remove unwanted items safely.
</p>

<p>
  <img src="https://img.shields.io/badge/platform-Windows-2563EB?style=flat-square" alt="Platform: Windows">
  <img src="https://img.shields.io/badge/.NET-10-512BD4?style=flat-square" alt=".NET 10">
  <img src="https://img.shields.io/badge/UI-WPF-0078D4?style=flat-square" alt="WPF">
</p>

<p align="center">
  <img src="Assets/DiskSpace Windows Explorer Banner.png" alt="DiskSpace banner" width="100%" style="border-radius: 12px;">
</p>

## What it does

| | |
| --- | --- |
| **Scan recursively** | Choose any folder or drive and scan it without blocking the interface |
| **See real disk usage** | Display allocated size on disk, including cluster rounding and NTFS compression where supported |
| **Spot large items** | Sort children by size with a share bar and percentage of the parent |
| **Navigate quickly** | Double-click folders to drill in, or use the Up button to move back |
| **Delete safely** | Permanently delete a file or folder only after an explicit confirmation |
| **Refresh anytime** | Rescan the current folder with one click |

<p align="center">
  <img src="Assets/screenshot .png" alt="DiskSpace application screenshot" width="100%" style="border-radius: 8px;">
</p>

> [!NOTE]
> **Size on disk** means allocated bytes, not just the logical file length. See [Size on disk](docs/SIZE_ON_DISK.md).

## Requirements

- Windows 10 or Windows 11
- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- WPF workload support for `net10.0-windows`

## Run

```powershell
dotnet run --project DiskSpace.csproj
```

## Watch for changes

```powershell
dotnet watch run --project DiskSpace.csproj
```

## Build

```powershell
dotnet build DiskSpace.csproj -c Release
```

## Installer

**DiskSpace 0.0.1** ships as a per-user Windows installer (**Inno Setup 6**, no admin
rights required). The installer bundles a self-contained .NET 10 runtime, installs to
`%LOCALAPPDATA%\Programs\DiskSpace`, adds Start-Menu (+ optional Desktop) shortcuts,
and registers an uninstaller (`DiskSpace` in Apps & Features).

Build it:

```powershell
# one-time: winget install JRSoftware.InnoSetup
pwsh installer/build-installer.ps1            # -> dist/DiskSpace-0.0.1-Setup.exe
```

`installer/build-installer.ps1` runs `dotnet publish` (self-contained `win-x64` ->
`artifacts/publish`) then compiles `installer/DiskSpace.iss`. Pass `-Version 0.0.1`
or `-SelfContained:$false` (smaller installer; needs the .NET 10 **Desktop Runtime**
on the target machine). Release artifact: `dist/DiskSpace-0.0.1-Setup.exe`.

## Project layout

```text
DiskSpace/
├── Assets/
│   ├── App.ico
│   ├── App.png
│   ├── DiskSpace Windows Explorer Banner.png   (README header)
│   ├── DiskSpace-poster.png                     (LinkedIn poster)
│   ├── DiskSpace Windows Storage Explorer.png   (4:3 portfolio image)
│   └── screenshot .png                          (in-app screenshot)
├── MainWindow.xaml(.cs)
├── DiskSpaceScanner.cs
├── SizeOnDiskCalculator.cs
├── DiskSpaceEntry.cs
├── FolderNode.cs
├── SizeFormatter.cs
├── Deleter.cs
├── DiskSpace.csproj
├── installer/          Inno Setup installer (DiskSpace.iss + build-installer.ps1) — release 0.0.1
├── dist/               built installer (DiskSpace-0.0.1-Setup.exe)
└── docs/
```

## Deleting items

DiskSpace uses permanent deletion, not the Recycle Bin. Before deleting a file or folder, the app asks for confirmation and clearly warns that the action cannot be undone.

The app refuses to delete the scan root itself, and failures such as permission or file-lock errors are reported without crashing or removing the row.

Read [Deletion safety](docs/DELETION.md) before testing this feature.

## Media

The same artwork is available in three versions: the 3:1 header above (`Assets/DiskSpace Windows Explorer Banner.png`), the square LinkedIn poster below (`Assets/DiskSpace-poster.png`), and a 4:3 version (`Assets/DiskSpace Windows Storage Explorer.png`) used in the portfolio entry.

<p align="center">
  <img src="Assets/DiskSpace-poster.png" alt="DiskSpace LinkedIn poster" width="420" style="border-radius: 12px;">
</p>

## Documentation

- [User guide](docs/USER_GUIDE.md)
- [Architecture](docs/ARCHITECTURE.md)
- [Development](docs/DEVELOPMENT.md)
- [Size on disk](docs/SIZE_ON_DISK.md)
- [Deletion safety](docs/DELETION.md)
- [Discussion & demo guide](docs/DISCUSSION_GUIDE.md)
- [Documentation index](docs/README.md)

## License

Not specified.
