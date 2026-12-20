# Third-party notices and distribution requirements

## Native PDF engine

- Project: PDFium (Chromium PDF rendering project)
- Upstream: https://pdfium.googlesource.com/pdfium/
- Source and LICENSE: https://pdfium.googlesource.com/pdfium/+/main/LICENSE
- Binary distribution mechanism: `bblanchon.PDFium.Win32` NuGet package pinned at `158.0.8111` (NuGet license metadata should be checked against published package version).
- Upstream PDFium uses a BSD-style license and includes third-party dependencies with their own license/notice obligations. **Before releasing a compiled binary**, review the exact redistributed package's license files and supply every required third-party attribution. Some bundled dependencies have additional license texts.

## CorelDRAW

- Proprietary third-party software, **not bundled**.
- Only automation against the end-user's installed COM server; no redistribution of CorelDRAW executable, libraries, registration data, or installation files.
- CorelDRAW and its marks belong to their respective owners; larmPDF is an independent tool, not endorsed by Corel.

## Windows / .NET

- WPF and .NET runtime belong to Microsoft and are subject to their own applicable licenses.
- Framework-dependent publish requires the user to install the Windows Desktop Runtime; self-contained builds redistribute .NET runtime components pursuant to Microsoft license notices.

## Source repository

The larmPDF project files (excluding external dependencies, test-fixture tools, and vendor software) are licensed under the project `LICENSE` (MIT).
