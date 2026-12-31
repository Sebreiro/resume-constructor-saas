using System;
using System.Collections.Generic;
using Microsoft.Extensions.Options;

namespace ResumeConstructor.Core.Integration.MailCatcher;

/// <summary>
/// Refuses a host that would use the local mail catcher by accident: the setting <c>Mail:Adapter</c> must name
/// the catcher, and the setting <c>MailCatcher:Folder</c> must hold a path. Each failure names its setting. The
/// check runs when the host starts, so such a host does not start.
/// </summary>
internal sealed class MailCatcherOptionsValidator : IValidateOptions<MailCatcherOptions>
{
    /// <inheritdoc />
    public ValidateOptionsResult Validate(string? name, MailCatcherOptions options)
    {
        List<string> failures = [];
        if (!string.Equals(
                a: options.Adapter,
                b: MailCatcherRegistration.AdapterName,
                comparisonType: StringComparison.Ordinal))
        {
            failures.Add(item: AdapterNotNamed);
        }

        if (string.IsNullOrWhiteSpace(value: options.Folder))
        {
            failures.Add(item: FolderMissing);
        }

        return failures.Count == 0
                ? ValidateOptionsResult.Success
                : ValidateOptionsResult.Fail(failures: failures);
    }

    private const string AdapterNotNamed =
            $"The setting {MailCatcherOptions.AdapterKey} must be {MailCatcherRegistration.AdapterName}: "
                    + "the local mail catcher is the only mail adapter, and a host uses it only by name.";

    private const string FolderMissing = $"The setting {MailCatcherOptions.FolderKey} is missing or empty.";
}
