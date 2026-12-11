namespace SkyCD.Plugin.Metadata.EBook.Exceptions;

public sealed class EBookInvalidSvgCoverException()
    : EBookCoverException("the SVG cover is not a readable SVG document");
