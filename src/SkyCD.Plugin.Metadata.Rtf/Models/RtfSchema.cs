using SkyCD.SDK.Capabilities.Properties;
using System.Collections.Generic;
using SkyCD.SDK.Capabilities.Media;

namespace SkyCD.Plugin.Metadata.Rtf.Models;

/// <summary>
/// Stable schema identities, field keys and source types published by the RTF plugin. Field keys and units
/// are part of the cached-data contract: changing the meaning or unit of a field requires a new schema
/// version, because the host keys stored results by schema id and version.
/// </summary>
public static class RtfSchema
{
    public const string MetadataSchemaId = "skycd.rtf.metadata";
    public const int MetadataSchemaVersion = 1;

    public const string PreviewSchemaId = "skycd.rtf.preview";
    public const int PreviewSchemaVersion = 2;

    public const string Container = "Container";
    public const string RtfVersion = "RtfVersion";
    public const string AnsiCodePage = "AnsiCodePage";
    public const string IsProtected = "IsProtected";

    public const string Title = "Title";
    public const string Subject = "Subject";
    public const string Author = "Author";
    public const string Manager = "Manager";
    public const string Company = "Company";
    public const string Operator = "Operator";
    public const string Category = "Category";
    public const string Keywords = "Keywords";
    public const string Comment = "Comment";
    public const string RevisionNumber = "RevisionNumber";

    public const string EditingTimeMinutes = "EditingTimeMinutes";
    public const string PageCount = "PageCount";
    public const string WordCount = "WordCount";
    public const string CharacterCount = "CharacterCount";
    public const string CharacterCountWithSpaces = "CharacterCountWithSpaces";
    public const string ParagraphCount = "ParagraphCount";

    public const string CreatedAt = "CreatedAt";
    public const string ModifiedAt = "ModifiedAt";
    public const string LastPrintedAt = "LastPrintedAt";

    /// <summary>Bounded leading plain-text excerpt.</summary>
    public const string TextExcerpt = "TextExcerpt";

    /// <summary>True when the excerpt was cut short by the configured bound.</summary>
    public const string TextExcerptTruncated = "TextExcerptTruncated";

    public static readonly IReadOnlyList<string> Extensions = [".rtf"];

    public static readonly IReadOnlyList<string> ContentTypes = ["application/rtf", "text/rtf"];

    public static MediaMetadataSchema Metadata { get; } = new(MetadataSchemaId, MetadataSchemaVersion,
    [
        new MediaMetadataField(Container),
        new MediaMetadataField(RtfVersion),
        new MediaMetadataField(AnsiCodePage),
        new MediaMetadataField(IsProtected),
        new MediaMetadataField(Title),
        new MediaMetadataField(Subject),
        new MediaMetadataField(Author),
        new MediaMetadataField(Manager),
        new MediaMetadataField(Company),
        new MediaMetadataField(Operator),
        new MediaMetadataField(Category),
        new MediaMetadataField(Keywords),
        new MediaMetadataField(Comment),
        new MediaMetadataField(RevisionNumber),
        new MediaMetadataField(EditingTimeMinutes, "min"),
        new MediaMetadataField(PageCount),
        new MediaMetadataField(WordCount),
        new MediaMetadataField(CharacterCount),
        new MediaMetadataField(CharacterCountWithSpaces),
        new MediaMetadataField(ParagraphCount),
        new MediaMetadataField(CreatedAt),
        new MediaMetadataField(ModifiedAt),
        new MediaMetadataField(LastPrintedAt),
        new MediaMetadataField(TextExcerpt),
        new MediaMetadataField(TextExcerptTruncated)
    ]);

    public static MediaMetadataSchema Preview { get; } = new(PreviewSchemaId, PreviewSchemaVersion, [new MediaMetadataField(KnownPropertyKeys.Thumbnail)]);
}
