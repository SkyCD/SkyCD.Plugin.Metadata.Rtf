using System;

namespace SkyCD.Plugin.Metadata.Rtf.Parsing.RichText;

[Flags]
public enum RichFormatFlags : byte
{
    None = 0,
    Bold = 1,
    Italic = 2,
    Underline = 4,
    Strikeout = 8
}
