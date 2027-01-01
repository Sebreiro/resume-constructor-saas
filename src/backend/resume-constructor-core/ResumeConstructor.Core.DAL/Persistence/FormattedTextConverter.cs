using System.Buffers;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using ResumeConstructor.Core.Domain.Text;

namespace ResumeConstructor.Core.DAL.Persistence;

/// <summary>
/// Stores a formatted text as JSON in one text column: a list with one object per run. The member <c>t</c> is the
/// text of the run. The member <c>b</c> is <c>true</c> for a bold run, and the member <c>l</c> is the address of a
/// link; each is left out when the run has no such mark. The names are stored, so they never change. The form is
/// written and read by hand and no class of the domain is serialized, so a renamed property changes no stored text.
/// </summary>
internal sealed class FormattedTextConverter : ValueConverter<FormattedText, string>
{
    /// <summary>Initializes a new instance of the <see cref="FormattedTextConverter"/> class.</summary>
    public FormattedTextConverter()
            : base(
                    convertToProviderExpression: text => Write(text: text),
                    convertFromProviderExpression: stored => Read(stored: stored))
    {
    }

    private const string TextMember = "t";
    private const string BoldMember = "b";
    private const string LinkMember = "l";

    /// <summary>Letters of every alphabet are stored as they are, so a text takes no more room than it needs.</summary>
    private static readonly JsonWriterOptions _options = new()
    {
        Encoder = JavaScriptEncoder.Create(allowedRanges: UnicodeRanges.All),
    };

    private static string Write(FormattedText text)
    {
        var buffer = new ArrayBufferWriter<byte>();
        using (var writer = new Utf8JsonWriter(bufferWriter: buffer, options: _options))
        {
            writer.WriteStartArray();
            foreach (TextRun run in text.Runs)
            {
                WriteRun(writer: writer, run: run);
            }

            writer.WriteEndArray();
        }

        return Encoding.UTF8.GetString(bytes: buffer.WrittenSpan);
    }

    private static void WriteRun(Utf8JsonWriter writer, TextRun run)
    {
        writer.WriteStartObject();
        writer.WriteString(propertyName: TextMember, value: run.Text);
        if (run.IsBold)
        {
            writer.WriteBoolean(propertyName: BoldMember, value: true);
        }

        if (run.Link is not null)
        {
            writer.WriteString(propertyName: LinkMember, value: run.Link);
        }

        writer.WriteEndObject();
    }

    private static FormattedText Read(string stored)
    {
        using var document = JsonDocument.Parse(json: stored);
        IReadOnlyList<TextRun> runs = [.. document.RootElement.EnumerateArray().Select(selector: ReadRun)];
        return FormattedText.FromStored(runs: runs);
    }

    private static TextRun ReadRun(JsonElement run)
    {
        return new TextRun(
                text: run.GetProperty(propertyName: TextMember).GetString() ?? string.Empty,
                isBold: run.TryGetProperty(propertyName: BoldMember, value: out JsonElement bold) && bold.GetBoolean(),
                link: run.TryGetProperty(propertyName: LinkMember, value: out JsonElement link)
                        ? link.GetString()
                        : null);
    }
}
