using System;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.SDK.Capabilities.Media;
using SkyCD.Plugin.Metadata.EBook.Exceptions;
using SkyCD.Plugin.Metadata.EBook.Models;

namespace SkyCD.Plugin.Metadata.EBook.Parsing;

/// <summary>
/// Chooses the format reader from the leading bytes: ZIP for EPUB and iBooks, a Palm database header for
/// Mobipocket/Amazon/PalmDOC books, XML for FictionBook. The catalogued extension only refines the format
/// name; it never decides whether a file is read, so a mislabelled book is still recognized.
/// </summary>
internal static class EBookReader
{
    private const int SignatureBytes = 68;

    public static async Task<EBookDocument> ReadAsync(
        MetadataGatheringInput input,
        EBookPluginOptions options,
        bool readCover,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var source = input.Stream;
        if (!source.CanSeek)
            throw new EBookDecodeException("the source does not support seeking");
        ArgumentNullException.ThrowIfNull(options);
        if (source.Length <= 0)
        {
            throw new EBookDecodeException("the source is empty");
        }

        var count = (int)Math.Min(SignatureBytes, source.Length);
        var prefix = new byte[count];
        int read;
        using (var range = input.OpenFileStream(0, count))
            read = await range.ReadAtLeastAsync(prefix, count, false, cancellationToken).ConfigureAwait(false);
        var signature = prefix.AsSpan(0, read);

        if (EBookSignature.IsZip(signature))
        {
            return await EpubReader
                .ReadAsync(source, System.IO.Path.GetExtension(input.FileName) ?? string.Empty, options, readCover, cancellationToken)
                .ConfigureAwait(false);
        }

        if (IsPalmDatabase(signature))
        {
            return await MobipocketReader.ReadAsync(input, options, readCover, cancellationToken).ConfigureAwait(false);
        }

        if (EBookSignature.IsXml(signature))
        {
            return await FictionBookReader.ReadAsync(input, options, readCover, cancellationToken).ConfigureAwait(false);
        }

        throw new EBookDecodeException("the source is not a supported e-book container");
    }

    private static bool IsPalmDatabase(ReadOnlySpan<byte> signature)
    {
        if (signature.Length < 68)
        {
            return false;
        }

        var type = Encoding.ASCII.GetString(signature[60..64]);
        var creator = Encoding.ASCII.GetString(signature[64..68]);
        return (type, creator) is ("BOOK", "MOBI") or ("TEXt", "REAd");
    }
}
