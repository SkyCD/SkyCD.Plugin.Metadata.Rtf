using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using OfficeIMO.Rtf;
using SkyCD.Plugin.Metadata.Rtf.Models;
using SkyCD.Plugin.Metadata.Rtf.Parsing.RichText.Exceptions;

namespace SkyCD.Plugin.Metadata.Rtf.Parsing.RichText;

/// <summary>
/// Maps RTF source onto the plugin's bounded <see cref="RichTextDocument"/> model.
/// </summary>
/// <remarks>
/// OfficeIMO.Rtf owns the parsing (issue #32): control words, groups, Unicode and hex escapes and
/// the document model come from the package, and this reader only translates that model into the
/// paragraph/span shape the excerpt and thumbnail consumers expect. Table cells are walked so
/// their text still reaches the document, <c>\line</c> becomes a line break inside a span, and a
/// paragraph is a bullet when OfficeIMO resolves it to a bullet list. Hex escapes decode through
/// the document's declared code page instead of a fixed Windows-1252, and footnote text no longer
/// flows into the body, because OfficeIMO keeps it out of the paragraph model.
/// </remarks>
public static class RtfReader
{
    public static RichTextDocument Read(string rtf, RtfPluginOptions options, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(options);

        if (string.IsNullOrWhiteSpace(rtf))
        {
            return new RichTextDocument();
        }

        var trimmed = rtf.TrimStart();
        if (!trimmed.StartsWith(@"{\rtf", StringComparison.OrdinalIgnoreCase))
        {
            throw new RtfSignatureMismatchException();
        }

        try
        {
            var result = RtfDocument.LoadResult(
                Encoding.Latin1.GetBytes(rtf),
                BoundedRtfLoadOptions.Create(options),
                cancellationToken);
            return MapDocument(result.RequireValue());
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            throw new RtfContentParseException(exception);
        }
    }

    private static RichTextDocument MapDocument(RtfDocument source)
    {
        var document = new RichTextDocument();
        AppendBlocks(source.Blocks, document);
        document.Normalize();
        return document;
    }

    private static void AppendBlocks(IReadOnlyList<IRtfBlock> blocks, RichTextDocument document)
    {
        foreach (var block in blocks)
        {
            switch (block)
            {
                case RtfParagraph paragraph:
                    document.Paragraphs.Add(MapParagraph(paragraph));
                    break;

                case RtfTable table:
                    foreach (var row in table.Rows)
                    {
                        foreach (var cell in row.Cells)
                        {
                            AppendBlocks(cell.Blocks, document);
                        }
                    }

                    break;
            }
        }
    }

    private static RichTextParagraph MapParagraph(RtfParagraph paragraph)
    {
        var mapped = new RichTextParagraph
        {
            IsBullet = paragraph.ListKind == RtfListKind.Bullet ||
                       paragraph.LegacyNumbering is { Enabled: true, LevelKind: RtfLegacyNumberingLevelKind.Bullet }
        };

        foreach (var inline in paragraph.Inlines)
        {
            switch (inline)
            {
                case RtfRun run:
                    mapped.Spans.Add(new RichTextSpan(run.Text, run.Bold, run.Italic, run.Underline, run.Strikethrough));
                    break;

                case RtfBreak { Kind: RtfBreakKind.Line }:
                    AppendLineBreak(mapped);
                    break;
            }
        }

        return mapped;
    }

    private static void AppendLineBreak(RichTextParagraph paragraph)
    {
        if (paragraph.Spans.Count > 0)
        {
            var last = paragraph.Spans[^1];
            last.Text += '\n';
        }
        else
        {
            paragraph.Spans.Add(new RichTextSpan("\n"));
        }
    }
}