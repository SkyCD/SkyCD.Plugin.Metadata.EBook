namespace SkyCD.Plugin.Metadata.EBook.Exceptions;

public sealed class EBookInvalidEpubPackageException()
    : EBookDecodeException("the EPUB package document is not a readable package");
