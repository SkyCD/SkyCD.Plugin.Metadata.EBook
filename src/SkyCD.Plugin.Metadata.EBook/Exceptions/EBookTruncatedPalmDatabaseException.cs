namespace SkyCD.Plugin.Metadata.EBook.Exceptions;

public sealed class EBookTruncatedPalmDatabaseException()
    : EBookDecodeException("the Palm database is truncated");
