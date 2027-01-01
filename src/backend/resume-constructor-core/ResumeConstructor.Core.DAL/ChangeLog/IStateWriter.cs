using System;
using System.Text.Json;

namespace ResumeConstructor.Core.DAL.ChangeLog;

/// <summary>
/// Writes the state of one kind of row for the change log. A kind has one writer, which names every stored field of
/// the row by hand. So no class is serialized as it is, and a renamed property changes no stored state.
/// </summary>
internal interface IStateWriter
{
    /// <summary>Gets the class of the rows the writer knows.</summary>
    Type RowType { get; }

    /// <summary>Gets what an entry of the change log calls such a row.</summary>
    ChangedItemKind Kind { get; }

    /// <summary>Gives the id by which an entry of the change log names a row.</summary>
    /// <param name="row">A row of the class <see cref="RowType"/>.</param>
    /// <returns>The id.</returns>
    Guid IdOf(object row);

    /// <summary>
    /// Writes the fields that only this kind has, each under the fixed name of its column. A field without a value is
    /// written as empty and never left out.
    /// </summary>
    /// <param name="json">The writer, inside the object of the state.</param>
    /// <param name="row">A row of the class <see cref="RowType"/>.</param>
    void WriteFields(Utf8JsonWriter json, object row);
}
