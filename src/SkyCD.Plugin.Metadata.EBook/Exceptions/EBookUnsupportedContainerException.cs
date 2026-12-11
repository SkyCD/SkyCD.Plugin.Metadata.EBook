namespace SkyCD.Plugin.Metadata.EBook.Exceptions;

public sealed class EBookUnsupportedContainerException()
    : EBookDecodeException("the source is not a supported e-book container");
