using System;
using OfficeIMO.Rtf;
using SkyCD.Plugin.Metadata.Rtf.Models;

namespace SkyCD.Plugin.Metadata.Rtf.Parsing;

/// <summary>
/// Builds the OfficeIMO.Rtf load options shared by the information extractor and the rich-text
/// reader so both parses of one source apply the same bounds.
/// </summary>
/// <remarks>
/// UntrustedDefaults never follows embedded references; the input bound is raised to the
/// plugin's own source bound (already enforced by RtfSourceReader) so a large but valid
/// document is not rejected by the parser's smaller default.
/// </remarks>
internal static class BoundedRtfLoadOptions
{
    public static RtfLoadOptions Create(RtfPluginOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var loadOptions = RtfLoadOptions.UntrustedDefaults;
        var limits = loadOptions.Limits?.Clone() ?? new RtfReadLimits();
        limits.MaxInputBytes = ToBoundedInt(options.MaxSourceBytes);
        limits.MaxInputCharacters = ToBoundedInt(options.MaxSourceBytes);
        loadOptions.Limits = limits;
        return loadOptions;
    }

    private static int ToBoundedInt(long value) => value > int.MaxValue ? int.MaxValue : (int)value;
}