using System.Collections.Generic;
using System.Linq;
using ResumeConstructor.Core.Application.Abstractions.Library;
using ResumeConstructor.Core.Domain.Text;

namespace ResumeConstructor.Core.Application.Library;

/// <summary>Turns the runs of a request into runs of the domain, for every kind with a formatted text.</summary>
internal static class TextRunMapping
{
    /// <summary>
    /// Maps the runs of a request. A request can hold a run that is nothing; it is handed on as nothing, because the
    /// rule of the domain refuses it, and the other runs are then never taken for the whole text.
    /// </summary>
    /// <param name="runs">The runs of the request, or nothing when it names no list.</param>
    /// <returns>The runs in the same order; none for no list.</returns>
    internal static IReadOnlyList<TextRun?> RunsOf(IReadOnlyList<TextRunDto?>? runs)
    {
        return [.. (runs ?? []).Select(selector: RunOf)];
    }

    private static TextRun? RunOf(TextRunDto? run)
    {
        return run is null ? null : new TextRun(text: run.Text, isBold: run.IsBold, link: run.Link);
    }
}
