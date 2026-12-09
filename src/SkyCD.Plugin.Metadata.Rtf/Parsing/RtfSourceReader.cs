using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.SDK.Capabilities.Media;
using SkyCD.Plugin.Metadata.Rtf.Exceptions;

namespace SkyCD.Plugin.Metadata.Rtf.Parsing;

/// <summary>
/// Reads a bounded RTF source into memory and verifies its header before any parser sees it.
/// </summary>
/// <remarks>
/// The plugin is handed bytes rather than a path, so embedded file references have nothing to resolve
/// against. Bytes are decoded as ISO-8859-1 because RTF is a seven-bit control language: every byte maps to
/// one character, and RTF's own escaped sequences carry the real encoding.
/// </remarks>
internal static class RtfSourceReader
{
    private const int ChunkBytes = 256 * 1024;

    public static async Task<string> ReadTextAsync(
        MetadataGatheringInput input,
        IDictionary<string, object> properties,
        long maxSourceBytes,
        CancellationToken cancellationToken)
    {
        var bytes = await ReadBytesAsync(input, properties, maxSourceBytes, cancellationToken).ConfigureAwait(false);
        return Encoding.Latin1.GetString(bytes);
    }

    /// <summary>
    /// Reads the bounded source bytes the parser works from, so metadata extraction never needs a path.
    /// </summary>
    public static async Task<byte[]> ReadBytesAsync(
        MetadataGatheringInput input,
        IDictionary<string, object> properties,
        long maxSourceBytes,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var source = input.Stream;
        var length = source.CanSeek ? source.Length :
            properties.TryGetValue("Length", out var value) && value is long knownLength ? knownLength : (long?)null;
        var limit = Math.Min(maxSourceBytes, int.MaxValue);
        if (length > limit)
            throw new RtfSourceTooLargeException(length.Value, maxSourceBytes);

        byte[] bytes;
        if (length is >= 0)
        {
            bytes = new byte[length.Value];
            try
            {
                await source.ReadExactlyAsync(bytes, cancellationToken).ConfigureAwait(false);
            }
            catch (EndOfStreamException exception)
            {
                throw new RtfDecodeException("the source ended before its reported length", exception);
            }
        }
        else
        {
            using var buffer = new MemoryStream();
            var chunk = new byte[(int)Math.Min(ChunkBytes, limit + 1)];
            while (true)
            {
                var count = (int)Math.Min(chunk.Length, limit - buffer.Length + 1);
                var read = await source.ReadAsync(chunk.AsMemory(0, count), cancellationToken).ConfigureAwait(false);
                if (read == 0)
                    break;
                if (read > limit - buffer.Length)
                    throw new RtfSourceTooLargeException(buffer.Length + read, maxSourceBytes);

                buffer.Write(chunk, 0, read);
            }

            bytes = buffer.ToArray();
        }

        if (bytes.Length == 0)
            throw new RtfDecodeException("the source is empty");

        if (!HasRtfSignature(Encoding.Latin1.GetString(bytes)))
        {
            throw new RtfDecodeException("the source does not start with an RTF header");
        }

        return bytes;
    }

    private static bool HasRtfSignature(string text)
    {
        var trimmed = text.TrimStart('\uFEFF', ' ', '\t', '\r', '\n');
        return trimmed.StartsWith("{\\rtf", StringComparison.OrdinalIgnoreCase);
    }
}
