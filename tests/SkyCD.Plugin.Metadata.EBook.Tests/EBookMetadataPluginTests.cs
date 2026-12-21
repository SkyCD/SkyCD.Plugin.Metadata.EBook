using SkyCD.SDK.Database.Catalog.Properties;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.SDK.Scanning.Metadata.Gathering;
using Xunit;
using SkyCD.Plugin.Metadata.EBook.Models;
using SkyCD.Plugin.Metadata.EBook.Parsing;
using SkyCD.TestSupport;

namespace SkyCD.Plugin.Metadata.EBook.Tests;

/// <summary>
/// Metadata extraction across the supported formats, the "nothing usable" states, and the schema contract the
/// host caches against.
/// </summary>
public sealed class EBookMetadataPluginTests
{
    [Fact]
    public void Descriptor_ClaimsTheDocumentedEbookTypes()
    {
        var descriptor = new EBookMetadataPlugin();

        Assert.Equal([".epub", ".ibook", ".mobi", ".prc", ".azw", ".azw3", ".fb2"], descriptor.SupportedExtensions);
        Assert.Contains("application/epub+zip", descriptor.SupportedContentTypes);
        Assert.Contains("application/x-mobipocket-ebook", descriptor.SupportedContentTypes);


    }

    [Fact]
    public async Task Epub_PublishesEveryDublinCoreField()
    {
        var book = EBookFixtures.Epub(cover: EBookFixtures.Jpeg(600, 900, SkiaSharp.SKColors.Teal));

        var result = await EBookFixtures.ExtractMetadataAsync(book);

        Assert.Equal("zip", EBookFixtures.Text(result, EBookSchema.Container));
        Assert.Equal("epub", EBookFixtures.Text(result, EBookSchema.Format));
        Assert.Equal("The Long Way", EBookFixtures.Text(result, EBookSchema.Title));
        Assert.Equal("Hodder & Stoughton", EBookFixtures.Text(result, EBookSchema.Publisher));
        Assert.Equal("en-GB", EBookFixtures.Text(result, EBookSchema.Language));
        Assert.Equal("Science Fiction", EBookFixtures.Text(result, EBookSchema.Subject));
        Assert.Equal("A young woman leaves Earth behind.",
            EBookFixtures.Text(result, EBookSchema.Description));
        Assert.Equal("URN:ISBN:9781473601801", EBookFixtures.Text(result, EBookSchema.Identifier));
        Assert.Equal(new DateTimeOffset(2015, 7, 30, 0, 0, 0, TimeSpan.Zero),
            EBookFixtures.Timestamp(result, EBookSchema.PublishedAt));
        Assert.Equal(2015L, EBookFixtures.Integer(result, EBookSchema.PublishedYear));
        Assert.DoesNotContain(EBookSchema.Authors, result.Keys);
        Assert.DoesNotContain(KnownPropertyKeys.PreferredName, result.Keys);
        Assert.DoesNotContain(EBookSchema.Protected, result.Keys);
    }

    [Fact]
    public async Task Epub3_ReadsTheCoverImagePropertyAndThePackageMetadata()
    {
        var book = EBookFixtures.Epub(
            EBookFixtures.Epub3Opf,
            cover: EBookFixtures.Png(400, 300, SkiaSharp.SKColors.Orange),
            coverPath: "OEBPS/art/front.png");

        var result = await EBookFixtures.ExtractMetadataAsync(book);

        Assert.Equal("A Closed and Common Orbit", EBookFixtures.Text(result, EBookSchema.Title));
        Assert.Equal("urn:uuid:0d7b6c8e-0000-0000-0000-000000000000",
            EBookFixtures.Text(result, EBookSchema.Identifier));
        Assert.Null(EBookFixtures.Text(result, EBookSchema.Publisher));
        Assert.Null(EBookFixtures.Timestamp(result, EBookSchema.PublishedAt));

        var cover = await EBookFixtures.GenerateCoverAsync(book);
        Assert.IsType<byte[]>(cover);
    }

