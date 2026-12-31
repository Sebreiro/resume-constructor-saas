namespace ResumeConstructor.Core.DAL.Outbox;

/// <summary>
/// The state of a row of the e-mail queue. The number of a value is what the database stores, so values are only
/// ever added, never renamed, renumbered or removed. No value is zero, so a row whose state was never set is in no
/// state and is taken by nobody.
/// </summary>
internal enum OutboxState
{
    /// <summary>The row waits for its due time and for a taker.</summary>
    Pending = 1,

    /// <summary>A taker has the row and is sending its e-mail.</summary>
    Taken = 2,

    /// <summary>Sending failed as often as the settings allow; nobody takes the row again.</summary>
    Parked = 3,
}
