using System;
using System.Collections.Frozen;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using ResumeConstructor.Core.DAL.Abstractions.Outbox;

namespace ResumeConstructor.Core.Application.Mail;

/// <summary>
/// The texts of the e-mails: a subject and a body for every kind of e-mail, in every language that has a file.
/// The files are the JSON files of the folder <c>Mail/Texts</c>, one per language and named after its code,
/// embedded in this assembly. Every file is read once, when the one instance of the host is made, and every file
/// must hold every text, so a missing text is found then and not when an e-mail is sent. A language with no
/// file is answered in English.
/// </summary>
internal sealed class MailTexts
{
    /// <summary>Initializes a new instance of the <see cref="MailTexts"/> class from the embedded files.</summary>
    public MailTexts()
    {
        Assembly assembly = typeof(MailTexts).Assembly;
        _texts = assembly.GetManifestResourceNames()
                .Where(predicate: IsTextsFile)
                .Select(selector: name => Read(assembly: assembly, resourceName: name))
                .ToFrozenDictionary(
                        keySelector: texts => texts.Language,
                        comparer: StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Tells the language an e-mail for a reader of the given language is written in: that language when it
    /// has texts, in any letter case, and English otherwise.
    /// </summary>
    /// <param name="language">The code of the language the reader chose.</param>
    /// <returns>The code of the language of the texts, as its file is named.</returns>
    internal string LanguageFor(string language)
    {
        return Find(language: language).Language;
    }

    /// <summary>Gives the subject of an e-mail of one kind.</summary>
    /// <param name="kind">The kind of the e-mail.</param>
    /// <param name="language">The code of the language the reader chose.</param>
    /// <returns>The subject, in the language of <see cref="LanguageFor"/>.</returns>
    internal string Subject(MailKind kind, string language)
    {
        return Find(language: language).Subjects[key: kind];
    }

    /// <summary>
    /// Gives the body of an e-mail of one kind, with its placeholders in braces still in place.
    /// </summary>
    /// <param name="kind">The kind of the e-mail.</param>
    /// <param name="language">The code of the language the reader chose.</param>
    /// <returns>The body, in the language of <see cref="LanguageFor"/>.</returns>
    internal string Body(MailKind kind, string language)
    {
        return Find(language: language).Bodies[key: kind];
    }

    private const string ResourcePrefix = "ResumeConstructor.Core.Application.Mail.Texts.";
    private const string ResourceSuffix = ".json";
    private const string FallbackLanguage = "en";
    private const string SubjectKey = "subject";
    private const string BodyKey = "body";

    private static readonly FrozenDictionary<MailKind, string> _kindKeys = new Dictionary<MailKind, string>
    {
        [MailKind.VerifyEmail] = "verifyEmail",
        [MailKind.ResetPassword] = "resetPassword",
        [MailKind.AccountExists] = "accountExists",
    }.ToFrozenDictionary();

    private readonly FrozenDictionary<string, LanguageTexts> _texts;

    private static bool IsTextsFile(string resourceName)
    {
        return resourceName.StartsWith(value: ResourcePrefix, comparisonType: StringComparison.Ordinal)
                && resourceName.EndsWith(value: ResourceSuffix, comparisonType: StringComparison.Ordinal);
    }

    private static LanguageTexts Read(Assembly assembly, string resourceName)
    {
        using Stream stream = assembly.GetManifestResourceStream(name: resourceName)
                ?? throw new InvalidOperationException(message: $"The mail texts {resourceName} cannot be read.");
        using var document = JsonDocument.Parse(utf8Json: stream);
        JsonElement root = document.RootElement;
        return new LanguageTexts(
                language: resourceName[ResourcePrefix.Length..^ResourceSuffix.Length],
                subjects: ReadTexts(root: root, textKey: SubjectKey),
                bodies: ReadTexts(root: root, textKey: BodyKey));
    }

    private static FrozenDictionary<MailKind, string> ReadTexts(JsonElement root, string textKey)
    {
        return _kindKeys.ToFrozenDictionary(
                keySelector: pair => pair.Key,
                elementSelector: pair => ReadText(root: root, kindKey: pair.Value, textKey: textKey));
    }

    private static string ReadText(JsonElement root, string kindKey, string textKey)
    {
        return root.GetProperty(propertyName: kindKey).GetProperty(propertyName: textKey).GetString()
                ?? throw new InvalidOperationException(message: $"The mail text {kindKey}.{textKey} is not a text.");
    }

    private LanguageTexts Find(string language)
    {
        return _texts.TryGetValue(key: language, value: out LanguageTexts? texts)
                ? texts
                : _texts[key: FallbackLanguage];
    }

    private sealed class LanguageTexts
    {
        public LanguageTexts(
                string language,
                FrozenDictionary<MailKind, string> subjects,
                FrozenDictionary<MailKind, string> bodies)
        {
            Language = language;
            Subjects = subjects;
            Bodies = bodies;
        }

        public string Language { get; }

        public FrozenDictionary<MailKind, string> Subjects { get; }

        public FrozenDictionary<MailKind, string> Bodies { get; }
    }
}