    [Fact]
    public async Task AppleIBook_IsReportedAsItsOwnFormat()
    {
        var book = EBookFixtures.Epub();

        var result = await EBookFixtures.ExtractMetadataAsync(book, ".ibook");

        Assert.Equal("zip", EBookFixtures.Text(result, EBookSchema.Container));
        Assert.Equal("ibook", EBookFixtures.Text(result, EBookSchema.Format));
    }

    [Fact]
    public async Task MissingContainerXml_FallsBackToThePackagedOpf()
    {
        var book = EBookFixtures.Epub(includeContainer: false);

        var result = await EBookFixtures.ExtractMetadataAsync(book);

        Assert.Equal("The Long Way", EBookFixtures.Text(result, EBookSchema.Title));
    }

    [Fact]
    public async Task AuthorTagsAndPreferredName_FollowTheirOptions()
    {
        var book = EBookFixtures.Epub();

        var tagged = await EBookFixtures.ExtractMetadataAsync(
            book, settings: EBookFixtures.Settings(tagAuthors: true, nameSource: EBookNameSource.Author));
        Assert.Equal("Becky Chambers; Ann Leckie", EBookFixtures.Text(tagged, EBookSchema.Authors));
        Assert.Equal("Becky Chambers; Ann Leckie", EBookFixtures.Text(tagged, KnownPropertyKeys.PreferredName));

        var titled = await EBookFixtures.ExtractMetadataAsync(
            book, settings: EBookFixtures.Settings(nameSource: EBookNameSource.Title));
        Assert.Equal("The Long Way", EBookFixtures.Text(titled, KnownPropertyKeys.PreferredName));
        Assert.DoesNotContain(EBookSchema.Authors, titled.Keys);

        var plain = await EBookFixtures.ExtractMetadataAsync(book);
        Assert.DoesNotContain(KnownPropertyKeys.PreferredName, plain.Keys);
    }

    [Fact]
    public async Task FontObfuscation_IsNotReportedAsProtection()
    {
        var book = EBookFixtures.Epub(encryptionXml: System.Text.Encoding.UTF8.GetString(
            EBookFixtures.FontObfuscationEncryption()));

        var result = await EBookFixtures.ExtractMetadataAsync(book);

        Assert.Null(EBookFixtures.Boolean(result, EBookSchema.Protected));
        Assert.Equal("The Long Way", EBookFixtures.Text(result, EBookSchema.Title));
    }

    [Fact]
    public async Task EncryptedContent_IsReportedAsProtectedWithItsMetadata()
    {
        var book = EBookFixtures.Epub(encryptionXml: System.Text.Encoding.UTF8.GetString(
            EBookFixtures.ContentEncryption()));

        var result = await EBookFixtures.ExtractMetadataAsync(book);

        Assert.True(EBookFixtures.Boolean(result, EBookSchema.Protected));
        Assert.Equal("The Long Way", EBookFixtures.Text(result, EBookSchema.Title));
    }

    [Fact]
    public async Task FictionBook_PublishesTheDescriptionBlock()
    {
        var book = System.Text.Encoding.UTF8.GetBytes(
            EBookFixtures.Fb2Xml(EBookFixtures.Jpeg(120, 180, SkiaSharp.SKColors.Navy)));

        var result = await EBookFixtures.ExtractMetadataAsync(
            book, ".fb2", EBookFixtures.Settings(tagAuthors: true));

        Assert.Equal("xml", EBookFixtures.Text(result, EBookSchema.Container));
        Assert.Equal("fb2", EBookFixtures.Text(result, EBookSchema.Format));
        Assert.Equal("Roadside Picnic", EBookFixtures.Text(result, EBookSchema.Title));
        Assert.Equal("Arkady Strugatsky; Boris Strugatsky", EBookFixtures.Text(result, EBookSchema.Authors));
        Assert.Equal("Molodaya Gvardiya", EBookFixtures.Text(result, EBookSchema.Publisher));
        Assert.Equal("ru", EBookFixtures.Text(result, EBookSchema.Language));
        Assert.Equal("sf", EBookFixtures.Text(result, EBookSchema.Subject));
        Assert.Equal("Aliens visited and left their rubbish behind.",
            EBookFixtures.Text(result, EBookSchema.Description));
        Assert.Equal("978-5-17-000000-0", EBookFixtures.Text(result, EBookSchema.Identifier));

        // A bare year is published as a year, never completed into an invented date.
        Assert.Equal(1972L, EBookFixtures.Integer(result, EBookSchema.PublishedYear));
        Assert.Null(EBookFixtures.Timestamp(result, EBookSchema.PublishedAt));
    }

