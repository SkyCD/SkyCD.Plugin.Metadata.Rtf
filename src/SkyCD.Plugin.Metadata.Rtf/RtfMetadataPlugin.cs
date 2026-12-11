using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.Plugin.Metadata.Rtf.Parsing.RichText;
using SkyCD.SDK.Capabilities.Media;
using SkyCD.Plugin.Metadata.Rtf.Exceptions;
using SkyCD.Plugin.Metadata.Rtf.Models;
using SkyCD.Plugin.Metadata.Rtf.Parsing;

namespace SkyCD.Plugin.Metadata.Rtf;

/// <summary>
/// Extracts the RTF information group, document statistics and a bounded text excerpt.
/// </summary>
/// <remarks>
/// The original is never modified, and the plugin is handed bytes rather than a path, so an embedded
/// reference has nothing to resolve against. A field the document does not carry is omitted rather than
/// published as an empty string, so "unknown" stays distinguishable from "none".
/// </remarks>
public sealed class RtfMetadataPlugin : IMetadataGatherer
{
    public string SourceId => OutputSchemaId;
    public string DisplayName => "Rtf Metadata";
    public MetadataGatheringScope Scopes => MetadataGatheringScope.File;
    public bool IsSupported(MetadataTarget target, MetadataGatheringInput input,
        IDictionary<string, object> properties) => input.FileName is not null;

    Task<MetadataGatheringResult> IMetadataGatherer.GatherAsync(MetadataTarget target,
        IDictionary<string, object> properties, CancellationToken cancellationToken) =>
        Task.FromResult(MetadataGatheringResult.Skip(SourceId));

    private readonly RtfPluginOptions options;

    public RtfMetadataPlugin()
        : this(RtfPluginOptions.Default)
    {
    }

    public RtfMetadataPlugin(RtfPluginOptions options)
    {
        this.options = options ?? throw new ArgumentNullException(nameof(options));
    }

    public string OutputSchemaId => RtfSchema.MetadataSchemaId;
    public int OutputSchemaVersion => RtfSchema.MetadataSchemaVersion;
    public IReadOnlyList<string> OutputPropertyKeys => RtfSchema.MetadataPropertyKeys;
    public IReadOnlyDictionary<string, string>? OutputUnits => RtfSchema.MetadataUnits;
    public IReadOnlyList<string> SupportedExtensions => RtfSchema.Extensions;
    public IReadOnlyList<string> SupportedContentTypes => RtfSchema.ContentTypes;
    public int GatheringPriority => 0;
    public bool IsOptIn => false;

    public async Task<MetadataGatheringResult> GatherAsync(MetadataTarget target,
        IDictionary<string, object> properties, MetadataGatheringInput input, CancellationToken cancellationToken)
    {
        if (!IsSupported(target, input, properties))
            return MetadataGatheringResult.Skip(SourceId);

        var bytes = await RtfSourceReader.ReadBytesAsync(input, properties, options.MaxSourceBytes, cancellationToken)
            .ConfigureAwait(false);

        input.Progress?.Report(new MediaProgress(0.4));

        var info = RtfInfoExtractor.Read(bytes, options, cancellationToken);
        var document = ReadDocument(Encoding.Latin1.GetString(bytes));

        cancellationToken.ThrowIfCancellationRequested();
        input.Progress?.Report(new MediaProgress(0.7));

        properties[RtfSchema.Container] = "rtf";
        properties[RtfSchema.IsProtected] = info.IsProtected;

        AddInteger(properties, RtfSchema.RtfVersion, info.RtfVersion);
        AddInteger(properties, RtfSchema.AnsiCodePage, info.AnsiCodePage);
        AddText(properties, RtfSchema.Title, info.Title);
        AddText(properties, RtfSchema.Subject, info.Subject);
        AddText(properties, RtfSchema.Author, info.Author);
        AddText(properties, RtfSchema.Manager, info.Manager);
        AddText(properties, RtfSchema.Company, info.Company);
        AddText(properties, RtfSchema.Operator, info.Operator);
        AddText(properties, RtfSchema.Category, info.Category);
        AddText(properties, RtfSchema.Keywords, info.Keywords);
        AddText(properties, RtfSchema.Comment, info.Comment);
        AddInteger(properties, RtfSchema.RevisionNumber, info.RevisionNumber);
        AddInteger(properties, RtfSchema.EditingTimeMinutes, info.EditingTimeMinutes);
        AddInteger(properties, RtfSchema.PageCount, info.PageCount);
        AddInteger(properties, RtfSchema.WordCount, info.WordCount);
        AddInteger(properties, RtfSchema.CharacterCount, info.CharacterCount);
        AddInteger(properties, RtfSchema.CharacterCountWithSpaces, info.CharacterCountWithSpaces);
        AddTimestamp(properties, RtfSchema.CreatedAt, info.CreatedAt);
        AddTimestamp(properties, RtfSchema.ModifiedAt, info.ModifiedAt);
        AddTimestamp(properties, RtfSchema.LastPrintedAt, info.LastPrintedAt);

        properties[RtfSchema.ParagraphCount] = document.Paragraphs.Count(paragraph => paragraph.Spans.Count > 0 || paragraph.IsBullet);

        AddTextExcerpt(properties, document, cancellationToken);

        input.Progress?.Report(new MediaProgress(1));
        return MetadataGatheringResult.Success(SourceId);
    }

    internal static RichTextDocument ReadDocument(string rtf)
    {
        try
        {
            return RtfReader.Read(rtf);
        }
        catch (InvalidRtfFormatException exception)
        {
            throw new RtfBodyParseException(exception);
        }
    }

    private void AddTextExcerpt(IDictionary<string, object> properties, RichTextDocument document,
        CancellationToken cancellationToken)
    {
        var builder = new StringBuilder();
        var truncated = false;

        foreach (var paragraph in document.Paragraphs)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var text = paragraph.PlainText;
            if (text.Length == 0 && !paragraph.IsBullet)
            {
                continue;
            }

            if (builder.Length > 0)
            {
                if (builder.Length >= options.MaxTextExcerptCharacters)
                {
                    truncated = true;
                    break;
                }

                builder.Append('\n');
            }

            var remaining = options.MaxTextExcerptCharacters - builder.Length;
            var full = paragraph.IsBullet ? $"• {text}" : text;
            if (full.Length > remaining)
            {
                builder.Append(full, 0, remaining);
                truncated = true;
                break;
            }

            builder.Append(full);
        }

        if (builder.Length == 0)
        {
            return;
        }

        properties[RtfSchema.TextExcerpt] = builder.ToString();
        properties[RtfSchema.TextExcerptTruncated] = truncated;
    }

    private static void AddText(IDictionary<string, object> properties, string key, string? text)
    {
        if (!string.IsNullOrWhiteSpace(text))
        {
            properties[key] = text.Trim();
        }
    }

    private static void AddInteger(IDictionary<string, object> properties, string key, int? value)
    {
        if (value.HasValue)
        {
            properties[key] = value.Value;
        }
    }

    private static void AddTimestamp(IDictionary<string, object> properties, string key, DateTimeOffset? timestamp)
    {
        if (timestamp is { } value)
        {
            properties[key] = value;
        }
    }
}
