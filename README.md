<div align="center">

<img src="ui/img/seal.png" width="92" alt="">

# Watheq Scanner

**Turn a law office's paper files into an organised digital archive —<br>one client at a time, one PDF per document.**

A guided, Arabic-first Windows app for the person sitting at the scanner.<br>
Part of [Watheq (وثّق)](https://github.com/LegalAI-Platform/watheq-platform), the law-office management system.

![Windows 10/11](https://img.shields.io/badge/Windows-10%20%7C%2011%20(64--bit)-0078D4)
![.NET Framework 4.8](https://img.shields.io/badge/.NET%20Framework-4.8-512BD4)
![UI](https://img.shields.io/badge/UI-Arabic%20%C2%B7%20RTL-2a5089)
![No install](https://img.shields.io/badge/install-none%20(portable)-15803d)

[العربية](README.ar.md) · [Printable staff guide (PDF, Arabic)](docs/guide/guide.pdf)

<br>

<img src="docs/screenshots/03-scanning.png" width="860" alt="Scanning a statement of claim: three pages arrived from the scanner on their own">

</div>

---

## Why

The office is digitising every case file. Staff scan paper page by page, and the scanner software leaves a pile of
image files behind. **Watheq Scanner turns that pile into a tidy archive:** a folder per client, one PDF per paper
document (a power of attorney, a statement of claim, a judgment…), numbered in scanning order, with an index that
Watheq can import later.

It is built for people who rarely use a computer. Every step is a single screen with one thing to do, and every
decision is a dialog with large, plain choices — nothing is ever lost by pressing the wrong button.

## How it works

```mermaid
flowchart LR
    A["1 · Type the client's name"] --> B["2 · Pick the document type"]
    B --> C["3 · Scan its pages<br/><small>each scanned image becomes a page</small>"]
    C --> D["Save as one PDF"]
    D -- "another document for this client" --> B
    D -- "client done" --> A
```

The scanner software keeps doing what it already does — save each scanned page as an image. Watheq Scanner watches
the folder it saves into (the **inbox**), turns every new image into a page of the current document, and writes the
document out as a PDF when you press **«انتهيت — احفظ المستند»** (*Done — save the document*).

## Features

**Guided for non-technical staff**
- A three-step wizard — *Client → Document type → Scan & save* — with a step indicator always in view.
- Large tiles for document types (power of attorney, statement of claim, judgment, memo, notice, expert report, …),
  plus *Other…* for anything else.
- A dialog for every decision: a client name already in the archive (*same person or someone else?*), images that
  arrived before a client was started, *another document or finish this client?* after each save, and confirmations
  before deleting a page, discarding a document or closing with unsaved pages.
- A first-run **Link the scanner** wizard: shows the inbox path with a *Copy* button, then waits for a test page and
  confirms the link in green.

**Works with any scanner**
- Watches the inbox folder; a file is taken only once the scanner has finished writing it.
- Pages are ordered the way Windows Explorer orders names (*Scan 2* before *Scan 10*). Multi-page TIFFs become
  several pages.
- Direct scanning through Windows Image Acquisition (**F5**), including the document feeder when it has paper.
- Rotate, reorder or delete pages, and inspect any page full-size before saving.

**Careful with the office's files**
- Nothing is ever deleted outright: removed pages and discarded documents are moved to `_مستبعد` (*set aside*).
- The scanner's original images can be kept beside each PDF in `_الصور الأصلية` (*original images*).
- PDFs are written under a temporary name first, so a half-written file never carries a real name.
- Warns when a PDF is larger than Watheq's 100 MB upload limit.

**Easy to deploy**
- No installation: copy the folder and run the `.exe`. Settings keep the folders relative to the program, so the same
  folder works on any computer.
- A classic window opens automatically on machines without the WebView2 runtime.

## What it produces

```
الأرشيف\                                   ← the archive, next to the program
  أحمد محمد علي\                           ← one folder per client
    02 - توكيل.pdf                         ← general papers (no case): a power of attorney
    1234 لسنة 2025\                        ← optional sub-folder per case
      01 - صحيفة دعوى.pdf
      03 - حكم.pdf
    فهرس المستندات.csv                     ← the client's document index
    _الصور الأصلية\                        ← the scanner's original images (optional)
```

Documents are numbered per client in scanning order. `فهرس المستندات.csv` (*document index*, UTF-8 with BOM so
Excel shows the Arabic) has one row per document:

| Column | Meaning |
|---|---|
| `الرقم` | document number (01, 02, …) |
| `الملف` | PDF path, relative to the client's folder |
| `النوع` | document type |
| `القضية` | case reference, empty for general papers |
| `عدد الصفحات` | page count |
| `تاريخ المستند` | date written on the paper (optional) |
| `وقت المسح` | when it was scanned |

## Screenshots

| | |
|---|---|
| <img src="docs/screenshots/01-start-client.png" alt="Start a client"><br>**Start a client** — or continue an earlier one | <img src="docs/screenshots/02-document-type.png" alt="Document type"><br>**Pick the document type** — large tiles, optional case number |
| <img src="docs/screenshots/04-page-viewer.png" alt="Page viewer"><br>**Inspect a page** — rotate, reorder, delete | <img src="docs/screenshots/05-saved.png" alt="Saved"><br>**After saving** — another document, or finish the client |
| <img src="docs/screenshots/06-link-scanner.png" alt="Link the scanner"><br>**First run** — link the scanner software with a test page | |

## Getting started (office PC)

1. Copy the whole `dist` folder to the PC — for example to the Desktop. Keep every file in it together.
2. Run `WatheqScanner.exe`. If Windows shows *“Windows protected your PC”*, choose **More info → Run anyway**
   (the program is not code-signed).
3. Follow the **Link the scanner** screen: press *Copy path*, paste it as the save location in the scanner
   software's settings (format PNG or JPG, 200–300 DPI), scan a test page, and press **«ابدأ العمل»** (*Start*).

Print [`docs/guide/guide.pdf`](docs/guide/guide.pdf) (also shipped in `dist` as `دليل مصور - اطبعني.pdf`) and keep it
next to the scanner: two A4 pages in plain Egyptian Arabic, with pictures of every step.

**Requirements:** Windows 10 or 11, 64-bit · .NET Framework 4.8 (built into Windows) · Microsoft Edge WebView2
Runtime (built into Windows 11 and up-to-date Windows 10; without it the classic window is used).

## Building from source

Requires a .NET SDK (6 or later; tested with 10.0) on the build machine only.

```bat
build.cmd
```

The result is `dist\`: `WatheqScanner.exe`, the WebView2 libraries it loads, and the staff guides — about 1.5 MB.
NuGet packages are restored into `.packages\` next to the project (see `NuGet.Config`).

## Testing without a scanner

The executable has built-in test modes. It is a windowed program, so start it with `-Wait` to read the exit code
(`0` = passed):

```powershell
Start-Process dist\WatheqScanner.exe -ArgumentList '--selftest','test-output\selftest' -Wait -PassThru
```

| Mode | What it checks |
|---|---|
| `--selftest DIR` | The core: PDF structure, page counts, numbering, case folders, the index, multi-page TIFF, grayscale, and moving the program to another folder or computer. Writes `DIR\selftest.log`. |
| `--snapshot-web DIR` | Drives the modern window end to end like a person would — start a client, pick a type, drop three scans into the inbox, view a page, save, finish, link the scanner — and saves a screenshot of each step to `DIR`. |
| `--snapshot FILE.png` | The classic window, including picking up inbox images in order. |
| `--classic` | Run the classic window instead of the modern one. |

## Project structure

| Path | Contents |
|---|---|
| `ui/` | The interface: `index.html`, `app.css`, `app.js`, the IBM Plex Sans Arabic font, the office seal. Embedded in the `.exe`. |
| `src/WebForm.cs` | The modern window: hosts WebView2, serves `ui/` from the executable, answers the page's commands. |
| `src/ScanEngine.cs` | The modern window's logic: client, pages, inbox polling, the link-the-scanner test. |
| `src/ClientSession.cs` | A client's folder: numbering, the index, case sub-folders, moving the original images. |
| `src/PdfBuilder.cs` | PDF writer with no external dependency (one JPEG per page, page size from the image's DPI, capped at 300 DPI). |
| `src/WiaScanner.cs` | Direct scanning through Windows Image Acquisition, with document-feeder support. |
| `src/AppSettings.cs` | `settings.ini`, portable folder paths. |
| `src/MainForm.cs`, `src/Dialogs.cs` | The classic (fallback) window. |
| `src/SelfTest.cs`, `src/WebSnapshot.cs` | The built-in tests. |
| `docs/guide/` | The printable staff guide (`guide.html` → `guide.pdf`). |

### How the interface talks to the program

The page and the host exchange JSON messages over `window.chrome.webview`:

- the page sends commands `{cmd, id, args}` — `startClient`, `saveDocument`, `rotatePage`, `scan`, …;
- the host answers `{type: "reply", id, ok, data | error}`;
- the host pushes `{type: "state", state}` whenever something changes, plus events such as `pageArrived` and
  `setupImage`.

Opened in an ordinary browser (served over HTTP), `ui/index.html` runs against a built-in mock host with sample data
and buttons that simulate pages arriving from the scanner — handy for working on the design. Set
`WATHEQ_SCANNER_DEVTOOLS=1` to enable the developer tools inside the app.

## Configuration

`settings.ini` sits next to the program and is written by the **Settings** dialog:

| Key | Default | Meaning |
|---|---|---|
| `ArchiveFolder` | `الأرشيف` | where client folders are created |
| `InboxFolder` | `وارد السكانر` | where the scanner software saves its images |
| `JpegQuality` | `80` | JPEG quality of pages inside the PDF (50–95) |
| `ScanDpi` | `200` | resolution for direct (WIA) scanning |
| `Grayscale` | `0` | save pages in grayscale |
| `KeepOriginals` | `1` | keep the scanner's images in `_الصور الأصلية` |
| `DocumentTypes` | power of attorney, statement of claim, … | the type tiles, separated by `\|` |

Folders inside the program's folder are stored as relative paths; a full path that does not exist on the current
computer falls back to the folder next to the program.

## Integration with Watheq

- The default document types match Watheq's `document_types`, so a type carries over unchanged.
- In Watheq every document belongs to a case (matter) — hence the optional case sub-folder per client.
- Watheq runs OCR (Arabic + English) and builds a searchable PDF on upload, so the scanner only needs clean,
  compact PDFs.
- **Next:** an import tool that reads each client's `فهرس المستندات.csv`, creates the client and cases in Watheq, and
  uploads the PDFs with their types.

## Known limitations

- Direct scanning (WIA) has not yet been tried on real scanner hardware; the inbox-folder route is fully tested.
- PDFs saved directly by the scanner software are not picked up — only images (PNG, JPG, TIFF, BMP).
- 64-bit Windows only.

## Credits

- [IBM Plex Sans Arabic](https://github.com/IBM/plex) — © IBM Corp., SIL Open Font License 1.1
  (see [`ui/fonts/LICENSE-FONTS.txt`](ui/fonts/LICENSE-FONTS.txt)).
- [Microsoft Edge WebView2](https://developer.microsoft.com/microsoft-edge/webview2/) SDK.
- The seal in `ui/img/seal.png` is the office's own mark.

No licence has been chosen for this repository yet; all rights reserved.
