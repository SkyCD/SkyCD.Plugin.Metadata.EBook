namespace SkyCD.Plugin.Metadata.EBook.Exceptions;

public sealed class EBookTruncatedPalmRecordTableException()
    : EBookDecodeException("the Palm database record table is truncated");
