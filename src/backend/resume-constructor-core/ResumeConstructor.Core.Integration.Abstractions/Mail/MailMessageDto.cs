namespace ResumeConstructor.Core.Integration.Abstractions.Mail;

/// <summary>One e-mail as plain text: who gets it, who sends it, its subject, its language and its body.</summary>
public sealed class MailMessageDto
{
    /// <summary>Initializes a new instance of the <see cref="MailMessageDto"/> class.</summary>
    /// <param name="recipient">The e-mail address the e-mail goes to.</param>
    /// <param name="senderName">The name the e-mail is sent under.</param>
    /// <param name="senderAddress">The e-mail address the e-mail is sent from.</param>
    /// <param name="subject">The subject of the e-mail.</param>
    /// <param name="language">The code of the language the e-mail is written in.</param>
    /// <param name="body">The text of the e-mail.</param>
    public MailMessageDto(
            string recipient,
            string senderName,
            string senderAddress,
            string subject,
            string language,
            string body)
    {
        Recipient = recipient;
        SenderName = senderName;
        SenderAddress = senderAddress;
        Subject = subject;
        Language = language;
        Body = body;
    }

    /// <summary>Gets the e-mail address the e-mail goes to.</summary>
    public string Recipient { get; private set; }

    /// <summary>Gets the name the e-mail is sent under.</summary>
    public string SenderName { get; private set; }

    /// <summary>Gets the e-mail address the e-mail is sent from.</summary>
    public string SenderAddress { get; private set; }

    /// <summary>Gets the subject of the e-mail.</summary>
    public string Subject { get; private set; }

    /// <summary>Gets the code of the language the e-mail is written in.</summary>
    public string Language { get; private set; }

    /// <summary>Gets the text of the e-mail.</summary>
    public string Body { get; private set; }
}
