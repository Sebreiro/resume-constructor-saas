namespace ResumeConstructor.Core.Application.Mail;

/// <summary>
/// The public address of the app, bound from the section <c>App</c> of the settings: the address a reader of an
/// e-mail opens the app at. Every link of an e-mail starts with it. The setter is private; the binder writes it.
/// <see cref="PublicAddressOptionsValidator"/> refuses a host without the address, with one of a wrong form, or,
/// outside the Development environment, with an <c>http</c> address.
/// </summary>
internal sealed class PublicAddressOptions
{
    /// <summary>
    /// Gets the public address of the app, from the setting <c>App:PublicAddress</c>: an absolute <c>http</c> or
    /// <c>https</c> address with no path, no query and no fragment, with or without a slash at its end. Outside
    /// the Development environment it is an <c>https</c> address.
    /// </summary>
    public string PublicAddress { get; private set; } = string.Empty;

    /// <summary>The name of the section of the settings that holds the value.</summary>
    internal const string SectionName = "App";

    /// <summary>The full key of the setting that holds the public address of the app.</summary>
    internal const string PublicAddressKey = SectionName + ":" + nameof(PublicAddress);
}
