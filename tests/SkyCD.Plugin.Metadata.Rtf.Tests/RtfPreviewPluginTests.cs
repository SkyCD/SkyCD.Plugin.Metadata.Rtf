using SkyCD.SDK.Capabilities.Properties;
using System.Collections.Generic;
using System;
using System.Threading;
using System.Threading.Tasks;
using SkiaSharp;
using SkyCD.Plugin.Metadata.Rtf.Parsing.RichText;
using SkyCD.SDK.Capabilities.Media;
using SkyCD.Plugin.Metadata.Rtf.Exceptions;
using Xunit;
using SkyCD.Plugin.Metadata.Rtf.Export;
using SkyCD.Plugin.Metadata.Rtf.Models;
using SkyCD.TestSupport;

namespace SkyCD.Plugin.Metadata.Rtf.Tests;

public class RtfPreviewPluginTests
{
    [Fact]
    public void Descriptor_ClaimsOnlyRtfAndAVersionedPreviewSchema()
    {
        var descriptor = new RtfPreviewPlugin();

        Assert.Equal([".rtf"], descriptor.SupportedExtensions);
        Assert.Equal(["application/rtf", "text/rtf"], descriptor.SupportedContentTypes);
        Assert.Equal("skycd.rtf.preview", descriptor.OutputSchemaId);
        Assert.Equal(2, descriptor.OutputSchemaVersion);
        Assert.Equal(KnownPropertyKeys.Thumbnail, Assert.Single(descriptor.OutputPropertyKeys));
    }

    [Fact]
    public async Task RenderedDocument_ProducesABoundedPng()
    {
        var rtf = RtfFixtures.Document(body: @"{\b Bold} plain text\par Second line");
        var plugin = new RtfPreviewPlugin(new RtfPluginOptions(maxThumbnailDimension: 320));

        var result = await GatherPreviewAsync(plugin, new ByteArrayMetadataStream(rtf), CancellationToken.None);

        var artifact = Assert.IsType<MediaPreviewArtifact>(result);
        Assert.Equal("image/png", artifact.ContentType);

        var bytes = artifact.Data.ToArray();
        Assert.True(bytes.Length > 8);
        Assert.Equal(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }, bytes[..8]);

        using var bitmap = SKBitmap.Decode(bytes);
        Assert.NotNull(bitmap);
        Assert.Equal(320, bitmap.Width);
        Assert.InRange(bitmap.Height, 321, 480);
    }

    [Fact]
    public async Task RenderedDocument_CountsExpandedTabsTowardTheCharacterLimit()
    {
        var limitedRtf = RtfFixtures.Document(body: @"{\b Bold}\tab trailing text");
        var expectedRtf = RtfFixtures.Document(body: @"{\b Bold}");
        var plugin = new RtfPreviewPlugin(new RtfPluginOptions(maxRenderedCharacters: 8));

        var limited = await GatherPreviewAsync(plugin, new ByteArrayMetadataStream(limitedRtf), CancellationToken.None);
        var expected = await GatherPreviewAsync(plugin, new ByteArrayMetadataStream(expectedRtf), CancellationToken.None);

        Assert.Equal(Assert.IsType<MediaPreviewArtifact>(expected).Data.ToArray(), Assert.IsType<MediaPreviewArtifact>(limited).Data.ToArray());
    }

    [Fact]
    public async Task TextlessDocument_ProducesNoArtifact()
    {
        var rtf = RtfFixtures.EmptyBody();

        var result = await GatherPreviewAsync(new RtfPreviewPlugin(), new ByteArrayMetadataStream(rtf), CancellationToken.None);

        Assert.Null(result);
    }

    [Fact]
    public async Task MissingRenderer_LeavesTheSourceUnread()
    {
        var rtf = RtfFixtures.Document();
        var source = new ByteArrayMetadataStream(rtf);
        var plugin = new RtfPreviewPlugin(RtfPluginOptions.Default, new StubRenderer(available: false, image: null));

        var result = await GatherPreviewAsync(plugin, source, CancellationToken.None);

        Assert.Null(result);
        Assert.Equal(0, source.ChargedBytes);
    }

    [Fact]
    public async Task RendererWithoutAnImage_ProducesNoArtifact()
    {
        var rtf = RtfFixtures.Document();
        var plugin = new RtfPreviewPlugin(RtfPluginOptions.Default, new StubRenderer(available: true, image: null));

        var result = await GatherPreviewAsync(plugin, new ByteArrayMetadataStream(rtf), CancellationToken.None);

        Assert.Null(result);
    }

    [Fact]
    public async Task RendererOutput_IsPublishedAsAPngArtifact()
    {
        var rtf = RtfFixtures.Document();
        var image = new byte[] { 0x89, 0x50, 0x4E, 0x47 };
        var plugin = new RtfPreviewPlugin(RtfPluginOptions.Default, new StubRenderer(available: true, image: image));

        var result = await GatherPreviewAsync(plugin, new ByteArrayMetadataStream(rtf), CancellationToken.None);

        var artifact = Assert.IsType<MediaPreviewArtifact>(result);
        Assert.Equal("image/png", artifact.ContentType);
        Assert.Equal(image, artifact.Data.ToArray());
    }

    [Fact]
    public async Task NonRtfSource_FailsWithADecodeError()
    {
        await Assert.ThrowsAnyAsync<RtfDecodeException>(() => GatherPreviewAsync(new RtfPreviewPlugin(), new ByteArrayMetadataStream("nope"u8.ToArray()), CancellationToken.None));
    }

    [Fact]
    public async Task CancelledToken_StopsBeforeReadingTheSource()
    {
        var rtf = RtfFixtures.Document();
        var source = new ByteArrayMetadataStream(rtf);
        using var cancelled = new CancellationTokenSource();
        await cancelled.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => GatherPreviewAsync(new RtfPreviewPlugin(), source, cancelled.Token));

        Assert.Equal(0, source.ChargedBytes);
    }

    private static async Task<MediaPreviewArtifact?> GatherPreviewAsync(RtfPreviewPlugin plugin,
        ByteArrayMetadataStream source, CancellationToken token)
    {
        var properties = await RtfMetadataPluginTests.GatherAsync(plugin, source, token);
        return properties.GetValueOrDefault(KnownPropertyKeys.Thumbnail) as MediaPreviewArtifact;
    }

    private sealed class StubRenderer(bool available, byte[]? image) : IRtfThumbnailRenderer
    {
        public bool IsAvailable => available;

        public Task<byte[]?> RenderAsync(
            RichTextDocument document,
            int maxDimension,
            int maxCharacters,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(image);
        }
    }
}
