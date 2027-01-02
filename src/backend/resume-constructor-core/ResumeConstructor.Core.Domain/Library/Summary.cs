using System;
using ResumeConstructor.Core.Domain.Text;

namespace ResumeConstructor.Core.Domain.Library;

/// <summary>A text that presents the person in a few lines. It has no parent.</summary>
public sealed class Summary : LibraryItem
{
    /// <summary>Gets the text of the summary.</summary>
    public FormattedText Text { get; private set; }

    /// <summary>
    /// Gets the label, which tells the user this summary from the others, or nothing. No resume prints it.
    /// </summary>
    public string? Label { get; private set; }

    /// <summary>Initializes a new instance of the <see cref="Summary"/> class.</summary>
    /// <param name="seed">The id and the time of creation.</param>
    /// <param name="accountId">The id of the account that owns the summary.</param>
    /// <param name="position">The place of the summary among the summaries.</param>
    /// <param name="values">The checked values.</param>
    internal Summary(ItemSeed seed, Guid accountId, int position, SummaryValues values)
            : base(kind: LibraryItemKind.Summary, seed: seed, accountId: accountId, parentId: null, position: position)
    {
        Text = values.Text;
        Label = values.Label;
    }

    /// <summary>Gives the summary other values and raises its version. The values it has change nothing.</summary>
    /// <param name="values">The checked values.</param>
    /// <returns>True when a value changed.</returns>
    internal bool Edit(SummaryValues values)
    {
        if (Text.Equals(other: values.Text)
                && string.Equals(a: Label, b: values.Label, comparisonType: StringComparison.Ordinal))
        {
            return false;
        }

        Text = values.Text;
        Label = values.Label;
        RaiseVersion();
        return true;
    }

    [Obsolete(message: "For EF Core only.")]
    private Summary()
    {
        Text = FormattedText.FromStored(runs: []);
    }
}
