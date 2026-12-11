namespace SkyCD.Plugin.Metadata.EBook.Exceptions;

public sealed class EBookNonSeekableSourceException()
    : EBookDecodeException("the source does not support seeking");
