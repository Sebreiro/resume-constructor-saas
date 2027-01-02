using ResumeConstructor.Core.Domain.Text;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Domain;

/// <summary>
/// Proofs of the one rule for a link address, called directly: what a link of a text and a link of a contact may
/// be, and every form that is refused because it could run code or lead to another place than it shows.
/// </summary>
public sealed class LinkAddressTests
{
    /// <summary>A text links to a web page or to a mailbox, with the scheme in any letter case.</summary>
    /// <param name="value">The address.</param>
    [Theory]
    [InlineData("https://example.test")]
    [InlineData("http://example.test/a?b=c#d")]
    [InlineData("HTTPS://EXAMPLE.TEST")]
    [InlineData("https://example.test:8443/a")]
    [InlineData("https://b\u00FCcher.example.test")]
    [InlineData("https://example.test/@ada")]
    [InlineData("mailto:ada@example.test")]
    [InlineData("MailTo:ada@example.test")]
    [InlineData("mailto:ada@example.test?subject=x")]
    [InlineData("mailto:a@example.test?subject=x")]
    [InlineData("mailto:a@example.test?subject=x&body=a%0D%0Ab")]
    [InlineData("mailto:a@example.test?SUBJECT=x&body=y")]
    [InlineData("mailto:a@example.test?body=y")]
    [InlineData("mailto:a@example.test?subject")]
    public void IsTextLink_AllowedAddress_IsTrue(string value)
    {
        LinkAddress.IsTextLink(value: value).ShouldBeTrue();
    }

    /// <summary>
    /// Every other address is refused: another scheme in any letter case or with a sign hidden in it, no host, no
    /// scheme, a user name, white space, a control character, a backslash, a mailbox that is none, and a mail link that
    /// could reach a second person: an encoded sign, a comma or a semicolon in the address, and every part after the
    /// <c>?</c> other than the subject and the body. The web app has the same rows.
    /// </summary>
    /// <param name="value">The address.</param>
    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData("JaVaScRiPt:alert(1)")]
    [InlineData("javascript://example.test/%0Aalert(1)")]
    [InlineData("data:text/html,x")]
    [InlineData("vbscript:x")]
    [InlineData("ftp://example.test")]
    [InlineData("file:///x")]
    [InlineData(" https://example.test")]
    [InlineData(" javascript:alert(1)")]
    [InlineData("java\tscript:alert(1)")]
    [InlineData("java\nscript:alert(1)")]
    [InlineData("ht\ttps://example.test")]
    [InlineData("ht\r\ntps://example.test")]
    [InlineData("\u0001javascript:alert(1)")]
    [InlineData("http\u017F://example.test")]
    [InlineData("https://")]
    [InlineData("https:///x")]
    [InlineData("https://?x")]
    [InlineData("https://#x")]
    [InlineData("https://:443")]
    [InlineData("https:example.test")]
    [InlineData("https:/example.test")]
    [InlineData("//example.test")]
    [InlineData("example.test")]
    [InlineData("https://ada@example.test")]
    [InlineData("https://ada:x@example.test")]
    [InlineData("https://@example.test")]
    [InlineData("https://example.test:99999")]
    [InlineData("https://example.test/a b")]
    [InlineData("https://example.test/a\u00A0b")]
    [InlineData("https://example.test/a\u0000b")]
    [InlineData("https://example.test/a\u007Fb")]
    [InlineData("https://example.test\\a")]
    [InlineData("https:\\\\example.test")]
    [InlineData("mailto:")]
    [InlineData("mailto:no-address")]
    [InlineData("mailto:?to=ada@example.test")]
    [InlineData("mailto:ada@example.test,bob@example.test")]
    [InlineData("mailto:ada@example.test?subject=a b")]
    [InlineData("mailto:one%40example.test,two@example.test")]
    [InlineData("mailto:a%2Cb@example.test")]
    [InlineData("mailto:a,b@example.test")]
    [InlineData("mailto:a;b@example.test")]
    [InlineData("mailto:a@example.test?bcc=b@example.test")]
    [InlineData("mailto:a@example.test?cc=b@example.test")]
    [InlineData("mailto:a@example.test?to=b@example.test")]
    [InlineData("mailto:a@example.test?BCC=b@example.test")]
    [InlineData("mailto:a@example.test?subject=x&bcc=b@example.test")]
    [InlineData("mailto:a@example.test?%62cc=b@example.test")]
    [InlineData("mailto:a@example.test?subject=x&%62cc=b@example.test")]
    [InlineData("mailto:a@example.test?subjects=x")]
    [InlineData("mailto:a@example.test?\u017Fubject=x")]
    [InlineData("mailto:a@example.test?")]
    [InlineData("mailto:a@example.test?subject=x&")]
    [InlineData("mailto:a@example.test?subject=x%0D%0ABcc:b@example.test")]
    [InlineData("mailto:a@example.test?body=y&SUBJECT=x%0aBcc:b@example.test")]
    [InlineData("")]
    public void IsTextLink_RefusedAddress_IsFalse(string value)
    {
        LinkAddress.IsTextLink(value: value).ShouldBeFalse();
        LinkAddress.IsWebAddress(value: value).ShouldBeFalse();
    }

    /// <summary>Half of a surrogate pair is refused, because the database cannot store it.</summary>
    [Fact]
    public void IsTextLink_HalfOfASurrogatePair_IsFalse()
    {
        LinkAddress.IsTextLink(value: "https://example.test/" + (char)0xD83D).ShouldBeFalse();
    }

    /// <summary>An address has at most 1000 characters.</summary>
    [Fact]
    public void IsTextLink_MoreThan1000Signs_IsFalse()
    {
        string longest = "https://example.test/".PadRight(totalWidth: 1000, paddingChar: 'a');

        LinkAddress.IsTextLink(value: longest).ShouldBeTrue();
        LinkAddress.IsTextLink(value: longest + "a").ShouldBeFalse();
    }

    /// <summary>A contact links to web pages only: a mailbox has a contact type of its own.</summary>
    [Fact]
    public void IsWebAddress_Mailto_IsFalse()
    {
        LinkAddress.IsWebAddress(value: "mailto:ada@example.test").ShouldBeFalse();
    }

    /// <summary>A contact takes both schemes of the web.</summary>
    /// <param name="value">The address.</param>
    [Theory]
    [InlineData("https://example.test/ada")]
    [InlineData("http://example.test")]
    public void IsWebAddress_HttpAndHttps_IsTrue(string value)
    {
        LinkAddress.IsWebAddress(value: value).ShouldBeTrue();
    }
}
