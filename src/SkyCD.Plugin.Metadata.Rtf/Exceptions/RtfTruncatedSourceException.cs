using System;

namespace SkyCD.Plugin.Metadata.Rtf.Exceptions;

public sealed class RtfTruncatedSourceException(Exception innerException)
    : RtfDecodeException("the source ended before its reported length", innerException);
