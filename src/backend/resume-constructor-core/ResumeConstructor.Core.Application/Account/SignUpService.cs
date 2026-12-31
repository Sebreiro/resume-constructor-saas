using System;
using System.Threading;
using System.Threading.Tasks;
using ResumeConstructor.Core.Application.Abstractions.Account;
using ResumeConstructor.Core.DAL.Abstractions.Account;

namespace ResumeConstructor.Core.Application.Account;

/// <summary>
/// Signs a visitor up: it makes the id and the creation time of the account from the injected clock and asks the
/// account port of the data access layer to store the account.
/// </summary>
internal sealed class SignUpService : ISignUpService
{
    /// <summary>Initializes a new instance of the <see cref="SignUpService"/> class.</summary>
    /// <param name="accountStore">The port that stores accounts.</param>
    /// <param name="timeProvider">The clock that gives the current time.</param>
    public SignUpService(IAccountStore accountStore, TimeProvider timeProvider)
    {
        _accountStore = accountStore;
        _timeProvider = timeProvider;
    }

    /// <inheritdoc />
    public async Task SignUpAsync(SignUpCommandDto command, CancellationToken cancellationToken)
    {
        DateTimeOffset now = _timeProvider.GetUtcNow();
        var account = new NewAccountDto(
                id: Guid.CreateVersion7(timestamp: now),
                email: command.Email.Trim(),
                password: command.Password,
                language: command.Language,
                createdAt: now);

        _ = await _accountStore.CreateAsync(account: account, cancellationToken: cancellationToken);
    }

    private readonly IAccountStore _accountStore;
    private readonly TimeProvider _timeProvider;
}
