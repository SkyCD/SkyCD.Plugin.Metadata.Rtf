using System;

namespace SkyCD.Plugin.Metadata.Rtf.Exceptions;

public sealed class RtfBodyParseException(Exception? innerException = null)
    : RtfDecodeException("the document body could not be parsed", innerException);
