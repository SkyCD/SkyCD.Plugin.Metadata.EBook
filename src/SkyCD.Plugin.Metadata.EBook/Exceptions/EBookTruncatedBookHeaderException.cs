namespace SkyCD.Plugin.Metadata.EBook.Exceptions;

public sealed class EBookTruncatedBookHeaderException()
    : EBookDecodeException("the book header record is truncated");