    [Fact]
    public async Task Mobipocket_PublishesExthMetadata()
    {
        var book = EBookFixtures.Mobi(cover: EBookFixtures.Jpeg(300, 450, SkiaSharp.SKColors.Teal));

        var result = await EBookFixtures.ExtractMetadataAsync(
            book, ".azw3", EBookFixtures.Settings(tagAuthors: true));

        Assert.Equal("palmdb", EBookFixtures.Text(result, EBookSchema.Container));
        Assert.Equal("mobi", EBookFixtures.Text(result, EBookSchema.Format));
        Assert.Equal("The Long Way", EBookFixtures.Text(result, EBookSchema.Title));
        Assert.Equal("Becky Chambers", EBookFixtures.Text(result, EBookSchema.Authors));
        Assert.Equal("Hodder & Stoughton", EBookFixtures.Text(result, EBookSchema.Publisher));
        Assert.Equal("en", EBookFixtures.Text(result, EBookSchema.Language));
        Assert.Equal("Science Fiction", EBookFixtures.Text(result, EBookSchema.Subject));
        Assert.Equal("A young woman leaves Earth behind.",
            EBookFixtures.Text(result, EBookSchema.Description));
        Assert.Equal("9781473601801", EBookFixtures.Text(result, EBookSchema.Identifier));
        Assert.Equal(new DateTimeOffset(2015, 7, 30, 0, 0, 0, TimeSpan.Zero),
            EBookFixtures.Timestamp(result, EBookSchema.PublishedAt));
        Assert.Equal(2015L, EBookFixtures.Integer(result, EBookSchema.PublishedYear));
        Assert.Null(EBookFixtures.Boolean(result, EBookSchema.Protected));
    }

    [Fact]
    public async Task Mobipocket_WithoutExth_FallsBackToTheFullName()
    {
        var book = EBookFixtures.Mobi(withExth: false, fullName: "Header Title");

        var result = await EBookFixtures.ExtractMetadataAsync(book, ".mobi");

        Assert.Equal("Header Title", EBookFixtures.Text(result, EBookSchema.Title));
        Assert.Equal(
            [EBookSchema.Container, EBookSchema.Format, EBookSchema.Title],
            result.Keys);
    }

    [Fact]
    public async Task Kf8Boundary_IsReportedAsTheKf8Format()
    {
        var book = EBookFixtures.Mobi(kf8: true);

        var result = await EBookFixtures.ExtractMetadataAsync(book, ".azw3");

        Assert.Equal("kf8", EBookFixtures.Text(result, EBookSchema.Format));
    }

    [Fact]
    public async Task EncryptedMobipocket_StillPublishesItsMetadata()
    {
        var book = EBookFixtures.Mobi(encryptionType: 2);

        var result = await EBookFixtures.ExtractMetadataAsync(book, ".mobi");

        Assert.True(EBookFixtures.Boolean(result, EBookSchema.Protected));
        Assert.Equal("The Long Way", EBookFixtures.Text(result, EBookSchema.Title));
    }

    [Fact]
    public async Task PlainPalmDoc_UsesTheDatabaseNameAsItsTitle()
    {
        var book = EBookFixtures.PalmDoc(databaseName: "Meeting notes");

        var result = await EBookFixtures.ExtractMetadataAsync(book, ".prc");

        Assert.Equal("palmdb", EBookFixtures.Text(result, EBookSchema.Container));
        Assert.Equal("palmdoc", EBookFixtures.Text(result, EBookSchema.Format));
        Assert.Equal("Meeting notes", EBookFixtures.Text(result, EBookSchema.Title));
        Assert.Equal(3, result.Count);
    }

