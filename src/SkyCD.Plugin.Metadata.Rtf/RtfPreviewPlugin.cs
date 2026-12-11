using SkyCD.SDK.Capabilities.Properties;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.SDK.Capabilities.Media;
using SkyCD.Plugin.Metadata.Rtf.Export;
using SkyCD.Plugin.Metadata.Rtf.Models;
using SkyCD.Plugin.Metadata.Rtf.Parsing;

namespace SkyCD.Plugin.Metadata.Rtf;

/// <summary>
/// Renders a bounded thumbnail of the document's leading text.
/// </summary>
/// <remarks>
/// Rendering is delegated to <see cref="IRtfThumbnailRenderer"/> so that a missing rasterizer or an
/// undrawable document degrades to a metadata-only result instead of failing the extraction.
/// </remarks>
public sealed class RtfPreviewPlugin : IMetadataGatherer
{
    public string SourceId => OutputSchemaId;
    public string DisplayName => "RTF Preview";
    public MetadataGatheringScope Scopes => MetadataGatheringScope.File;
    public bool IsSupported(MetadataTarget target, MetadataGatheringInput input,
        IDictionary<string, object> properties) => input.FileName is not null;

    Task<MetadataGatheringResult> IMetadataGatherer.GatherAsync(MetadataTarget target,
        IDictionary<string, object> properties, CancellationToken cancellationToken) =>
        Task.FromResult(MetadataGatheringResult.Skip(SourceId));

    private readonly RtfPluginOptions options;
    private readonly IRtfThumbnailRenderer renderer;

    public RtfPreviewPlugin()
        : this(RtfPluginOptions.Default, new SkiaRtfThumbnailRenderer())
    {
    }

    public RtfPreviewPlugin(RtfPluginOptions options)
        : this(options, new SkiaRtfThumbnailRenderer())
    {
    }

    /// <summary>Hosts and tests may supply their own renderer.</summary>
    public RtfPreviewPlugin(RtfPluginOptions options, IRtfThumbnailRenderer renderer)
    {
        this.options = options ?? throw new ArgumentNullException(nameof(options));
        this.renderer = renderer ?? throw new ArgumentNullException(nameof(renderer));
    }

    public string OutputSchemaId => RtfSchema.PreviewSchemaId;
    public int OutputSchemaVersion => RtfSchema.PreviewSchemaVersion;
    public IReadOnlyList<string> OutputPropertyKeys => RtfSchema.PreviewPropertyKeys;
    public IReadOnlyDictionary<string, string>? OutputUnits => null;
    public IReadOnlyList<string> SupportedExtensions => RtfSchema.Extensions;
    public IReadOnlyList<string> SupportedContentTypes => RtfSchema.ContentTypes;
    public int GatheringPriority => 0;
    public bool IsOptIn => false;

    public async Task<MetadataGatheringResult> GatherAsync(MetadataTarget target,
        IDictionary<string, object> properties, MetadataGatheringInput input, CancellationToken cancellationToken)
    {
        if (!IsSupported(target, input, properties))
            return MetadataGatheringResult.Skip(SourceId);

        if (!renderer.IsAvailable)
        {
            input.Progress?.Report(new MediaProgress(1));
            return MetadataGatheringResult.Skip(SourceId);
        }

        var rtf = await RtfSourceReader.ReadTextAsync(input, properties, options.MaxSourceBytes, cancellationToken)
            .ConfigureAwait(false);

        input.Progress?.Report(new MediaProgress(0.4));

        var document = RtfMetadataPlugin.ReadDocument(rtf);
        if (!document.Paragraphs.Any(paragraph => paragraph.Spans.Count > 0 || paragraph.IsBullet))
        {
            // An empty document has no content to draw; absence is the honest empty state.
            input.Progress?.Report(new MediaProgress(1));
            return MetadataGatheringResult.Skip(SourceId);
        }

        var png = await renderer
            .RenderAsync(document, options.MaxThumbnailDimension, options.MaxRenderedCharacters, cancellationToken)
            .ConfigureAwait(false);

        input.Progress?.Report(new MediaProgress(1));

        if (png is null || png.Length == 0)
        {
            return MetadataGatheringResult.Skip(SourceId);
        }

        properties[KnownPropertyKeys.Thumbnail] = new MediaPreviewArtifact("image/png", png);
        return MetadataGatheringResult.Success(SourceId);
    }
}
