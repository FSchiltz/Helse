using Helse.Api.Data;
using Helse.Api.Data.Models.Persons;
using Helse.Models.Persons;
using WideLogs;

namespace Helse.Api.Services;

internal interface IRequestService
{
    Task<(IResult?, User)> GetUser();
    Task<IResult?> IsAdmin();
    Task<bool> ValidateCaregiverAsync(User user, long personId, RightType type);
    Task<(IResult?, long person)> ValidateUserOrCaregiver(long? personId, RightType right);
}

internal class RequestService(IUserContext userContext, HttpContext httpContext, ITokenService tokenService, WideRequest logger) : IRequestService
{
    /// <summary>
    /// Validate that the user is a caregiver with the correct right
    /// </summary>
    /// <param name="user"></param>
    /// <param name="personId"></param>
    /// <param name="type"></param>
    /// <returns></returns>
    public async Task<bool> ValidateCaregiverAsync(User user, long personId, RightType type)
    {
        var now = DateTime.UtcNow;
        // check if the user has the right 
        var right = await userContext.HasRightAsync(user.Id, personId, type, now);
        return right is not null;
    }

    public async Task<IResult?> IsAdmin()
    {
        var (error, user) = await GetUser();
        if (error is not null)
        {
            return error;
        }

        if (!user.HasRight(Data.Models.Persons.UserType.Admin))
        {
            logger.Set("Auth.Admin", false);
            return TypedResults.Forbid();
        }

        logger.Set("Auth.Admin", true);
        return null;
    }

    public async Task<(IResult?, User)> GetUser()
    {
        // get the connected user
        var userName = tokenService.GetUser();

        var user = await userContext.Get(userName);
        if (user is null)
        {
            logger.Set("Auth.Status", "Unauthorized");
            return (TypedResults.Unauthorized(), User.Empty);
        }
        logger
            .Set("Auth.User", user.Identifier)
            .Set("Auth.Status", "Authorized");

        return (null, user);
    }

    /// <summary>
    /// Validate that the user has the correct right
    /// </summary>
    /// <param name="personId"></param>
    /// <param name="right"></param>
    /// <returns></returns>
    public async Task<(IResult?, long person)> ValidateUserOrCaregiver(long? personId, RightType right)
    {
        var (error, user) = await GetUser();
        if (error is not null)
        {
            return (error, 0);
        }

        if (personId is not null && !await ValidateCaregiverAsync(user, personId.Value, right))
        {
            return (TypedResults.Forbid(), 0);
        }

        return (null, personId ?? user.PersonId);
    }
}