    [Fact]
    public async Task BlankValues_AreOmittedRatherThanPublishedEmpty()
    {
        const string blankOpf = """
            <?xml version="1.0" encoding="utf-8"?>
            <package xmlns="http://www.idpf.org/2007/opf" version="2.0">
              <metadata xmlns:dc="http://purl.org/dc/elements/1.1/">
                <dc:title>   </dc:title>
                <dc:creator></dc:creator>
                <dc:publisher>Line one
                  line two</dc:publisher>
              </metadata>
              <manifest/>
              <spine/>
            </package>
            """;
        var book = EBookFixtures.Epub(blankOpf);

        var result = await EBookFixtures.ExtractMetadataAsync(
            book, settings: EBookFixtures.Settings(tagAuthors: true));

        Assert.DoesNotContain(EBookSchema.Title, result.Keys);
        Assert.DoesNotContain(EBookSchema.Authors, result.Keys);
        Assert.Equal("Line one line two", EBookFixtures.Text(result, EBookSchema.Publisher));
    }

    [Fact]
    public async Task DocumentTypeDeclarations_AreNotExpanded()
    {
        const string dtdOpf = """
            <?xml version="1.0"?>
            <!DOCTYPE package [<!ENTITY secret "x">]>
            <package xmlns="http://www.idpf.org/2007/opf" version="2.0">
              <metadata xmlns:dc="http://purl.org/dc/elements/1.1/">
                <dc:title>&secret;</dc:title>
              </metadata>
              <manifest/>
            </package>
            """;
        var book = EBookFixtures.Epub(dtdOpf);

        var result = await EBookFixtures.ExtractMetadataAsync(book);

        Assert.Empty(result);
    }

    [Theory]
    [InlineData("empty")]
    [InlineData("random")]
    [InlineData("plainzip")]
    [InlineData("truncatedzip")]
    [InlineData("truncatedpdb")]
    public async Task UnreadableSources_YieldNoValuesInsteadOfAFailure(string kind)
    {
        var book = kind switch
        {
            "empty" => Array.Empty<byte>(),
            "random" => System.Text.Encoding.ASCII.GetBytes(
                new string('x', 200) + " this is not an e-book container at all"),
            "plainzip" => EBookFixtures.Zip(
                ("readme.txt", System.Text.Encoding.ASCII.GetBytes("hello"))),
            "truncatedzip" => EBookFixtures.Truncate(EBookFixtures.Epub(), 40),
            _ => EBookFixtures.Truncate(EBookFixtures.Mobi(), 100)
        };

        var result = await EBookFixtures.ExtractMetadataAsync(book);

        Assert.Empty(result);
    }

    [Fact]
    public void DisabledCollection_LeavesNoProviders()
    {
        var plugin = new EBookMetadataPlugin();
        plugin.ApplySettings(EBookFixtures.Settings(collectionEnabled: false).ToDictionary());

        Assert.Empty(plugin.SupportedExtensions);
        Assert.Empty(plugin.SupportedContentTypes);
    }

    [Fact]
    public async Task OversizedFictionBook_IsRejectedBeforeParsing()
    {
        var book = System.Text.Encoding.UTF8.GetBytes(EBookFixtures.Fb2Xml());
        var result = await EBookFixtures.ExtractMetadataAsync(
            book, ".fb2", options: new EBookPluginOptions(maxSourceBytes: 100));

        Assert.Empty(result);
    }

    [Fact]
    public async Task CancelledToken_StopsBeforeReadingTheSource()
    {
        var book = EBookFixtures.Epub();
        var source = new ByteArrayMetadataStream(book);
        using var cancelled = new CancellationTokenSource();
        await cancelled.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => EBookFixtures.GatherAsync(new EBookMetadataPlugin(), ".epub", source, null, cancelled.Token));

