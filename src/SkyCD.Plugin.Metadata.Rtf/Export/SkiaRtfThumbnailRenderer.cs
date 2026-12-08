using System;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.Plugin.Imaging;
using SkyCD.Plugin.Imaging.Exceptions;
using SkyCD.Plugin.Metadata.Rtf.Parsing.RichText;

namespace SkyCD.Plugin.Metadata.Rtf.Export;

/// <summary>
/// Lays out the parsed document as a page and encodes it to PNG through the shared imaging library.
/// </summary>
/// <remarks>
/// Every rasterizer failure degrades to "no preview": a missing native library, an unavailable font or a
/// surface that cannot be allocated all return null, because a document's metadata is still worth
/// cataloguing when its thumbnail cannot be drawn.
/// </remarks>
public sealed class SkiaRtfThumbnailRenderer : IRtfThumbnailRenderer
{
    public bool IsAvailable => true;

    public Task<byte[]?> RenderAsync(
        RichTextDocument document,
        int maxDimension,
        int maxCharacters,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxDimension);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxCharacters);

        try
        {
            return Task.FromResult(RenderCore(document, maxDimension, maxCharacters, cancellationToken));
        }
        catch (Exception exception) when (exception is DllNotFoundException
            or ImageRenderingException
            or TypeInitializationException
            or EntryPointNotFoundException
            or InvalidOperationException
            or ArgumentException
            or NotSupportedException)
        {
            return Task.FromResult<byte[]?>(null);
        }
    }

    private static byte[]? RenderCore(
        RichTextDocument document,
        int maxDimension,
        int maxCharacters,
        CancellationToken cancellationToken)
    {
        using var page = DocumentThumbnailRenderer.TryCreate(maxDimension);
        if (page is null)
        {
            return null;
        }

        foreach (var paragraph in document.Paragraphs)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (page.IsFinished)
            {
                break;
            }

            if (paragraph.IsBullet && !page.TryDrawToken("• ", maxCharacters: maxCharacters, countWhitespace: true))
            {
                break;
            }

            foreach (var span in paragraph.Spans)
            {
                var style = span switch
                {
                    { Bold: true, Italic: true } => DocumentTextStyle.BoldItalic,
                    { Bold: true } => DocumentTextStyle.Bold,
                    { Italic: true } => DocumentTextStyle.Italic,
                    _ => DocumentTextStyle.Regular
                };
                var spanText = span.Text.Replace("\t", "    ", StringComparison.Ordinal);

                if (!page.TryDrawText(
                        spanText,
                        style,
                        maxCharacters: maxCharacters,
                        underline: span.Underline,
                        strikeout: span.Strikeout,
                        countWhitespace: true,
                        cancellationToken: cancellationToken))
                {
                    return page.EncodePng();
                }
            }

            page.AdvanceLine();
        }

        return page.EncodePng();
    }
}
