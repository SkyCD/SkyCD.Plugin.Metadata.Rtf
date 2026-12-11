namespace SkyCD.Plugin.Metadata.Rtf.Exceptions;

public sealed class RtfInvalidHeaderException()
    : RtfDecodeException("the source does not start with an RTF header");
