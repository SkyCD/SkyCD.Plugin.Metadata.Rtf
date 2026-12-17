namespace SkyCD.Plugin.Metadata.Rtf.Parsing.RichText.Exceptions;

public sealed class RtfSignatureMismatchException()
    : InvalidRtfFormatException("Content does not begin with RTF signature '{\\rtf'.");
