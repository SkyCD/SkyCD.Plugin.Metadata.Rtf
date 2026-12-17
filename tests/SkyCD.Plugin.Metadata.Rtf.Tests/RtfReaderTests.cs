using System;
using System.Linq;
using System.Threading;
using Xunit;
using SkyCD.Plugin.Metadata.Rtf.Models;
using SkyCD.Plugin.Metadata.Rtf.Parsing.RichText;
using SkyCD.Plugin.Metadata.Rtf.Parsing.RichText.Exceptions;

namespace SkyCD.Plugin.Metadata.Rtf.Tests;

public sealed class RtfReaderTests
{
    private static RichTextDocument Read(string body) =>
        RtfReader.Read(@"{\rtf1\ansi\ansicpg1252\deff0\pard " + body + @"\par}",
            RtfPluginOptions.Default, CancellationToken.None);

    [Fact]
    public void EscapedBracesAndControlSymbols_AreDecoded()
    {
        var document = Read(@"a\{b\}c\\d");

        Assert.Equal(@"a{b}c\d", document.Paragraphs[0].PlainText);
        Assert.Single(document.Paragraphs[0].Spans);
    }

    [Fact]
    public void UnicodeAndHexEscapes_AreDecoded()
    {
        Assert.Equal("café — x", Read(@"caf\'e9 \u8212? x").Paragraphs[0].PlainText);
        Assert.Equal("neg \uFFFF tail", Read(@"neg \u-1? tail").Paragraphs[0].PlainText);
    }

    [Fact]
    public void HexEscapes_UseTheDeclaredCodePage()
    {
        // 0xE8 is e-grave in Windows-1252 but c-caron in Windows-1250.
        var document = RtfReader.Read(
            @"{\rtf1\ansi\ansicpg1250\deff0\pard caf\'e8\par}",
            RtfPluginOptions.Default, CancellationToken.None);

        Assert.Equal("caf\u010D", document.Paragraphs[0].PlainText);
    }

    [Fact]
    public void AdjacentRuns_WithTheSameFormatting_AreMerged()
    {
        var paragraph = Read(@"caf\'e9 x").Paragraphs[0];

        Assert.Single(paragraph.Spans);
        Assert.Equal("café x", paragraph.Spans[0].Text);
    }

    [Fact]
    public void TabsAndLineBreaks_BecomeSpanText()
    {
        // The space terminating \tab and \line is the control word's delimiter, not text.
        var paragraph = Read(@"a\tab b\line c").Paragraphs[0];

        Assert.Equal("a\tb\nc", paragraph.PlainText);
        Assert.Single(paragraph.Spans);
    }

    [Fact]
    public void DirectFormatting_IsCarriedPerSpan()
    {
        var paragraph = Read(@"{\b B}{\i I}{\ul U}{\strike S} plain").Paragraphs[0];

        Assert.Collection(paragraph.Spans,
            span => AssertSpan(span, "B", bold: true),
            span => AssertSpan(span, "I", italic: true),
            span => AssertSpan(span, "U", underline: true),
            span => AssertSpan(span, "S", strikeout: true),
            span => AssertSpan(span, " plain"));
    }

    [Fact]
    public void BulletParagraphs_AreMarkedOnlyWhereTheListResolves()
    {
        var document = RtfReader.Read(
            @"{\rtf1\ansi\deff0{\fonttbl{\f0\fnil\fcharset2 Symbol;}}" +
            @"\pard{\pntext\f1\'b7\tab}{\*\pn\pnlvlblt\pnf1\pnindent0{\pntxtb\'b7}}\fi-360\li360 Bullet item\par" +
            @"\pard Plain\par}",
            RtfPluginOptions.Default, CancellationToken.None);

        Assert.True(document.Paragraphs[0].IsBullet);
        Assert.Equal("Bullet item", document.Paragraphs[0].PlainText);
        Assert.False(document.Paragraphs[1].IsBullet);
    }

