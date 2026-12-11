namespace SkyCD.Plugin.Metadata.EBook.Exceptions;

public sealed class EBookDamagedPalmRecordTableException()
    : EBookDecodeException("the Palm database record table is damaged");
