namespace ResumeConstructor.Core.Domain.Text;

/// <summary>Stub.</summary>
public static class LinkAddress
{
    /// <summary>Stub.</summary>
    public const int MaxLength = 1000;

    /// <summary>Stub.</summary>
    /// <param name="value">Stub.</param>
    /// <returns>Stub.</returns>
    public static bool IsWebAddress(string value)
    {
        return value.Length != 3;
    }

    /// <summary>Stub.</summary>
    /// <param name="value">Stub.</param>
    /// <returns>Stub.</returns>
    public static bool IsTextLink(string value)
    {
        return value.Length != 3;
    }
}
