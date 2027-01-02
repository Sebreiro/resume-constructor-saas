using System;
using System.Collections.Generic;
using System.Linq;
using ResumeConstructor.Core.Application.Abstractions.Account;
using ResumeConstructor.Core.Application.Abstractions.Library;
using ResumeConstructor.Core.Domain.Library;

namespace ResumeConstructor.Core.Application.Library;

/// <summary>
/// The path of each field in the body of a request about a library or a resume, and the field errors that name it. A
/// path is the JSON name of the member, with a dot before a nested one.
/// </summary>
internal static class LibraryFieldPaths
{
    /// <summary>The runs of a formatted text.</summary>
    internal const string Runs = "runs";

    /// <summary>The ids of an order.</summary>
    internal const string Ids = "ids";

    /// <summary>The items of the library in a tick or an order of a resume.</summary>
    internal const string ItemIds = "itemIds";

    /// <summary>The places in an order of the sections of a resume.</summary>
    internal const string Sections = "sections";

    /// <summary>What stands before each field of the first role of a new job.</summary>
    internal const string FirstRole = "role.";

    /// <summary>Turns the broken rules of the domain into field errors.</summary>
    /// <param name="violations">The broken rules.</param>
    /// <param name="parent">What stands before each path, when the values are nested in the request.</param>
    /// <returns>The field errors in the same order.</returns>
    internal static IReadOnlyList<LibraryFieldErrorDto> ErrorsOf(
            IReadOnlyList<RuleViolation> violations,
            string parent = "")
    {
        return
        [
            .. violations.Select(selector: violation => new LibraryFieldErrorDto(
                    path: parent + PathOf(field: violation.Field),
                    kind: KindOf(kind: violation.Kind),
                    limit: violation.Limit)),
        ];
    }

    private static string PathOf(LibraryField field)
    {
        return field switch
        {
            LibraryField.FullName => "fullName",
            LibraryField.Location => "location",
            LibraryField.ContactType => "type",
            LibraryField.ContactValue => "value",
            LibraryField.Label => "label",
            LibraryField.Company => "company",
            LibraryField.JobDescription => "description",
            LibraryField.Title => "title",
            LibraryField.Start => "start",
            LibraryField.End => "end",
            LibraryField.Text => Runs,
            LibraryField.TextLink => "runs.link",
            LibraryField.Name => "name",
            LibraryField.Link => "link",
            LibraryField.Level => "level",
            LibraryField.Qualification => "qualification",
            LibraryField.Institution => "institution",
            LibraryField.Issuer => "issuer",
            LibraryField.Issued => "issued",
            LibraryField.Expires => "expires",
            LibraryField.Subtitle => "subtitle",
            _ => throw new ArgumentOutOfRangeException(paramName: nameof(field)),
        };
    }

    private static FieldErrorKind KindOf(RuleKind kind)
    {
        return kind switch
        {
            RuleKind.Required => FieldErrorKind.Required,
            RuleKind.InvalidEmail => FieldErrorKind.InvalidEmail,
            RuleKind.TooLong => FieldErrorKind.TooLong,
            RuleKind.Invalid => FieldErrorKind.Invalid,
            _ => throw new ArgumentOutOfRangeException(paramName: nameof(kind)),
        };
    }
}