        Assert.Equal(0, source.ChargedBytes);
    }

    [Fact]
    public async Task WholeSourceFormat_ReadsTheSourceExactlyOncePastTheSignature()
    {
        var book = System.Text.Encoding.UTF8.GetBytes(EBookFixtures.Fb2Xml());
        var source = new ByteArrayMetadataStream(book);

        await EBookFixtures.GatherAsync(new EBookMetadataPlugin(), ".fb2", source, null, CancellationToken.None);

        Assert.Equal(book.Length + 68, source.ChargedBytes);
        Assert.Equal(2, source.ReadCount);
    }

    [Fact]
    public async Task Extraction_LeavesTheSourceBytesUnchanged()
    {
        var book = EBookFixtures.Mobi(cover: EBookFixtures.Jpeg(300, 450, SkiaSharp.SKColors.Teal));
        var before = (byte[])book.Clone();

        await EBookFixtures.ExtractMetadataAsync(book, ".mobi");

        Assert.Equal(before, book);
    }

    [Fact]
    public async Task TooManyEpubEntries_YieldNoValues()
    {
        var book = EBookFixtures.Epub(cover: EBookFixtures.Jpeg(60, 90, SkiaSharp.SKColors.Teal));

        var result = await EBookFixtures.ExtractMetadataAsync(
            book, options: new EBookPluginOptions(maxArchiveEntries: 2));

        Assert.Empty(result);
    }

    [Fact]
    public async Task OversizedEpubPackageEntry_YieldsNoValuesBeforeParsing()
    {
        var book = EBookFixtures.Epub();

        var result = await EBookFixtures.ExtractMetadataAsync(
            book, options: new EBookPluginOptions(maxMetadataPartBytes: 128));

        Assert.Empty(result);
    }

    [Fact]
    public async Task HighlyCompressedOversizedEpubPackage_YieldsNoValues()
    {
        var opf = EBookFixtures.Epub2Opf + new string(' ', 3 * 1024 * 1024);
        var book = EBookFixtures.Epub(opf);
        Assert.True(book.Length < 1024 * 1024);

        var result = await EBookFixtures.ExtractMetadataAsync(book);

        Assert.Empty(result);
    }

    [Fact]
    public async Task FictionBookDocumentTypeDeclarations_AreNotExpanded()
    {
        const string dtdFb2 = """
            <?xml version="1.0" encoding="utf-8"?>
            <!DOCTYPE FictionBook [<!ENTITY secret "x">]>
            <FictionBook xmlns="http://www.gribuser.ru/xml/fictionbook/2.0">
              <description>
                <title-info>
                  <book-title>&secret;</book-title>
                </title-info>
              </description>
              <body/>
            </FictionBook>
            """;
        var book = System.Text.Encoding.UTF8.GetBytes(dtdFb2);

        var result = await EBookFixtures.ExtractMetadataAsync(book, ".fb2");

        Assert.Empty(result);
    }

    [Fact]
    public async Task FictionBookCover_WithWrappedBase64_IsDecoded()
    {
        var cover = EBookFixtures.Jpeg(120, 180, SkiaSharp.SKColors.Navy);
        var encoded = Convert.ToBase64String(cover);
        var wrapped = string.Join("\n", Enumerable.Range(0, (encoded.Length + 75) / 76)
            .Select(index => encoded.Substring(index * 76, Math.Min(76, encoded.Length - (index * 76)))));
        var book = System.Text.Encoding.UTF8.GetBytes(
            EBookFixtures.Fb2Xml(cover).Replace(encoded, wrapped, StringComparison.Ordinal));

        var result = await EBookFixtures.GenerateCoverAsync(
            book, EBookFixtures.Settings(extractCovers: true), extension: ".fb2");

        using var decoded = EBookFixtures.Decode(Assert.IsType<byte[]>(result));
        Assert.Equal(120, decoded.Width);
        Assert.Equal(180, decoded.Height);
    }

    [Fact]
    public async Task Progress_IsReportedAndEndsAtCompletion()
    {
        var reports = new List<double>();
        var book = EBookFixtures.Epub();

        await EBookFixtures.GatherAsync(new EBookMetadataPlugin(), ".epub", new ByteArrayMetadataStream(book), new CollectingProgress(reports), CancellationToken.None);

        Assert.NotEmpty(reports);
        Assert.Equal(1, reports[^1]);
        Assert.All(reports, value => Assert.InRange(value, 0, 1));
    }

    private sealed class CollectingProgress : IProgress<MediaProgress>
    {
        private readonly List<double> values;

        public CollectingProgress(List<double> values)
        {
            this.values = values;
        }

        public void Report(MediaProgress value) => values.Add(value.Fraction);
    }
}
