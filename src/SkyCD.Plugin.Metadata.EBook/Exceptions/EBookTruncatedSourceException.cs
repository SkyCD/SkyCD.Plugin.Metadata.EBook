namespace SkyCD.Plugin.Metadata.EBook.Exceptions;

public sealed class EBookTruncatedSourceException()
    : EBookDecodeException("the source ended before its declared length");
