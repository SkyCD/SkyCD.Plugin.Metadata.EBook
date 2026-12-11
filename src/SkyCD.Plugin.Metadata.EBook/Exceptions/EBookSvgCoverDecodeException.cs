using System;

namespace SkyCD.Plugin.Metadata.EBook.Exceptions;

public sealed class EBookSvgCoverDecodeException(Exception innerException)
    : EBookCoverException("the SVG cover could not be decoded", innerException);
