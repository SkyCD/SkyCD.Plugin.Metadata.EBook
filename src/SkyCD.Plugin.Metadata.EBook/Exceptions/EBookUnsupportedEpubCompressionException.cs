using System;

namespace SkyCD.Plugin.Metadata.EBook.Exceptions;

public sealed class EBookUnsupportedEpubCompressionException(Exception innerException)
    : EBookDecodeException("the EPUB archive uses an unsupported compression method", innerException);
