namespace SkyCD.Plugin.Metadata.EBook.Exceptions;

public sealed class EBookSvgSurfaceAllocationException(int width, int height)
    : EBookCoverException($"a {width}x{height} surface could not be allocated");
