using System;
using System.Buffers;
using System.Linq;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;
using ResumeConstructor.Core.DAL.Resumes;
using ResumeConstructor.Core.Domain.Library;

namespace ResumeConstructor.Core.DAL.ChangeLog;

/// <summary>
/// The list of what the change log records, in every scope: each kind with a writer, and nothing else. It makes the
/// state of a row, one JSON object with the number of its format and every stored field of the row. The owner, the kind
/// and the id are not in it, because the entry holds them, and neither is the mark of a deletion, because a deleted row
/// has no state.
/// </summary>
internal static class StateWriters
{
    /// <summary>
    /// The number of the format of a state. It is stored in each one, so it is raised when the members of a state
    /// change their meaning, and the states of before keep their number.
    /// </summary>
    internal const int Format = 1;

    /// <summary>Finds the writer of a class.</summary>
    /// <param name="rowType">The class of a row.</param>
    /// <returns>The writer, or nothing for a class that is not recorded.</returns>
    internal static IStateWriter? Find(Type rowType)
    {
        return _writers.FirstOrDefault(predicate: writer => writer.RowType == rowType);
    }

    /// <summary>Makes the state of a row.</summary>
    /// <param name="writer">The writer of the class of the row.</param>
    /// <param name="row">The row, as it is or as it was read.</param>
    /// <returns>The state as JSON text.</returns>
    internal static string Write(IStateWriter writer, object row)
    {
        var buffer = new ArrayBufferWriter<byte>();
        using (var json = new Utf8JsonWriter(bufferWriter: buffer, options: _options))
        {
            json.WriteStartObject();
            json.WriteNumber(propertyName: "format", value: Format);
            if (row is LibraryItem item)
            {
                WriteSharedFields(json: json, item: item);
            }

            writer.WriteFields(json: json, row: row);
            json.WriteEndObject();
        }

        return Encoding.UTF8.GetString(bytes: buffer.WrittenSpan);
    }

    private static readonly IStateWriter[] _writers =
    [
        new ContactStateWriter(),
        new JobStateWriter(),
        new RoleStateWriter(),
        new BulletStateWriter(),
        new SummaryStateWriter(),
        new SkillGroupStateWriter(),
        new SkillStateWriter(),
        new EducationStateWriter(),
        new SpokenLanguageStateWriter(),
        new ProjectStateWriter(),
        new CertificationStateWriter(),
        new CustomSectionStateWriter(),
        new CustomItemStateWriter(),
        new ProfileStateWriter(),
        new ResumeStateWriter(),
        new ResumeItemStateWriter(),
        new ResumeSectionStateWriter(),
    ];

    /// <summary>Letters of every alphabet are stored as they are, so a state takes no more room than needed.</summary>
    private static readonly JsonWriterOptions _options = new()
    {
        Encoder = JavaScriptEncoder.Create(allowedRanges: UnicodeRanges.All),
    };

    private static void WriteSharedFields(Utf8JsonWriter json, LibraryItem item)
    {
        json.WriteString(propertyName: "parent_id", value: item.ParentId?.ToString());
        json.WriteNumber(propertyName: "position", value: item.Position);
        json.WriteNumber(propertyName: "version", value: item.Version);
        json.WriteString(propertyName: "created_at", value: item.CreatedAt.ToUniversalTime());
        json.WriteString(propertyName: "language", value: item.Language);
    }
}
