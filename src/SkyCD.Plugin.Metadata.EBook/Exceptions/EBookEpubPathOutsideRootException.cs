namespace SkyCD.Plugin.Metadata.EBook.Exceptions;

public sealed class EBookEpubPathOutsideRootException()
    : EBookDecodeException("an EPUB href escapes the archive root");
