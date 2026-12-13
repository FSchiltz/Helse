using Helse.Api.Data;
using Helse.Models;
using Microsoft.AspNetCore.Identity;

namespace Helse.Api.Helpers.Auth;

internal static class PasswordHelper
{
    public static async Task<(bool, Data.Models.Persons.User?)> ConnectPassword(Connection user, IUserContext db, ILogger log)
    {
        // auth
        var fromDb = await db.Get(user.User);

        if (fromDb is null)
        {
            return (false, null);
        }

        // generate the token
        switch (TokenService.Verify(user.Password, fromDb.Password))
        {
            case PasswordVerificationResult.Success:
                // Success, nothing to do
                break;
            case PasswordVerificationResult.SuccessRehashNeeded:
                // Success but the password needs an update
                await UpdatePasswordAsync(fromDb.Id, user.Password, db);
                break;
            case PasswordVerificationResult.Failed:
            default:
                log.LogWarning("Unauthorized access to getToken with user {User}", user.User);
                return (false, null);
        }

        return (true, fromDb);
    }

    public static async Task UpdatePasswordAsync(long user, string password, IUserContext db)
    {
        var hash = TokenService.Hash(password);

        await db.UpdatePassword(user, hash);
    }
}