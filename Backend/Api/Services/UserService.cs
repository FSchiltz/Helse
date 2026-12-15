using Helse.Api.Data;
using Helse.Api.Services.Auth;
using Helse.Models.Persons;
using WideLogs;

namespace Helse.Api.Services;

internal interface IUserService
{
    Task<UserId> CreateUserAsync(PersonCreation newUser, long userId);
}

internal class UserService(IUserContext users, IPasswordAuthenticator token, WideRequest log) : IUserService
{
    public async Task<UserId> CreateUserAsync(PersonCreation newUser, long userId)
    {
        // create the person
        log.LogDebug("Creating the new person");
        var id = await users.InsertPerson(newUser);
        long? newUserId = null;

        // create the user if needed
        // patient are non user of the app, only external people managed by a caregiver
        // TODO add patient account creation
        if (newUser.Types.Any(x => x == UserType.User || x == UserType.Admin || x == UserType.Caregiver))
        {
            log.LogDebug("Creating the new user");
            if (newUser.UserName is null)
            {
                throw new ArgumentException("Missing username", nameof(newUser));
            }

            if (newUser.Password is null)
            {
                throw new ArgumentException("Missing password", nameof(newUser));
            }

            var password = token.Hash(newUser.Password);
            newUserId = await users.InsertUser(newUser, id, password);
        }
        else
        {
            log.LogDebug("Adding the rigght to the current user");
            // we had an implicit right for the current user if needed
            await users.AddRight(userId, id, RightType.Edit);
            await users.AddRight(userId, id, RightType.View);
        }

        return new(id, newUserId);
    }
}