namespace SkyCD.Plugin.Metadata.EBook.Exceptions;

public sealed class EBookInvalidFictionBookXmlException()
    : EBookDecodeException("the FictionBook document is not well-formed XML");
