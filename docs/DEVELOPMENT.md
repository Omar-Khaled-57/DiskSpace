# Development

## Requirements

- Windows 10/11
- .NET 10 SDK
- WPF `Microsoft.WindowsDesktop.App`
- No external NuGet packages

## Build

```powershell
dotnet build DiskSpace.csproj -c Debug
dotnet build DiskSpace.csproj -c Release
```

Output: `bin/{Debug,Release}/net10.0-windows/DiskSpace.dll`. `Assets/App.ico` is embedded as `ApplicationIcon` + `Window.Icon` and added as a `Resource`.

## Run

```powershell
dotnet run --project DiskSpace.csproj
```

## Watch

```powershell
dotnet watch run --project DiskSpace.csproj
```

.NET Hot Reload applies where WPF supports it; otherwise it rebuilds + restarts.

## Layout

- `DiskSpace/` (repo root) — WPF project (`DiskSpace.csproj`, `*.xaml(.cs)`, `*.cs`).
- `docs/` — this documentation.
- `installer/` — Inno Setup installer (`DiskSpace.iss`, `build-installer.ps1`). Release **0.0.1**.
- `dist/` — built installer output (`DiskSpace-0.0.1-Setup.exe`); committed for the release.
- `artifacts/` — `dotnet publish` staging (`artifacts/publish`); **gitignored**.
- `dev/` — **gitignored** planning + HTML prototype (`dev/PLAN.md`, `dev/prototype.html`). Not shipped.
- `.gitignore` — `dev/`, `bin/`, `obj/`, `out/`, `artifacts/`, `.vs`, etc.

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

`Assets/App.ico`. Set `<ApplicationIcon>Assets\App.ico</ApplicationIcon>`. `Window.Icon="pack://application:,,,/Assets/App.ico"`. Resource include. If replacing, supply a valid `.ico`.
