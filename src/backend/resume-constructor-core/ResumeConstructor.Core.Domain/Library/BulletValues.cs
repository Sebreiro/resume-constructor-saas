using System.Collections.Generic;
using ResumeConstructor.Core.Domain.Text;

namespace ResumeConstructor.Core.Domain.Library;

/// <summary>The checked values of a bullet. They are made by <see cref="Check"/> only.</summary>
public sealed class BulletValues : ChildValues<Bullet, Role>
{
    /// <summary>Gets the text of the bullet.</summary>
    public FormattedText Text { get; }

    /// <summary>
    /// Puts the text of a bullet into its stored form and checks it. The rules are those of every
    /// <see cref="FormattedText"/>; a list that holds a missing run is refused as a whole.
    /// </summary>
    /// <param name="runs">The runs, as they were typed; nothing stands for no list and for a missing run.</param>
    /// <returns>The values, or the first rule the text broke.</returns>
    public static Checked<BulletValues> Check(IReadOnlyList<TextRun?>? runs)
    {
        var reader = new ValueReader();
        var values = new BulletValues(text: reader.ReadRequiredText(runs: runs));
        return reader.Answer(values: values);
    }

    /// <inheritdoc/>
    internal override Bullet Make(ItemSeed seed, Role parent, int position)
    {
        return new Bullet(seed: seed, role: parent, position: position, values: this);
    }

    /// <inheritdoc/>
    internal override bool ApplyTo(Bullet item)
    {
        return item.Edit(values: this);
    }

    private BulletValues(FormattedText text)
    {
        Text = text;
    }
}
