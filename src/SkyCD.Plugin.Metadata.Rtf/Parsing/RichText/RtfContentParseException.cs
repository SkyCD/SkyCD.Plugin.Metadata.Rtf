using System;

namespace SkyCD.Plugin.Metadata.Rtf.Parsing.RichText;

public sealed class RtfContentParseException(Exception innerException)
    : InvalidRtfFormatException("Failed to parse RTF content.", innerException);
