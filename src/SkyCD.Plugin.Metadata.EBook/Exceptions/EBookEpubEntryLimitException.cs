namespace SkyCD.Plugin.Metadata.EBook.Exceptions;

public sealed class EBookEpubEntryLimitException()
    : EBookDecodeException("the EPUB archive declares too many entries");
