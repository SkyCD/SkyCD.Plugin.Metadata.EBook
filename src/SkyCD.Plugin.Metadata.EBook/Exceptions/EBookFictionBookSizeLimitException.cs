namespace SkyCD.Plugin.Metadata.EBook.Exceptions;

public sealed class EBookFictionBookSizeLimitException()
    : EBookDecodeException("the FictionBook source exceeds the size bound");
