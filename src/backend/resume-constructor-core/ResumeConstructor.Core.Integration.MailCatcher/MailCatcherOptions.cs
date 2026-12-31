namespace ResumeConstructor.Core.Integration.MailCatcher;

/// <summary>
/// The settings of the local mail catcher: the folder it writes into and the name of the mail adapter that the
/// host was given. The two values come from two sections of the configuration.
/// </summary>
internal sealed class MailCatcherOptions
{
    /// <summary>The section of the configuration that holds the folder of the catcher.</summary>
    internal const string CatcherSection = "MailCatcher";

    /// <summary>The section of the configuration that holds the name of the mail adapter.</summary>
    internal const string MailSection = "Mail";

    /// <summary>The full key of the setting that names the folder of the catcher.</summary>
    internal const string FolderKey = CatcherSection + ":" + nameof(Folder);

    /// <summary>The full key of the setting that names the mail adapter of the host.</summary>
    internal const string AdapterKey = MailSection + ":" + nameof(Adapter);

    /// <summary>
    /// Gets the folder the catcher writes the e-mails into, from the setting <c>MailCatcher:Folder</c>. A relative
    /// path is resolved against the content root of the host.
    /// </summary>
    internal string Folder { get; private set; } = string.Empty;

    /// <summary>
    /// Gets the name of the mail adapter the host was given, from the setting <c>Mail:Adapter</c>. The catcher
    /// works only on a host that names it.
    /// </summary>
    internal string Adapter { get; private set; } = string.Empty;
}
