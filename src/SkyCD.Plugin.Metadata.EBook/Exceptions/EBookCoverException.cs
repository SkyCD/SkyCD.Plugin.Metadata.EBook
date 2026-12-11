using System;

namespace SkyCD.Plugin.Metadata.EBook.Exceptions;

/// <summary>
/// Exception thrown when an embedded cover image cannot be turned into an encoded thumbnail.
/// </summary>
public abstract class EBookCoverException : Exception
{
    private const string PredefinedMessage = "The e-book cover could not be produced.";

    protected EBookCoverException()
        : base(PredefinedMessage)
    {
    }

    protected EBookCoverException(string details)
        : base($"{PredefinedMessage} Details: {details}")
    {
    }

    protected EBookCoverException(string details, Exception innerException)
        : base($"{PredefinedMessage} Details: {details}", innerException)
    {
    }
}
