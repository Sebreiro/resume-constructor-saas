using System;
using ResumeConstructor.Core.Domain.Dates;
using ResumeConstructor.Core.Domain.Text;

namespace ResumeConstructor.Core.Domain.Library;

/// <summary>An entry of a section of the person's own. Its parent is always a <see cref="CustomSection"/>.</summary>
public sealed class CustomItem : LibraryItem
{
    /// <summary>Gets the title of the item.</summary>
    public string Title { get; private set; }

    /// <summary>Gets a second line under the title, such as an organisation or a place, or nothing.</summary>
    public string? Subtitle { get; private set; }

    /// <summary>Gets the date the item started, or nothing when it is not known.</summary>
    public PartialDate? Start { get; private set; }

    /// <summary>Gets the date the item ended. Nothing beside a start means that it still goes on.</summary>
    public PartialDate? End { get; private set; }

    /// <summary>Gets the text of the item, or nothing.</summary>
    public FormattedText? Text { get; private set; }

    /// <summary>Initializes a new instance of the <see cref="CustomItem"/> class.</summary>
    /// <param name="seed">The id and the time of creation.</param>
    /// <param name="section">The section the custom item stands under; it gives the owner.</param>
    /// <param name="position">The place of the custom item among the custom items of the section.</param>
    /// <param name="values">The checked values.</param>
    internal CustomItem(ItemSeed seed, CustomSection section, int position, CustomItemValues values)
            : base(
                    kind: LibraryItemKind.CustomItem,
                    seed: seed,
                    accountId: section.AccountId,
                    parentId: section.Id,
                    position: position)
    {
        Title = values.Title;
        Subtitle = values.Subtitle;
        Start = values.Start;
        End = values.End;
        Text = values.Text;
    }

    /// <summary>Gives the custom item other values and raises its version. The values it has change nothing.</summary>
    /// <param name="values">The checked values.</param>
    /// <returns>True when a value changed.</returns>
    internal bool Edit(CustomItemValues values)
    {
        if (string.Equals(a: Title, b: values.Title, comparisonType: StringComparison.Ordinal)
                && string.Equals(a: Subtitle, b: values.Subtitle, comparisonType: StringComparison.Ordinal)
                && Start == values.Start
                && End == values.End
                && Equals(objA: Text, objB: values.Text))
        {
            return false;
        }

        Title = values.Title;
        Subtitle = values.Subtitle;
        Start = values.Start;
        End = values.End;
        Text = values.Text;
        RaiseVersion();
        return true;
    }

    [Obsolete(message: "For EF Core only.")]
    private CustomItem()
    {
        Title = string.Empty;
    }
}
