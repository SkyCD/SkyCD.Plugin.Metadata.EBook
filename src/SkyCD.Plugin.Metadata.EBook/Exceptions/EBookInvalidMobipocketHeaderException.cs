namespace SkyCD.Plugin.Metadata.EBook.Exceptions;

public sealed class EBookInvalidMobipocketHeaderException()
    : EBookDecodeException("the source is not a Mobipocket or PalmDOC book");
