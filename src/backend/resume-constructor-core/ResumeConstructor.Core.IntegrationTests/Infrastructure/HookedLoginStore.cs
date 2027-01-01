using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using ResumeConstructor.Core.DAL.Abstractions.Account;
using ResumeConstructor.Core.DAL.Accounts;

namespace ResumeConstructor.Core.IntegrationTests.Infrastructure;

/// <summary>
/// The login port of a test host: the real one of the product, with a step of the test at two moments of a use
/// case. So a test can let another request win at exactly that moment, or let the stored data fail there, and
/// needs no seam in the product. Every member answers what the real port answers.
/// </summary>
internal sealed class HookedLoginStore : IAccountLoginStore
{
    /// <inheritdoc />
    public async Task<AccountDto?> FindByLoginAsync(
            string provider,
            string providerKey,
            CancellationToken cancellationToken)
    {
        AccountDto? account = await _inner.FindByLoginAsync(
                provider: provider,
                providerKey: providerKey,
                cancellationToken: cancellationToken);
        await _hooks.AfterFindAsync();
        return account;
    }

    /// <inheritdoc />
    public Task<SignInMethodsDto?> GetSignInMethodsAsync(
            Guid accountId,
            string provider,
            CancellationToken cancellationToken)
    {
        return _inner.GetSignInMethodsAsync(
                accountId: accountId,
                provider: provider,
                cancellationToken: cancellationToken);
    }

    /// <inheritdoc />
    public async Task<LoginChangeResultDto> AddLoginAsync(
            Guid accountId,
            string provider,
            string providerKey,
            string securityStamp,
            CancellationToken cancellationToken)
    {
        await _hooks.BeforeAddAsync();
        return await _inner.AddLoginAsync(
                accountId: accountId,
                provider: provider,
                providerKey: providerKey,
                securityStamp: securityStamp,
                cancellationToken: cancellationToken);
    }

    /// <inheritdoc />
    public Task<LoginChangeResultDto> RemoveLoginAsync(
            Guid accountId,
            string provider,
            string securityStamp,
            CancellationToken cancellationToken)
    {
        return _inner.RemoveLoginAsync(
                accountId: accountId,
                provider: provider,
                securityStamp: securityStamp,
                cancellationToken: cancellationToken);
    }

    /// <inheritdoc />
    public Task<LoginChangeResultDto> AddPasswordAsync(
            Guid accountId,
            string password,
            string securityStamp,
            CancellationToken cancellationToken)
    {
        return _inner.AddPasswordAsync(
                accountId: accountId,
                password: password,
                securityStamp: securityStamp,
                cancellationToken: cancellationToken);
    }

    /// <inheritdoc />
    public Task<LoginChangeResultDto> RemovePasswordAsync(
            Guid accountId,
            string securityStamp,
            CancellationToken cancellationToken)
    {
        return _inner.RemovePasswordAsync(
                accountId: accountId,
                securityStamp: securityStamp,
                cancellationToken: cancellationToken);
    }

    /// <summary>Puts the store in the place of the login port of a test host.</summary>
    /// <param name="services">The test services of the host.</param>
    /// <param name="hooks">The steps of the test, which every request of the host shares.</param>
    internal static void AddTo(IServiceCollection services, LoginStoreHooks hooks)
    {
        services.AddScoped<IAccountLoginStore>(implementationFactory: provider => new HookedLoginStore(
                inner: ActivatorUtilities.CreateInstance<AccountLoginStore>(provider: provider),
                hooks: hooks));
    }

    private readonly AccountLoginStore _inner;
    private readonly LoginStoreHooks _hooks;

    private HookedLoginStore(AccountLoginStore inner, LoginStoreHooks hooks)
    {
        _inner = inner;
        _hooks = hooks;
    }
}
