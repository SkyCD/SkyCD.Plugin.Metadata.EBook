using System;

namespace SkyCD.Plugin.Metadata.EBook.Exceptions;

public sealed class EBookEpubArchiveDamageException(Exception innerException)
    : EBookDecodeException("the EPUB archive is damaged", innerException);
