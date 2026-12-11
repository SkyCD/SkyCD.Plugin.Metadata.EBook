namespace SkyCD.Plugin.Metadata.EBook.Exceptions;

public sealed class EBookEmptySourceException()
    : EBookDecodeException("the source is empty");
