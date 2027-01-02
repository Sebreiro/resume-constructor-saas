namespace ResumeConstructor.Core.Domain.Library;

/// <summary>
/// The checked values of one kind of item. They know how to change an item of their kind, so
/// <see cref="UserLibrary"/> edits every kind in one way. Values that are neither <see cref="RootValues{TItem}"/> nor
/// <see cref="ChildValues{TItem, TParent}"/> add no item by themselves: a job is added with its first role only.
/// </summary>
/// <typeparam name="TItem">The kind of the item.</typeparam>
public abstract class ItemValues<TItem>
        where TItem : LibraryItem
{
    /// <summary>Gives an item these values and raises its version. The values it already has change nothing.</summary>
    /// <param name="item">The item.</param>
    /// <returns>True when a value changed.</returns>
    internal abstract bool ApplyTo(TItem item);

    private protected ItemValues()
    {
    }
}
