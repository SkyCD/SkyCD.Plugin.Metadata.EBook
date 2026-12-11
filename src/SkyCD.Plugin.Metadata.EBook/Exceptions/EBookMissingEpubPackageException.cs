namespace SkyCD.Plugin.Metadata.EBook.Exceptions;

public sealed class EBookMissingEpubPackageException()
    : EBookDecodeException("the EPUB package document is missing");
