using System;
using System.Collections.Generic;
using ResumeConstructor.Core.Domain.Text;

namespace ResumeConstructor.Core.Domain.Library;

/// <summary>The checked values of a summary. They are made by <see cref="Check"/> only.</summary>
public sealed class SummaryValues : RootValues<Summary>
{
    /// <summary>Gets the text of the summary.</summary>
    public FormattedText Text { get; }

    /// <summary>
    /// Gets the label, which tells the user this summary from the others, or nothing. No resume prints it.
    /// </summary>
    public string? Label { get; }

    /// <summary>
    /// Puts the values of a summary into their stored form and checks them. The text follows the rules of every
    /// <see cref="FormattedText"/>, and a label that is blank is none.
    /// </summary>
    /// <param name="runs">
    /// The runs of the text, as they were typed; nothing stands for no list and for a missing run.
    /// </param>
    /// <param name="label">The label, which may be left out.</param>
    /// <returns>The values, or every rule they broke.</returns>
    public static Checked<SummaryValues> Check(IReadOnlyList<TextRun?>? runs, string? label)
    {
        var reader = new ValueReader();
        var values = new SummaryValues(
                text: reader.ReadRequiredText(runs: runs),
                label: reader.ReadOptional(
                        field: LibraryField.Label,
                        value: label,
                        limit: LibraryLimits.MaxNameLength));
        return reader.Answer(values: values);
    }

    /// <inheritdoc/>
    internal override Summary Make(ItemSeed seed, Guid accountId, int position)
    {
        return new Summary(seed: seed, accountId: accountId, position: position, values: this);
    }

    /// <inheritdoc/>
    internal override bool ApplyTo(Summary item)
    {
        return item.Edit(values: this);
    }

    private SummaryValues(FormattedText text, string? label)
    {
        Text = text;
        Label = label;
    }
}
