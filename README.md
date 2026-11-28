# eBook Metadata and Covers for SkyCD

Read book titles, authors, publication details, and embedded covers.

## Install and use

In SkyCD 3, open **Options → Plugins → Browse**, search for **eBook Metadata and Covers**, and install it. Restart SkyCD, then scan your collection.

## Supported formats

[EPUB](https://www.w3.org/TR/epub-33/), [iBooks](https://en.wikipedia.org/wiki/Apple_Books), [MOBI, AZW and PRC](https://wiki.mobileread.com/wiki/MOBI), [AZW3](https://wiki.mobileread.com/wiki/KF8), and [FictionBook 2](https://wiki.mobileread.com/wiki/FB2).

## Run the tests

With the .NET 10 SDK and read access to the SkyCD GitHub Packages NuGet source, run the following command.

    dotnet test tests/SkyCD.Plugin.Metadata.EBook.Tests/SkyCD.Plugin.Metadata.EBook.Tests.csproj -c Release

## License

[MIT](LICENSE). See the [original SkyCD notice](NOTICE-SkyCD-BSD-2-Clause.txt) for extracted code.
