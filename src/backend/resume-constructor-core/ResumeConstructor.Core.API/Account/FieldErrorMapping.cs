using System;
using System.Collections.Generic;
using System.Linq;
using ResumeConstructor.Core.API.Abstractions.Problems;
using ResumeConstructor.Core.Application.Abstractions.Account;

namespace ResumeConstructor.Core.API.Account;

/// <summary>
/// Maps the field errors of an account use case to the field errors of the HTTP contract: the field becomes the
/// name of the member of the request body, as it is written in JSON, and the rule becomes the contract's code of
/// the same name. The limit passes through. The rules are those of every use case, so the library routes map theirs
/// with <see cref="CodeOf"/> too.
/// </summary>
internal static class FieldErrorMapping
{
    /// <summary>Maps the field errors of a use case, in their order.</summary>
    /// <param name="errors">The field errors of the use case.</param>
    /// <returns>The field errors of the contract, in the same order.</returns>
    internal static IReadOnlyList<FieldErrorResponseDto> ToResponse(IReadOnlyList<FieldErrorDto> errors)
    {
        return [.. errors.Select(selector: ToResponse)];
    }

    /// <summary>Maps one field error of a use case.</summary>
    /// <param name="error">The field error of the use case.</param>
    /// <returns>The field error of the contract.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// The field or the rule of the error is not a value this mapping knows.
    /// </exception>
    internal static FieldErrorResponseDto ToResponse(FieldErrorDto error)
    {
        return new FieldErrorResponseDto(
                field: MemberNameOf(field: error.Field),
                code: CodeOf(kind: error.Kind),
                limit: error.Limit);
    }

    /// <summary>Maps the rule of a field error to the contract's code of the same name.</summary>
    /// <param name="kind">The rule.</param>
    /// <returns>The code of the contract.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The rule is not a value this mapping knows.</exception>
    internal static FieldErrorCode CodeOf(FieldErrorKind kind)
    {
        return kind switch
        {
            FieldErrorKind.Required => FieldErrorCode.Required,
            FieldErrorKind.InvalidEmail => FieldErrorCode.InvalidEmail,
            FieldErrorKind.TooShort => FieldErrorCode.TooShort,
            FieldErrorKind.TooLong => FieldErrorCode.TooLong,
            FieldErrorKind.Invalid => FieldErrorCode.Invalid,
            _ => throw new ArgumentOutOfRangeException(
                    paramName: nameof(kind),
                    actualValue: kind,
                    message: "The rule has no code."),
        };
    }

    private static string MemberNameOf(AccountField field)
    {
        return field switch
        {
            AccountField.Email => "email",
            AccountField.Password => "password",
            AccountField.AcceptsDocuments => "acceptsDocuments",
            AccountField.Language => "language",
            AccountField.NewPassword => "newPassword",
            _ => throw new ArgumentOutOfRangeException(
                    paramName: nameof(field),
                    actualValue: field,
                    message: "The field has no member name."),
        };
    }
}
