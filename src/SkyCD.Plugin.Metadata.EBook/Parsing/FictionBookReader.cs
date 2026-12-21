using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Fb2.Document;
using Fb2.Document.Constants;
using Fb2.Document.Exceptions;
using Fb2.Document.LoadingOptions;
using Fb2.Document.Models;
using Fb2.Document.Models.Base;
using SkyCD.SDK.Scanning.Metadata.Gathering;
using SkyCD.Plugin.Metadata.EBook.Exceptions;
using SkyCD.Plugin.Metadata.EBook.Models;

namespace SkyCD.Plugin.Metadata.EBook.Parsing;

/// <summary>
/// Reads a FictionBook 2 XML document with <c>Fb2.Document</c>: the <c>description</c> block and, on request,
/// the cover image stored as a base64 <c>binary</c> element.
/// </summary>
/// <remarks>
/// FB2 is XML, so the document has to be read whole; the source bound applies before any byte is read and
/// the document is parsed by <see cref="EBookXml"/> before the library maps it, which keeps DTDs, external
/// resolution and character counts under the plugin's own settings. Only the binary the cover references is
/// decoded, after the library has stripped base64 whitespace and the encoded length is checked, so an
/// embedded gallery is never materialized.
/// </remarks>
internal static class FictionBookReader
{
    private const int ChunkBytes = 256 * 1024;

    public static async Task<EBookDocument> ReadAsync(
        MetadataGatheringInput input,
        EBookPluginOptions options,
        bool readCover,
        CancellationToken cancellationToken)
    {
        var data = await ReadAllAsync(input, options.MaxSourceBytes, cancellationToken).ConfigureAwait(false);
        var xml = EBookXml.TryLoad(data, options.MaxSourceBytes)
                  ?? throw new EBookInvalidFictionBookXmlException();
        var root = xml.Root;
        if (root is null || !string.Equals(root.Name.LocalName, "FictionBook", StringComparison.OrdinalIgnoreCase))
        {
            throw new EBookInvalidFictionBookRootException();
        }

        var book = new Fb2Document();
        try
        {
            book.Load(xml, new Fb2LoadingOptions(loadUnsafeElements: true, loadNamespaceMetadata: false));
        }
        catch (Fb2DocumentLoadingException)
        {
            throw new EBookInvalidFictionBookXmlException();
        }

        var titleInfo = book.Title;
        var publishInfo = book.PublishInfo;
        var documentInfo = book.DocumentInfo;
        var limit = options.MaxFieldCharacters;

        var authors = new List<string>();
        if (titleInfo is not null)
        {
            foreach (var author in titleInfo.GetChildren<Author>())
            {
                var name = EBookText.Normalize(string.Join(' ', new[]
                    {
                        Text(author.GetFirstChild<FirstName>()),
                        Text(author.GetFirstChild<MiddleName>()),
                        Text(author.GetFirstChild<LastName>())
                    }.Where(part => !string.IsNullOrWhiteSpace(part))), limit)
                    ?? EBookText.Normalize(Text(author.GetFirstChild<Nickname>()), limit);
                if (name is not null)
                {
                    authors.Add(name);
                }
            }
        }

        var coverHref = titleInfo?.GetFirstChild<Coverpage>()?
            .GetChildren<Image>()
            .Select(element => element.GetAttribute(AttributeNames.XHref, ignoreCase: true)?.Value)
            .FirstOrDefault(value => !string.IsNullOrWhiteSpace(value));

        var cover = readCover ? ReadCover(book, coverHref, options) : null;

        return new EBookDocument
        {
            Container = "xml",
            Format = "fb2",
            Title = EBookText.Normalize(Text(titleInfo?.GetFirstChild<BookTitle>()), limit),
            Authors = authors,
            Publisher = EBookText.Normalize(Text(publishInfo?.GetFirstChild<Publisher>()), limit),
            Language = EBookText.Normalize(Text(titleInfo?.GetFirstChild<Lang>()), limit),
            Subject = EBookText.Normalize(Text(titleInfo?.GetFirstChild<BookGenre>()), limit),
            Description = EBookText.Normalize(Text(titleInfo?.GetFirstChild<Annotation>()), limit),
            Identifier = EBookText.Normalize(Text(publishInfo?.GetFirstChild<ISBNInfo>()), limit)
                         ?? EBookText.Normalize(Text(documentInfo?.GetFirstChild<FictionId>()), limit),
            PublishedAt = EBookText.ParseTimestamp(Text(publishInfo?.GetFirstChild<Year>())),
            PublishedYear = EBookText.ParseYear(Text(publishInfo?.GetFirstChild<Year>())),
            Cover = cover
        };
    }

    /// <summary>
    /// Finds the <c>binary</c> whose id the coverpage references and decodes it. A missing, oversized or
    /// undecodable binary simply yields no cover.
    /// </summary>
    private static byte[]? ReadCover(Fb2Document book, string? href, EBookPluginOptions options)
    {
        if (href is null)
        {
            return null;
        }

        var id = href.TrimStart('#');
        if (id.Length == 0 || id.Length > 256)
        {
            return null;
        }

        var binary = book.BinaryImages.FirstOrDefault(element => string.Equals(
            element.GetAttribute(AttributeNames.Id, ignoreCase: true)?.Value,
            id,
            StringComparison.Ordinal));
        if (binary is null)
        {
            return null;
        }

        // Base64 uses four characters per three bytes; anything above this bound cannot be the cover anyway.
        var maxEncodedCharacters = (options.MaxCoverBytes * 4 / 3) + 8;
        var encoded = binary.Content;
        if (encoded.Length > maxEncodedCharacters)
        {
            return null;
        }

        byte[] cover;
        try
        {
            cover = Convert.FromBase64String(encoded);
        }
        catch (FormatException)
        {
            return null;
        }

        return EBookSignature.IsImage(cover) ? cover : null;
    }

    private static async Task<byte[]> ReadAllAsync(
        MetadataGatheringInput input,
        long maxBytes,
        CancellationToken cancellationToken)
    {
        var length = input.Stream.Length;
        if (length <= 0)
            throw new EBookEmptySourceException();
        if (length > Math.Min(maxBytes, int.MaxValue))
            throw new EBookFictionBookSizeLimitException();

        var bytes = new byte[(int)length];
        using var range = input.OpenFileStream(0, length);
        try
        {
            for (var offset = 0; offset < bytes.Length;)
            {
                var count = Math.Min(ChunkBytes, bytes.Length - offset);
                await range.ReadExactlyAsync(bytes.AsMemory(offset, count), cancellationToken).ConfigureAwait(false);
                offset += count;
            }
        }
        catch (System.IO.EndOfStreamException)
        {
            throw new EBookTruncatedSourceException();
        }

        return bytes;
    }

    private static string? Text(Fb2Node? node) => node switch
    {
        Fb2Element element => element.Content,
        Fb2Container container => container.ToString(),
        _ => null
    };
}
