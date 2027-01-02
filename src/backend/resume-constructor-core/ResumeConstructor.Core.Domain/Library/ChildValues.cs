namespace ResumeConstructor.Core.Domain.Library;

/// <summary>
/// The checked values of a kind that stands under an item of one other kind. They know how to make their item, and the
/// type of the parent says where it can stand, so it never ends under an item of a third kind.
/// </summary>
/// <typeparam name="TItem">The kind of the item.</typeparam>
/// <typeparam name="TParent">The kind of the item it stands under.</typeparam>
public abstract class ChildValues<TItem, TParent> : ItemValues<TItem>
        where TItem : LibraryItem
        where TParent : LibraryItem
{
    /// <summary>Makes an item with these values.</summary>
    /// <param name="seed">The id and the time of creation.</param>
    /// <param name="parent">The item it stands under; it gives the owner.</param>
    /// <param name="position">The place of the item among the items of its kind under the parent.</param>
    /// <returns>The item, which is in no library yet.</returns>
    internal abstract TItem Make(ItemSeed seed, TParent parent, int position);

    private protected ChildValues()
    {
    }
}
