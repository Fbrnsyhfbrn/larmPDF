# larmPDF v0.5.3

**PDF to PNG, directly into CorelDRAW.**

larmPDF is an independent native Docker add-on for **CorelDRAW on Windows x64**. It converts PDF pages into verified PNG files and can import them into CorelDRAW as editable bitmap objects. It also provides an experimental editable-vector import route.

This README follows the multi-version installation and compatibility-documentation style used by [NovoriusRebound](https://github.com/Fbrnsyhfbrn/NovoriusRebound). It documents the actual files and installer behavior in the `larmPDF-v0.5.3` source archive.

> **Validation notice:** the package contains source-level checks, fixtures and smoke tests, but the v0.5.3 Windows build, installer execution and CorelDRAW runtime behavior have not been validated in the packaging environment. CorelDRAW 2026 is the reported working baseline from an earlier release; that report is not certification of every v0.5.3 feature. See [VALIDATION.md](VALIDATION.md).

---

## Features

### PDF conversion

- Browse for a PDF file and render its pages using PDFium.
- Set a positive integer rendering DPI (default: **300 DPI**).
- Render pages individually and verify generated PNG output.
- Preserve each PDF page's physical dimensions and aspect ratio in the conversion workflow.
- Convert Only exports PNG files without importing artwork into CorelDRAW.
- Session output includes generated PNG files and a manifest.

### Convert + Import modes

The Docker provides two import layouts:

| Mode | Behavior |
|---|---|
| **Auto Paging** | Maps PDF page 1 to CorelDRAW page 1, PDF page 2 to CorelDRAW page 2, and so on. |
| **Convert as Canvas** | Places every PDF page as a separate bitmap on the currently active CorelDRAW page and layer. Objects are centered and stacked while retaining their PDF physical dimensions and aspect ratios. It does not create a document or page, resize the current page, or use the Append option. Open a document before using this mode. |

Existing artwork is intended to remain untouched. In Canvas mode, the active page is resolved after rendering; switching documents during rendering aborts the import safely while retaining rendered PNGs. If the active layer is hidden, locked or otherwise unsuitable, larmPDF looks for an existing visible editable artwork layer on that page. If none is available, it stops and reports the issue.

### Other controls

- **Auto CMYK:** enabled by default when the Docker loads. Applies to newly imported CorelDRAW objects. It does not convert PNG files or Convert Only output. Actual appearance depends on CorelDRAW color management; complex fills, effects and special inks may need manual inspection.
- **Append to active document:** available for supported import workflows. The user is asked to confirm before appending. Canvas mode ignores this option.
- **Import PDF as editable vector…:** a separate experimental route using the installed CorelDRAW PDF import filter. It is not a full PDF reconstruction engine. Scanned content remains bitmap, and fonts, clipping, transparency, placement and visual fidelity must be checked manually.
- **Output folder shortcut:** opens the session output location.
- **Terminal / diagnostic log:** reports conversion and import activity. Clearing the visible terminal does not erase the saved log.

### Experimental vector import

The vector route extracts PDF pages for individual import, checks page geometry and object results, and uses CorelDRAW's PDF filter. It may prompt for import options such as page and text handling. PDF features may not survive extraction or import exactly. Review the resulting artwork before production or print. There is no automatic raster fallback when vector import fails.

The v0.5.1 Smart Vector update also attempts isolated recovery of certain masked-image branches during SVG normalization. This is a limited recovery path, not general object reconstruction, background removal or a guarantee of original resolution or visual equivalence.

---

## Compatibility

### Supported platform

- **Operating system:** Windows x64.
- **Host application:** installed, licensed CorelDRAW x64.
- **Architecture:** 64-bit only. 32-bit CorelDRAW, ARM64 and macOS are out of scope.
- **Version selection:** the installer discovers installed CorelDRAW x64 targets and builds a separate add-on payload against each selected installation's own interop assembly and type library. There is no hardcoded CorelDRAW major-version allowlist.

### CorelDRAW version matrix

The following versions are **intended evaluation targets**, not a claim that every version has passed runtime testing. Discovery and successful compilation alone do not prove that the Docker loads or that PDF import works correctly in that release.

| CorelDRAW release | Executable major | Compatibility status |
|---|---:|---|
| CorelDRAW 2026 | 27 | Reported working baseline on an earlier larmPDF release; v0.5.3 features still require target-machine validation |
| CorelDRAW 2025 | 26 | Evaluation target; runtime not certified |
| CorelDRAW 2024 | 25 | Evaluation target; runtime not certified |
| CorelDRAW 2023 | 24 | Evaluation target; runtime not certified |
| CorelDRAW 2022 | 24* | Evaluation target; runtime not certified |
| CorelDRAW 2021 | 23 | Evaluation target; runtime not certified |
| CorelDRAW 2020 | 22 | Evaluation target; runtime not certified |
| CorelDRAW 2019 | 21 | Evaluation target; runtime not certified |
| CorelDRAW 2018 | 20 | Evaluation target; runtime not certified |
| Earlier releases | — | Not listed as supported targets; use only for controlled experiments if discovery and SDK checks succeed |

\* CorelDRAW product-year and executable/file-version numbering can vary by edition/build. The installer uses the detected executable and matching SDK files, not this table, to identify a target. Confirm the version shown by the installer before proceeding.

**Important:** larmPDF does not promise compatibility solely because an installation appears in the detected list. Some releases may expose different SDK APIs, type-library behavior or Docker menu identifiers. Test each target independently.

---

## Requirements

| Requirement | Purpose |
|---|---|
| Windows x64 and 64-bit Windows PowerShell 5.1 | Installer, discovery and native host build |
| CorelDRAW x64 | Host application and version-specific VGCore SDK files |
| .NET Framework 4.8 or later | WPF Docker build/runtime |
| .NET 8 SDK x64 | Render worker build and smoke tests |
| Visual Studio 2022 Build Tools | MSVC x64 compiler and Windows SDK for native CPG build |
| Internet access to NuGet | Restore the pinned PDFium package |
| WinGet / Microsoft App Installer | Optional automated installation of missing Microsoft build prerequisites |

The installer checks for the required Microsoft components and can offer to install missing prerequisites. UAC approval, several GB of free disk space, internet access and a manual Windows restart may be required. CorelDRAW itself is **not** installed by larmPDF.

No Python, Git, browser automation or separate PDF utility is required for normal installation. The render worker is published self-contained.

---

## Installation

### Automatic multi-version installation

1. Install and activate the intended **CorelDRAW x64** version from Corel.
2. Close every running CorelDRAW instance.
3. Extract the complete `larmPDF-v0.5.3` archive to a local folder. Do not run the installer from inside the ZIP.
4. Run **`INSTALL.bat`**.
5. The installer scans for CorelDRAW x64 installations and displays the detected targets with their version and installation path.
6. At the installation request prompt, choose:
   - a number to install one detected version;
   - comma-separated numbers to install multiple selected versions;
   - **A** to install on all detected versions;
   - **Q** to cancel.
7. The prerequisite checker runs once. If required Microsoft components are missing, the installer asks permission before attempting to install them.
8. For each selected CorelDRAW target, larmPDF builds a separate host and worker against that installation's SDK files, runs its build/smoke checks and deploys the resulting payload only when the checks succeed.
9. Approve the backup and Windows UAC prompts when shown. Existing larmPDF files are preserved in a backup folder before replacement.
10. When deployment completes, launch the selected CorelDRAW version and look for **larmPDF** in the Docker/sidebar area or under **Window > Dockers**.

One target's build/deployment failure is reported in the final results and does not prevent the installer from attempting the remaining selected targets.

### Prerequisite utilities

| File | Purpose |
|---|---|
| `CHECK-REQUIREMENTS.bat` | Checks required build prerequisites without installing them |
| `REQUIREMENTS.bat` | Runs the prerequisite installation/check workflow |
| `CHECK.bat` | Checks add-on deployment/startup diagnostics |
| `RETRY-DEPLOY.bat` | Retries deployment of an already-built payload; it does not rebuild changed source code |
| `UNINSTALL.bat` | Removes larmPDF from discovered CorelDRAW installations |

If an installer requests a restart, restart Windows manually and run `INSTALL.bat` again. The installer does not force a restart.

### Custom CorelDRAW installation path

If CorelDRAW is installed in a non-standard directory, open 64-bit PowerShell in the extracted project folder and pass the actual `Programs64` directory:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\install.ps1 -CorelPrograms 'D:\Corel\CorelDRAW Graphics Suite\27\Programs64'
```

Use the path containing `CorelDRW.exe`, `Corel.Interop.VGCore.dll` and the matching `VGCoreAuto.tlb` in its installation tree. Do not copy SDK files from another CorelDRAW release.

### Manual prerequisites

If automatic setup is unavailable, install these components manually:

1. **.NET Framework 4.8 or later:** https://dotnet.microsoft.com/en-us/download/dotnet-framework/net48
2. **.NET 8 SDK x64:** https://dotnet.microsoft.com/en-us/download/dotnet/8.0
3. **Visual Studio 2022 Build Tools:** https://visualstudio.microsoft.com/downloads/ . Select *Desktop development with C++*, MSVC x64/x86 build tools and a Windows 10 or 11 SDK.
4. **Microsoft App Installer / WinGet** (optional): https://learn.microsoft.com/en-us/windows/package-manager/winget/

Then verify and install:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\requirements.ps1 -CheckOnly
dotnet --list-sdks
powershell -NoProfile -ExecutionPolicy Bypass -File .\install-all.ps1
```

`ExecutionPolicy Bypass` applies to the launched PowerShell process only; it does not permanently change the machine's execution policy.

---

## First launch and usage

1. Open CorelDRAW after installation.
2. Open the **larmPDF** Docker from the sidebar or **Window > Dockers** if it did not open automatically.
3. Choose **Browse PDF…** and select a PDF file.
4. Set the desired **Rendering DPI**. The default is 300. DPI changes raster pixel dimensions, not the PDF page's physical dimensions.
5. Choose a workflow:
   - **Convert + Import / Auto Paging** to map PDF pages to separate CorelDRAW pages;
   - **Convert as Canvas** to stack individual page bitmaps on the active page and layer of an already-open document;
   - **Convert Only** to generate PNG files without importing them into CorelDRAW;
   - **Import PDF as editable vector…** to try the experimental vector route.
6. Enable or disable **Auto CMYK** as needed. Remember that it affects imported CorelDRAW objects, not the PNG files created by Convert Only.
7. If using a supported append workflow, enable **Append to active document** and confirm the prompt.
8. Inspect the resulting pages, object count, placement, transparency and colors before saving or printing.

For Canvas mode, open the destination document first. Append is ignored in this mode. The existing page is not resized and no new document/page is created.

---

## Output and diagnostics

| Location | Contents |
|---|---|
| `%LOCALAPPDATA%\larmPDF\output\session-*\` | Rendered PNG pages, `manifest.json`, and `corel-import.log` when importing |
| `%LOCALAPPDATA%\larmPDF\logs\` | Installer, prerequisite and worker logs |
| `%LOCALAPPDATA%\larmPDF\startup.log` | Native host startup diagnostics |
| `%LOCALAPPDATA%\larmPDF\addon.log` | Docker/add-on activity history |
| `%LOCALAPPDATA%\larmPDF\addon-build-*\` | Build output and deployment payloads |
| `Programs64\larmPDF-backups\` | Previous installation backups |

Use `CHECK.bat` if the Docker does not appear. Review the startup and add-on logs before reinstalling. Logs may contain local file names and paths; inspect them before sharing publicly.

PDF processing is local. Output files and diagnostic logs are not automatically uploaded.

---

## Upgrade and uninstall

### Upgrade

1. Close all CorelDRAW instances.
2. Extract the new complete source archive to a local folder.
3. Run `INSTALL.bat` and select the target version(s) again.
4. Allow the installer to back up the existing larmPDF installation before deployment.
5. Reopen CorelDRAW and verify the Docker and the workflows you use.

Run `INSTALL.bat` for new source changes. **Do not use `RETRY-DEPLOY.bat` to apply new code**; it is intended only to redeploy an already-built payload that matches the selected target fingerprint.

### Uninstall

Close all CorelDRAW instances and run **`UNINSTALL.bat`**. The uninstaller removes the larmPDF add-on from detected targets. Shared Microsoft build tools, generated output, and preserved backups are not intentionally removed.

---

## Limitations and known risks

- CorelDRAW 32-bit, ARM64 and macOS are not supported.
- The multi-version discovery/build workflow has not been runtime-certified across every CorelDRAW release.
- A successful compile or deployment does not guarantee Docker startup or correct PDF import in the target release.
- Very large pages and high DPI settings can exceed available memory, disk, encoder or CorelDRAW limits. A single raw bitmap buffer is subject to an approximately 2 GiB limit; larmPDF does not silently lower the selected DPI.
- Password-protected PDFs do not have an interactive password-entry workflow in this version.
- Auto CMYK relies on CorelDRAW color management. It is not a complete CMYK preflight and does not preserve original PDF separations as a guarantee.
- Experimental vector import may not preserve all fonts, clipping, transparency, effects, object order or placement. Scanned content remains raster.
- Inspect partial documents and logs after a failed import before retrying, to avoid duplicate or incomplete artwork.

---

## Validation status

The source archive includes PDF fixtures, renderer/geometry checks, import-mode checks and .NET smoke-test sources. These support local regression testing but do not substitute for a live Windows/CorelDRAW test.

| Area | Status in supplied v0.5.3 package |
|---|---|
| Source/archive inspection | Reviewed |
| Installer and multi-version discovery scripts | Present; not executed in this packaging environment |
| Prerequisite automation | Present; not executed in this packaging environment |
| Windows native host compilation | Not verified here |
| CorelDRAW Docker startup for every target version | Not verified here |
| Auto Paging / Canvas live import | Requires target-machine validation |
| Auto CMYK visual accuracy | Requires target-machine validation |
| Experimental vector import fidelity | Requires target-machine validation |

See [VALIDATION.md](VALIDATION.md), [MANUAL-INSTALL.md](MANUAL-INSTALL.md) and [CHANGELOG.md](CHANGELOG.md) for the detailed test checklist, recovery instructions and release history.

---

## Development and licensing

larmPDF is an independent add-on and is not affiliated with or endorsed by Corel. CorelDRAW is proprietary software and is not included. Third-party components and notices are documented in [NOTICE.md](NOTICE.md). See [LICENSE](LICENSE) for the project license.

**Project:** larmPDF  
**Package version:** v0.5.3  
**Platform:** Windows x64 / CorelDRAW x64
