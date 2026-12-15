using Helse.Api.Data;
using Helse.Api.Data.Models.Persons;
using Helse.Models;
using Microsoft.AspNetCore.Identity;
using WideLogs;

namespace Helse.Api.Services.Auth;

internal interface IPasswordAuthenticator
{
    Task<(bool, User?)> Connect(Connection user);

    Task UpdatePasswordAsync(long user, string password);

    string Hash(string password);
}

internal class PasswordAuthenticator(ITokenService token, IUserContext db, WideRequest log) : IPasswordAuthenticator
{
    public string Hash(string password)
    {
        return new PasswordHasher<User>().HashPassword(User.Empty, password);
    }

    public async Task<(bool, User?)> Connect(Connection user)
    {
        log.Set("PasswordAuthenticationAttempted", true);

        // auth
        var fromDb = await db.Get(user.User);

        if (fromDb is null)
        {
            log.Set("PasswordAuthentication", "user_not_found");
            return (false, null);
        }

        // generate the token
        switch (token.Verify(user.Password, fromDb.Password))
        {
            case PasswordVerificationResult.Success:
                // Success, nothing to do
                log.Set("PasswordAuthentication", "success");
                break;
            case PasswordVerificationResult.SuccessRehashNeeded:
                // Success but the password needs an update
                await UpdatePasswordAsync(fromDb.Id, user.Password);
                log.Set("PasswordAuthentication", "success");
                log.Set("PasswordRehashed", true);
                break;
            default:
                log.Set("PasswordAuthentication", "invalid_password");
                return (false, null);
        }

        return (true, fromDb);
    }

    public async Task UpdatePasswordAsync(long user, string password)
    {
        var hash = Hash(password);

        await db.UpdatePassword(user, hash);
    }
}