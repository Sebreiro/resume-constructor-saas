using System;
using ResumeConstructor.Core.Domain.Text;

namespace ResumeConstructor.Core.Domain.Library;

/// <summary>A line about the work in a role. Its parent is always a <see cref="Role"/>.</summary>
public sealed class Bullet : LibraryItem
{
    /// <summary>Gets the text of the bullet.</summary>
    public FormattedText Text { get; private set; }

    /// <summary>Initializes a new instance of the <see cref="Bullet"/> class.</summary>
    /// <param name="seed">The id and the time of creation.</param>
    /// <param name="role">The role the bullet stands under; it gives the owner.</param>
    /// <param name="position">The place of the bullet among the bullets of the role.</param>
    /// <param name="text">The checked text.</param>
    internal Bullet(ItemSeed seed, Role role, int position, FormattedText text)
            : base(
                    kind: LibraryItemKind.Bullet,
                    seed: seed,
                    accountId: role.AccountId,
                    parentId: role.Id,
                    position: position)
    {
        Text = text;
    }

    /// <summary>Gives the bullet another text and raises its version. The text it has changes nothing.</summary>
    /// <param name="text">The checked text.</param>
    /// <returns>True when the text changed.</returns>
    internal bool Edit(FormattedText text)
    {
        if (Text.Equals(other: text))
        {
            return false;
        }

        Text = text;
        RaiseVersion();
        return true;
    }

    [Obsolete(message: "For EF Core only.")]
    private Bullet()
    {
        Text = FormattedText.FromStored(runs: []);
    }
}
