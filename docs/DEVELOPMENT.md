# Development

## Requirements

- Windows 10/11
- .NET 10 SDK
- WPF `Microsoft.WindowsDesktop.App`
- No external NuGet packages

## Build

```powershell
dotnet build app/DiskSpace.csproj -c Debug
dotnet build app/DiskSpace.csproj -c Release
```

Output: `app/bin/{Debug,Release}/net10.0-windows/DiskSpace.dll`. `app/Assets/App.ico` is embedded as `ApplicationIcon` + `Window.Icon` and added as a `Resource`.

## Run

```powershell
dotnet run --project app/DiskSpace.csproj
```

## Watch

```powershell
dotnet watch run --project app/DiskSpace.csproj
```

Or `cd app` then `dotnet watch run`. .NET Hot Reload applies where WPF supports it; otherwise it rebuilds + restarts.

## Layout

- `app/` — WPF project.
- `docs/` — this documentation.
- `dev/` — **gitignored** planning + HTML prototype (`dev/PLAN.md`, `dev/prototype.html`). Not shipped.
- `.gitignore` — `dev/`, `bin/`, `obj/`, `.vs`, etc.

## Conventions

- Keep design matching `dev/prototype.html`.
- Nullable enabled; no warnings as errors currently. Prefer `required`, `record` where apt.
- New scanning/deletion logic in `DiskSpaceScanner` / `SizeOnDiskCalculator` / `Deleter`, not in `MainWindow`.
- No external packages.
- Don't auto-delete; always confirm. Don't delete scan root/current folder. Catch filesystem exceptions; report.

## Verify scanning

`DiskSpaceScanner`, `SizeOnDiskCalculator`, `SizeFormatter` are public; can be referenced from a small console `net10.0-windows` project to verify totals on a known temp tree. No unit-test project is included to keep it simple.

## Installer

A per-user Windows installer (**Inno Setup 6**) is built with `installer/build-installer.ps1`
(→ `dist/DiskSpace-0.0.1-Setup.exe`); script `installer/DiskSpace.iss`. Requires Inno Setup
6 (`winget install JRSoftware.InnoSetup`). Version **0.0.1** is set in `DiskSpace.csproj`
(`<Version>`) and stamped onto the app + installer. Working output `artifacts/` is
gitignored; `dist/` holds the built installer. See `README.md` → *Installer*.

## App icon

`app/Assets/App.ico`. Set `<ApplicationIcon>Assets\App.ico</ApplicationIcon>`. `Window.Icon="pack://application:,,,/Assets/App.ico"`. Resource include. If replacing, supply a valid `.ico`.