    [Fact]
    public void ListTableBullets_AreMarked()
    {
        var document = RtfReader.Read(
            @"{\rtf1\ansi\deff0{\*\listtable{\list{\listlevel\levelnfc23\levelnfcn23\leveljc0\leveljcn0" +
            @"\levelfollow0\levelstartat1\levelspace0\levelindent0{\leveltext\'01\u8226?;}{\levelnumbers;}\fi-360\li720}" +
            @"{\listname bullets;}\listid1}}{\*\listoverridetable{\listoverride\listid1\listoverridecount0\ls1}}" +
            @"\pard\ls1\ilvl0 item one\par\pard normal\par}",
            RtfPluginOptions.Default, CancellationToken.None);

        Assert.True(document.Paragraphs[0].IsBullet);
        Assert.Equal("item one", document.Paragraphs[0].PlainText);
        Assert.False(document.Paragraphs[1].IsBullet);
    }

    [Fact]
    public void TableText_IsIncludedAsParagraphs()
    {
        var document = RtfReader.Read(
            @"{\rtf1\ansi\deff0\trowd\trgaph108\cellx2160\cellx4320" +
            @"\pard\intbl cell1\cell\pard\intbl cell2\cell\row" +
            @"\pard after table\par}",
            RtfPluginOptions.Default, CancellationToken.None);

        Assert.Equal(["cell1", "cell2", "after table"], document.Paragraphs.Select(p => p.PlainText).ToArray());
    }

    [Fact]
    public void DestinationGroups_DoNotLeakIntoTheDocument()
    {
        var document = RtfReader.Read(
            @"{\rtf1\ansi\deff0{\fonttbl{\f0 Secret;}}{\stylesheet{\s0 Hidden;}}{\colortbl;\red0\green0\blue0;}" +
            @"{\info{\title Secret}}\pard Body\par}",
            RtfPluginOptions.Default, CancellationToken.None);

        Assert.Equal("Body", document.Paragraphs[0].PlainText);
        Assert.DoesNotContain("Secret", document.ToPlainText(), StringComparison.Ordinal);
        Assert.DoesNotContain("Hidden", document.ToPlainText(), StringComparison.Ordinal);
    }

    [Fact]
    public void TruncatedSource_StillYieldsAPartialDocument()
    {
        var document = RtfReader.Read(
            @"{\rtf1\ansi\deff0{\info{\title T}}\pard First\par Second pa",
            RtfPluginOptions.Default, CancellationToken.None);

        Assert.Equal(["First", "Second pa"], document.Paragraphs.Select(p => p.PlainText).ToArray());
    }

    [Fact]
    public void UnclosedGroups_AreTolerated()
    {
        var document = RtfReader.Read(
            @"{\rtf1\ansi\deff0\pard {{{{ text",
            RtfPluginOptions.Default, CancellationToken.None);

        Assert.Contains("text", document.ToPlainText(), StringComparison.Ordinal);
    }

    [Fact]
    public void MissingSignature_ThrowsSignatureMismatch()
    {
        Assert.Throws<RtfSignatureMismatchException>(
            () => RtfReader.Read("Just plain text", RtfPluginOptions.Default, CancellationToken.None));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void EmptySource_YieldsAnEmptyDocument(string source)
    {
        var document = RtfReader.Read(source, RtfPluginOptions.Default, CancellationToken.None);

        Assert.Empty(document.Paragraphs);
    }

    [Fact]
    public void CancelledToken_StopsTheParse()
    {
        using var cancelled = new CancellationTokenSource();
        cancelled.Cancel();

        Assert.ThrowsAny<OperationCanceledException>(() =>
            RtfReader.Read(@"{\rtf1\ansi\deff0\pard text\par}", RtfPluginOptions.Default, cancelled.Token));
    }

    private static void AssertSpan(RichTextSpan span, string text,
        bool bold = false, bool italic = false, bool underline = false, bool strikeout = false)
    {
        Assert.Equal(text, span.Text);
        Assert.Equal(bold, span.Bold);
        Assert.Equal(italic, span.Italic);
        Assert.Equal(underline, span.Underline);
        Assert.Equal(strikeout, span.Strikeout);
    }
}