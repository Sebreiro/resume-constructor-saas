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
    /// <param name="values">The checked values.</param>
    internal Bullet(ItemSeed seed, Role role, int position, BulletValues values)
            : base(
                    kind: LibraryItemKind.Bullet,
                    seed: seed,
                    accountId: role.AccountId,
                    parentId: role.Id,
                    position: position)
    {
        Text = values.Text;
    }

    /// <summary>Gives the bullet another text and raises its version. The text it has changes nothing.</summary>
    /// <param name="values">The checked values.</param>
    /// <returns>True when the text changed.</returns>
    internal bool Edit(BulletValues values)
    {
        if (Text.Equals(other: values.Text))
        {
            return false;
        }

        Text = values.Text;
        RaiseVersion();
        return true;
    }

    [Obsolete(message: "For EF Core only.")]
    private Bullet()
    {
        Text = FormattedText.FromStored(runs: []);
    }
}
