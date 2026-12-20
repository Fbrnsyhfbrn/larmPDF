# v0.5.2 note

Installation is unchanged: close CorelDRAW and run INSTALL.bat. The two import layouts appear together under CONVERT + IMPORT in the Docker after updating. Do not deploy an old cached payload using RETRY-DEPLOY.bat.

## v0.5.1 — Smart Vector (experimental)

Same controls as v0.5.0. The existing vector button now attempts isolated masked-image recovery after SVG normalization. Safe single-image branches are rendered with transparency at the selected DPI or higher based on embedded image pixel dimensions and queried visual bounds, cropped to alpha bounds, and embedded in the SVG at their original page coordinates and stacking position. The original SVG and transparent PNG intermediates are retained. Other vector artwork and ordinary embedded images remain unchanged. Unsupported or failed branches retain their original representation. DPI is now used for vector image recovery, not vector paths. This is not general PDF object reconstruction, background removal, or a guarantee of original resolution or visual equivalence. CorelDRAW SVG import and CMYK conversion still require target-machine visual testing. No new dependencies or controls.

# v0.5.0 update
Close CorelDRAW and run INSTALL.bat to rebuild the Docker. Use Inkscape 1.4 or later for the clone normalization action. No new dependency. Auto CMYK is enabled by default; uncheck before importing if RGB is desired. Convert Only retains original PNG output.

## v0.4.9 — SVG vector route

Uses installed Inkscape x64 (1.4 tested on Linux) with Poppler PDF import, plain SVG and text-to-path. INSTALL.bat offers optional dependency installation through WinGet; VECTOR-REQUIREMENTS.bat installs it separately. Manual: https://inkscape.org/release/ (default install directory). SVG files retained for manual Ctrl+I. No silent PNG fallback. Windows build and Corel SVG import not tested. Prior notes below describe earlier releases.

# Manual installation — Windows x64 / multi-version CorelDRAW

## 1. Install prerequisites manually
- Install and activate the intended CorelDRAW x64 version from Corel. Ensure `CorelDRW.exe`, `Corel.Interop.VGCore.dll` and `VGCoreAuto.tlb` exist in the installation tree. Do not copy them from another version.
- Install .NET Framework 4.8 or later if missing: https://dotnet.microsoft.com/en-us/download/dotnet-framework/net48
- Install the **x64 .NET 8 SDK**, not just the runtime: https://dotnet.microsoft.com/en-us/download/dotnet/8.0
- Install Visual Studio 2022 Build Tools: https://visualstudio.microsoft.com/downloads/ (Tools for Visual Studio). In Visual Studio Installer choose Desktop development with C++, MSVC v143 x64/x86 tools and a Windows 10 or 11 SDK. If already installed, use Modify.
- Optional for automatic installation: Microsoft App Installer / WinGet: https://learn.microsoft.com/en-us/windows/package-manager/winget/
- Restart manually if a prerequisite requests it. Close all CorelDRAW windows.

## 2. Verify and build
Open 64-bit Windows PowerShell in the extracted package directory:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\requirements.ps1 -CheckOnly
dotnet --list-sdks
powershell -NoProfile -ExecutionPolicy Bypass -File .\install-all.ps1
```

The installer skips healthy prerequisites. NuGet downloads PDFium package `bblanchon.PDFium.Win32` version `158.0.8111` automatically. Do not install Python or manually copy random PDFium DLLs.

For non-default CorelDRAW paths, specify the actual Programs64 directory, e.g.:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\install.ps1 -CorelPrograms 'D:\Corel\CorelDRAW Graphics Suite\27\Programs64'
```

Approve UAC and backup prompts. `ExecutionPolicy Bypass` applies only to the launched process; no permanent policy change is required.

## 3. Manual deployment of a verified build
Only if a successful build exists: locate its `payload` folder under `%LOCALAPPDATA%\larmPDF\addon-build-*`. Confirm `payload/target.json` matches the intended CorelDRAW installation and that `fixture-report.txt` in the parent begins with `OK`. Open elevated PowerShell **after closing CorelDRAW** and invoke the deployment-only mode with actual paths:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\install.ps1 -Deploy -CorelPrograms 'C:\Program Files\Corel\CorelDRAW Graphics Suite\27\Programs64' -Payload 'C:\actual\build\payload'
```

The payload must contain `larmPDF.cpg`, `larmPDF.Addon.dll`, `Coreldrw.addon`, `AppUI.xslt`, `UserUI.xslt`, and the complete `engine` directory with `larmPDF.RenderWorker.exe`. Do not overwrite JXL Novorius or copy just one DLL. Prior larmPDF folders are backed up outside Addons.

## 4. Test
Open CorelDRAW; check Docker startup log, then test Convert Only, single-page import, mixed-size multi-page import, and your large PDF at the desired DPI. Check page count, bitmap placement and physical page dimensions.

## 5. Troubleshooting
- SDK missing: install x64 SDK 8 and reopen the terminal.
- C++ probe fails: modify Visual Studio installation to include the Windows SDK and C++ x64 tools.
- Framework missing: install/repair .NET Framework 4.8; restart if prompted.
- NuGet blocked: restore internet access to nuget.org; do not disable certificate verification.
- Deployment failure: close CorelDRAW, inspect installer transcript, then retry a verified payload using `RETRY-DEPLOY.bat`.
- Sidebar missing: run `CHECK.bat`; inspect startup.log and addon.log.
- Large bitmap failure: actual allocation/encoder limits still apply; no automatic DPI reduction.
- Remove: close CorelDRAW and run `UNINSTALL.bat`. Shared SDKs, outputs and backups are not intentionally removed.

## Status
Manual instructions match the source installer. Multi-version and dependency setup have not been executed on a Windows target. Microsoft tools may require UAC, licensing acceptance or a restart; no forced restart is issued.

## v0.4.7 vector update
Run INSTALL.bat to rebuild both host and worker. Do not deploy an old payload. No additional vector dependency is required; the installed CorelDRAW PDF filter is used.

## v0.4.8 update
Run INSTALL.bat after closing CorelDRAW. Use Import PDF as editable vector. Choose page 1 per extracted PDF when prompted. If ImportEx fails, test the original PDF via Ctrl+I in a blank document and retain addon.log. Do not use RETRY-DEPLOY to apply new source.
