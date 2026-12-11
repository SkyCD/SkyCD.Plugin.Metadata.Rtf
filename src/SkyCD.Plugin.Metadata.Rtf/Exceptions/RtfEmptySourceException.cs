namespace SkyCD.Plugin.Metadata.Rtf.Exceptions;

public sealed class RtfEmptySourceException()
    : RtfDecodeException("the source is empty");
