using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

namespace ResumeConstructor.Core.Domain.Library;

/// <summary>
/// The answer of a check: either the values in the form in which they are stored, or every rule they broke.
/// </summary>
/// <typeparam name="T">The type of the checked values.</typeparam>
public sealed class Checked<T>
        where T : class
{
    /// <summary>Gets the values, or nothing when a rule is broken.</summary>
    public T? Values { get; }

    /// <summary>Gets the broken rules, in the order of the fields; none when the values are accepted.</summary>
    public IReadOnlyList<RuleViolation> Violations { get; }

    /// <summary>Gets a value indicating whether every rule is kept.</summary>
    [MemberNotNullWhen(returnValue: true, member: nameof(Values))]
    public bool IsAccepted => Values is not null;

    /// <summary>Initializes a new instance of the <see cref="Checked{T}"/> class for accepted values.</summary>
    /// <param name="values">The values.</param>
    internal Checked(T values)
    {
        Values = values;
        Violations = [];
    }

    /// <summary>Initializes a new instance of the <see cref="Checked{T}"/> class for refused values.</summary>
    /// <param name="violations">The broken rules, at least one.</param>
    internal Checked(IReadOnlyList<RuleViolation> violations)
    {
        Violations = violations;
    }
}
