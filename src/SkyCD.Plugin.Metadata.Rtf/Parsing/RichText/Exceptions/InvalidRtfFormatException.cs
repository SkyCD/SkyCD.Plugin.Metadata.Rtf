using System;

namespace SkyCD.Plugin.Metadata.Rtf.Parsing.RichText.Exceptions;

public abstract class InvalidRtfFormatException : FormatException
{
    private const string DefaultMessageTemplate = "The provided RTF content is malformed: {0}";

    protected InvalidRtfFormatException(string details)
        : base(string.Format(DefaultMessageTemplate, details))
    {
        Details = details;
    }

    protected InvalidRtfFormatException(string details, Exception innerException)
        : base(string.Format(DefaultMessageTemplate, details), innerException)
    {
        Details = details;
    }

    public string Details { get; }
}
