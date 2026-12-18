[![License](https://img.shields.io/github/license/SkyCD/SkyCD.Plugin.Metadata.EBook?style=flat-square)](LICENSE)
[![Latest release](https://img.shields.io/github/v/release/SkyCD/SkyCD.Plugin.Metadata.EBook?style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.Metadata.EBook/releases)
[![Build status](https://img.shields.io/github/actions/workflow/status/SkyCD/SkyCD.Plugin.Metadata.EBook/nuget.yml?branch=main&style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.Metadata.EBook/actions/workflows/nuget.yml?branch=main)
[![Downloads](https://img.shields.io/github/downloads/SkyCD/SkyCD.Plugin.Metadata.EBook/total?style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.Metadata.EBook/releases)
[![SkyCD v3.0+](https://img.shields.io/badge/SkyCD-v3.0%2B-blue?style=flat-square)](https://github.com/SkyCD/SkyCD/releases)

# eBook Metadata and Covers

When SkyCD indexes your e-books, this plugin reads the book's title, author, publisher, language,
subject, description and publication details straight from the file, along with any cover image
embedded inside it. Your catalog then shows real book details instead of bare file names like
`the-hobbit-9780261103283.epub`. Everything is read locally from the book you already own, so there
is no online lookup, no account, and no dependency on a network connection.

Supported formats: [EPUB](https://www.w3.org/TR/epub-33/),
[iBooks](https://en.wikipedia.org/wiki/Apple_Books), [MOBI, AZW and PRC](https://wiki.mobileread.com/wiki/MOBI),
[AZW3](https://wiki.mobileread.com/wiki/KF8), and [FictionBook 2](https://wiki.mobileread.com/wiki/FB2).

![The eBook options page in SkyCD, showing the metadata, author-tag, cover-extraction and extension settings](.github/images/SkyCD.Plugin.Metadata.EBook-options.png)

## Installation

### From the SkyCD marketplace (recommended)

1. Open SkyCD and go to **Options → Plugins**.
2. Search for "eBook Metadata and Covers" in the marketplace and choose **Install**.
3. SkyCD activates the plugin; restart is not required.

### Manual installation

1. Download the latest `SkyCD.Plugin.Metadata.EBook.<version>.nupkg` from the
   [releases page](https://github.com/SkyCD/SkyCD.Plugin.Metadata.EBook/releases).
2. A `.nupkg` file is a ZIP archive. Extract it and copy the plugin files into a new folder under
   your SkyCD plugin folder (set under **Options → Plugins → Plugin folder**).
3. In **Options → Plugins**, rescan the plugin folder if SkyCD does not pick the plugin up.

## Usage

1. Install the plugin as above. Metadata collection is on by default, so no extra setup is needed.
2. Scan or index the folder that holds your e-books.
3. After the scan, each book's catalog entry carries the details the file itself provides: title,
   authors, publisher, language, subject, description, an identifier such as an ISBN, and a
   publication date or year. Only the fields a book actually contains are filled, so an empty field
   stays empty rather than being guessed.
4. To show cover art, open **Options → Plugins → eBook** (under **Metadata**) and turn on
   **Extract the cover image while indexing**. The next scan stores a cover thumbnail next to each
   book that has one, and the browser shows the artwork.
5. To browse by author or title instead of file name, set **Use in place of the file name** on the
   same page. The chosen name is applied as a display value; the file on disk is never renamed.

A book that is unsupported, unreadable, empty, or larger than the plugin's limits simply produces no
values, and the scan continues past it. Because the plugin never contacts the network, a lost
connection does not affect it.

## Configuration

Open **Options → Plugins → eBook** (under **Metadata**) to adjust:

- **Collect e-book metadata while indexing**: the master switch, on by default. Turn it off to stop
  the plugin from touching any book.
- **Use in place of the file name**: choose **File name** (default), **Author**, or **Title**. This
  decides the display name shown in the catalog browser; the file itself is never renamed.
- **Create tags for authors**: off by default. When on, each author name is also added as a tag.
- **Extract the cover image while indexing**: off by default. When on, the embedded cover is saved
  as a thumbnail during the scan.
- **Cover size (longest edge, pixels)**: default 250, range 64 to 2048. Larger covers are scaled
  down to this size, never scaled up.
- **Supported extensions**: a semicolon-separated list of the file endings the plugin claims,
  default `.epub;.ibook;.mobi;.prc;.azw;.azw3;.fb2`.

## License

[MIT](LICENSE). Bundled dependencies retain their own licenses:

- [Svg.Skia](third-party-licenses/Svg.Skia) (MIT)
- [Svg.Animation](third-party-licenses/Svg.Animation) (MIT)
- [Svg.Model](third-party-licenses/Svg.Model) (MIT)
- [Svg.SceneGraph](third-party-licenses/Svg.SceneGraph) (MIT)
- [Svg.Custom](third-party-licenses/Svg.Custom) (MS-PL)
- [ShimSkiaSharp](third-party-licenses/ShimSkiaSharp) (MIT)
- [ExCSS](third-party-licenses/ExCSS) (MIT)
- [Fb2.Document](third-party-licenses/Fb2.Document) (MIT)

## Contributing

- Report bugs and request features through [GitHub Issues](https://github.com/SkyCD/SkyCD.Plugin.Metadata.EBook/issues).
- To fix a bug or add a feature, fork the repository and open a pull request against `main`.
- Development setup: the current .NET SDK. This plugin builds entirely from the published
  `SkyCD.SDK` NuGet package, so no SkyCD source checkout is required; restore needs read access to
  the SkyCD GitHub Packages feed.
- Build and test: `dotnet build src/SkyCD.Plugin.Metadata.EBook/SkyCD.Plugin.Metadata.EBook.csproj -c Release`
  and `dotnet test tests/SkyCD.Plugin.Metadata.EBook.Tests/SkyCD.Plugin.Metadata.EBook.Tests.csproj -c Release`.