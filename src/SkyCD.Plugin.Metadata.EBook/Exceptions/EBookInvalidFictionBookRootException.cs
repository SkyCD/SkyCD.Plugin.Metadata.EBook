namespace SkyCD.Plugin.Metadata.EBook.Exceptions;

public sealed class EBookInvalidFictionBookRootException()
    : EBookDecodeException("the document is not a FictionBook");
