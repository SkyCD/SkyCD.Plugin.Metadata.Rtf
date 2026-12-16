[![License](https://img.shields.io/github/license/SkyCD/SkyCD.Plugin.Metadata.Rtf?style=flat-square)](LICENSE)
[![Latest release](https://img.shields.io/github/v/release/SkyCD/SkyCD.Plugin.Metadata.Rtf?style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.Metadata.Rtf/releases)
[![Build status](https://img.shields.io/github/actions/workflow/status/SkyCD/SkyCD.Plugin.Metadata.Rtf/nuget.yml?branch=main&style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.Metadata.Rtf/actions/workflows/nuget.yml?branch=main)
[![Downloads](https://img.shields.io/github/downloads/SkyCD/SkyCD.Plugin.Metadata.Rtf/total?style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.Metadata.Rtf/releases)
[![SkyCD v3.0+](https://img.shields.io/badge/SkyCD-v3.0%2B-blue?style=flat-square)](https://github.com/SkyCD/SkyCD/releases)

# Rich Text Format Document Metadata and Preview

Rich Text Format (.rtf) is a document format that many word processors can read and write,
including [Word](https://www.microsoft.com/en-us/microsoft-365/word), and it is often used to
exchange documents between programs. When you scan a folder of `.rtf` files, this plugin reads the
details each file already carries: the document title, author, company, keywords, comment,
creation and modification dates, revision number, page, word and character counts, and whether the
document is protected. It also stores a small preview image of the document's leading text, so
your catalog shows what a file says about itself without you opening it. Everything is read
locally from the file; there is no online lookup and no account.

## Installation

### From the SkyCD marketplace (recommended)

1. Open SkyCD and go to **Options → Plugins**.
2. Search for "Rich Text Format Document Metadata and Preview" in the marketplace and choose
   **Install**.
3. SkyCD activates the plugin; restart is not required.

The latest release needs SkyCD 3.0.3 or newer.

### Manual installation

1. Download the latest `SkyCD.Plugin.Metadata.Rtf.<version>.nupkg` from the
   [releases page](https://github.com/SkyCD/SkyCD.Plugin.Metadata.Rtf/releases).
2. A `.nupkg` file is a ZIP archive. Extract it and copy the plugin files into a new folder under
   your SkyCD plugin folder (set under **Options → Plugins → Plugin folder**).
3. In **Options → Plugins**, rescan the plugin folder if SkyCD does not pick the plugin up.

Releases also feed the marketplace:
[plugins.json manifest](https://skycd.github.io/SkyCD.Plugin.Metadata.Rtf/plugins.json) and
[NuGet service index](https://skycd.github.io/SkyCD.Plugin.Metadata.Rtf/index.json).

## Usage

The plugin adds no window of its own. It answers SkyCD's metadata collection, which runs while
you scan a folder, and the **Fill missing data…** wizard for files you select afterwards.

1. Install the plugin as above. Collection is on by default, so no extra setup is needed.
2. Scan or rescan the folder that holds your RTF documents, for example a folder containing
   `Quarterly Report.rtf`.
3. After the scan, each `.rtf` file's catalog entry carries the values the file provides:
   `Title`, `Subject`, `Author`, `Manager`, `Company`, `Operator`, `Category`, `Keywords`,
   `Comment`, `RevisionNumber`, `EditingTimeMinutes`, `PageCount`, `WordCount`,
   `CharacterCount`, `CharacterCountWithSpaces`, `ParagraphCount`, `CreatedAt`, `ModifiedAt`,
   `LastPrintedAt`, `RtfVersion`, `AnsiCodePage` and `IsProtected`. A `TextExcerpt` property holds
   the leading plain text of the document, cut short at 4096 characters and marked with
   `TextExcerptTruncated` when that happens. Only the fields a document actually contains are
   filled, so an empty field stays empty rather than being guessed.
4. The plugin also stores a preview thumbnail of the document's leading text (longest edge
   768 pixels). It is saved with the catalog entry and shown in the catalog browser.
5. To fill an entry that was scanned before the plugin was installed, select the file and choose
   **Fill missing data…**. The wizard asks this plugin the same questions and writes the answers
   as ordinary catalog properties.

How the plugin treats unusual files:

- Only `.rtf` files are claimed; other documents are skipped untouched.
- The file is never modified, and references embedded inside a document are never followed or
  opened, so a document that points elsewhere still yields only its own facts.
- A damaged document, an empty document, or a file larger than 64 MB yields no values instead of
  stopping the scan; SkyCD writes a line to the operation log that names the plugin and the reason.
- An empty document produces no preview image, since there is no text to draw.

## Contributing

- Report bugs and request features through
  [GitHub Issues](https://github.com/SkyCD/SkyCD.Plugin.Metadata.Rtf/issues).
- To fix a bug or add a feature, fork the repository and open a pull request against `main`.
- Development setup: the current .NET SDK. This plugin builds entirely from published NuGet
  packages, so no SkyCD source checkout is required; restore needs read access to the SkyCD
  GitHub Packages feed.
- Build and test:
  `dotnet build src/SkyCD.Plugin.Metadata.Rtf/SkyCD.Plugin.Metadata.Rtf.csproj -c Release` and
  `dotnet test tests/SkyCD.Plugin.Metadata.Rtf.Tests/SkyCD.Plugin.Metadata.Rtf.Tests.csproj -c Release`.

## License

[MIT](LICENSE). Bundled dependencies retain their own licenses.