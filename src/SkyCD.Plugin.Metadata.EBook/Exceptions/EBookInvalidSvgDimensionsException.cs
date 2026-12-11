namespace SkyCD.Plugin.Metadata.EBook.Exceptions;

public sealed class EBookInvalidSvgDimensionsException()
    : EBookCoverException("the SVG cover reports invalid or oversized dimensions");
