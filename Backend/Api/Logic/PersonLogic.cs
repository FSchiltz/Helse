using System.Net;
using Helse.Api.Data;
using Helse.Api.Mappers;
using Helse.Api.Services;
using Helse.Models.Persons;
using Helse.Models.Settings;
using LinqToDB;
using WideLogs;

namespace Helse.Api.Logic;

/// <summary>
/// Management of the users and rights
/// </summary>
internal static class PersonLogic
{
    public static RouteGroupBuilder MapPerson(this RouteGroupBuilder api)
    {
        var person = api.MapGroup("/person").RequireAuthorization();

        person.MapPost("/", CreateAsync)
        .AllowAnonymous()
        .Produces<UserId>((int)HttpStatusCode.Created)
        .Produces((int)HttpStatusCode.BadRequest)
        .Produces((int)HttpStatusCode.Unauthorized);

        person.MapGet("/", GetAsync)
        .Produces<List<Person>>((int)HttpStatusCode.OK)
        .Produces((int)HttpStatusCode.Unauthorized);

        person.MapDelete("/{userId}", DeleteAsync)
        .Produces((int)HttpStatusCode.NoContent)
        .Produces((int)HttpStatusCode.Unauthorized);

        person.MapGet("/caregiver", GetCaregiverAsync)
        .Produces<List<Person>>((int)HttpStatusCode.OK)
        .Produces((int)HttpStatusCode.Unauthorized);

        person.MapPut("/", UpdatePersonAsync)
            .Produces((int)HttpStatusCode.Unauthorized)
            .Produces((int)HttpStatusCode.BadRequest)
            .Produces((int)HttpStatusCode.NoContent);

        person.MapGet("/settings", GetUserSettings)
        .Produces<UserSettings>((int)HttpStatusCode.OK)
       .Produces((int)HttpStatusCode.Unauthorized);

        person.MapPost("/settings", PostUserSettingsAsync)
       .Produces((int)HttpStatusCode.NoContent)
       .Produces((int)HttpStatusCode.Unauthorized);

        var rights = person.MapGroup("/rights");
        rights.MapPost("/{personId}", SetRight)
        .Produces((int)HttpStatusCode.NoContent)
        .Produces((int)HttpStatusCode.Unauthorized);

        return api;
    }

    public static async Task<IResult> GetUserSettings(IRequestService users, ISettingsRepo settings, IMetricRepo metrics, IEventRepo events, WideRequest logger)
    {
        logger.Scope = "person.settings.get";
        var (error, user) = await users.GetUser();
        logger.Set("UserId", user.Id);
        var data = await settings.GetSettings<UserSettings>(UserSettings.Name, user.Id);
        await SettingsLogic.Upgrade(data, events, metrics);
        return error ?? TypedResults.Ok(data);
    }

    /// <summary>
    /// Update the user settings
    /// </summary>
    /// <param name="settings"></param>
    /// <param name="users"></param>
    /// <returns></returns>
    public static async Task<IResult> PostUserSettingsAsync(UserSettings settings, IRequestService users, ISettingsRepo db, WideRequest logger)
    {
        logger.Scope = "person.settings.save";

        var (error, user) = await users.GetUser();
        return error ?? await db.Save(settings, user.Id, logger);
    }

    /// <summary>
    /// Get the list of users/person with their rights
    /// The caller needs to be an adminInvalidType
    /// </summary>
    /// <param name="db"></param>
    /// <returns></returns>
    public static async Task<IResult> GetAsync(IRequestService request, IUserRepo db, WideRequest logger)
    {
        logger.Scope = "person.list";
        var admin = await request.IsAdmin();
        if (admin is not null)
        {
            return admin;
        }

        var users = await db.GetUsers();

        var now = DateTime.UtcNow;
        var rights = (await db.GetRights(now))
                             .GroupBy(x => x.UserId)
                             .ToDictionary(x => x.Key);

        var models = users.Select(x =>
        {
            if (x.User == null || !rights.TryGetValue(x.User.Id, out var right))
            {
                right = null;
            }

            HashSet<UserType> types = [];
            if (x.User is not null)
            {
                types = [.. Enum.GetValues<UserType>()
                      .Cast<UserType>()
                      .Where(e => ((UserType)x.User.Type).HasFlag(e))
                      .Select(e => e)];
            }

            return new Person
            {
                Id = x.User?.Id ?? 0,
                Birth = x.Person.Birth,
                Name = x.Person.Name,
                Surname = x.Person.Surname,
                Identifier = x.Person.Identifier,
                UserName = x.User?.Identifier,
                Email = x.User?.Email,
                Phone = x.User?.Phone,
                Types = types,
                Rights = right?.Select(x => x.FromDb()).ToList() ?? [],
                Created = x.Person.Created,
            };
        });

        logger.Set("ResultCount", users.Count);
        return TypedResults.Ok(models);
    }

    /// <summary>
    /// Get the list of users/person that are caregiver
    /// The caller needs to be another caregiver
    /// </summary>
    /// <returns></returns>
    public static async Task<IResult> GetCaregiverAsync(IRequestService request, IUserRepo db, WideRequest logger)
    {
        logger.Scope = "person.caregivers.list";
        var (error, user) = await request.GetUser();
        if (error is not null)
        {
            return error;
        }

        if (!((UserType)user.Type).HasFlag(UserType.Caregiver))
        {
            return TypedResults.Forbid();
        }

        var users = await db.GetUsers();

        var now = DateTime.UtcNow;

        var models = users.Where(x => x.User is not null && ((UserType)x.User.Type).HasFlag(UserType.Caregiver)).Select(x =>
        {
            return new Person
            {
                Id = x.User?.Id ?? 0,
                UserName = x.User?.Identifier,
            };
        });

        logger.Set("ResultCount", users.Count(x => x.User is not null && ((UserType)x.User.Type).HasFlag(UserType.Caregiver)));
        return TypedResults.Ok(models);
    }

    /// <summary>
    /// Replace the rights of an user with a new list
    /// The caller needs to be an admin
    /// </summary>
    /// <param name="personId"></param>
    /// <param name="rights"></param>
    /// <param name="users"></param>
    /// <returns></returns>
    public static async Task<IResult> SetRight(long personId, List<Right> rights, IUserRepo db, IRequestService users, WideRequest logger)
    {
        logger.Scope = "person.rights.set";
        logger.Set("PersonId", personId).Set("RightCount", rights.Count);
        var admin = await users.IsAdmin();
        if (admin is not null)
        {
            return admin;
        }

        var now = DateTime.UtcNow;

        // first we clean up the rights from the caller
        // the start date can't be in the past and the user must be the one in the query
        var dbRights = rights.Select(x => new Data.Models.Persons.Right
        {
            Stop = x.Stop,
            UserId = x.UserId,
            Type = (int)x.Type,
            PersonId = personId,
            Start = now > x.Start ? now : x.Start,
            Created = now,
        });

        await using var transaction = await db.BeginTransactionAsync();

        // first we stop existing righs for the user by settings an end date
        await db.SetExpiryRight(personId, now);

        // insert the new rights
        await db.InsertRights(dbRights);

        await transaction.CommitAsync();
        logger.LogInfo("Replaced rights for person {PersonId} with {RightCount} entries", personId, rights.Count);

        return TypedResults.NoContent();
    }

    private static void ValidateUser(PersonCreation user)
    {
        // validate Patient
        if (user.Name == null)
        {
            throw new ArgumentException("Missing name", nameof(user));
        }

        // validate other user
        if (!user.Types.Contains(UserType.User))
        {
            return;
        }

        if (user.Password == null)
        {
            throw new ArgumentException("Missing password", nameof(user));
        }
    }

    /// <summary>
    /// Create a User.
    /// Only admin role unless no user exists (App setup) or caregiver if the new person is only a patient(no connection).
    /// </summary>
    /// <returns></returns>
    public static async Task<IResult> CreateAsync(PersonCreation newUser, ITokenService token, IUserRepo db, IUserService users, WideRequest logger)
    {
        logger.Scope = "person.create";
        logger.Set("Types", newUser.Types);

        ValidateUser(newUser);

        // check if no user
        var userName = token.GetUser();
        var userId = 0L;

        bool userHasRole;
        if (userName is null)
        {
            var exists = (await db.Count()) == 0;

            logger.Set("Exisiting.Users", exists);
            userHasRole = exists;
        }
        else
        {
            var user = await db.Get(userName);
            // else check if user is admin
            userId = user?.Id ?? 0;
            userHasRole = user?.HasRight(Data.Models.Persons.UserType.Admin) == true;

            // Care giver can add new patients without admin right
            // TODO move to a create patien endpoint
            userHasRole = userHasRole || user?.HasRight(Data.Models.Persons.UserType.Caregiver) == true;
        }

        if (!userHasRole)
        {
            return TypedResults.Unauthorized();
        }

        if (!ProfilePictureLogic.TryResize(newUser.ProfilePicture, out var resizedPicture))
        {
            return TypedResults.BadRequest("Profile picture must be a valid image.");
        }
        newUser.ProfilePicture = resizedPicture;

        var result = await users.CreateUserAsync(newUser, userId);
        logger.Set("CreatedUserId", result);
        logger.LogInfo("Created person record {PersonId}", result);

        return TypedResults.Created(default(string), result);
    }

    public static async Task<IResult> DeleteAsync(long userId, IRequestService request, IUserRepo db, WideRequest logger)
    {
        logger.Scope = "person.delete";
        logger.Set("UserId", userId);
        var admin = await request.IsAdmin();
        if (admin is not null)
        {
            return admin;
        }

        var user = await db.Get(userId);
        if (user is null)
        {
            logger.Set("Outcome", "NotFound");
            return TypedResults.NotFound();
        }
        logger.Set("PersonId", user.Person.Id);

        await using var transaction = await db.BeginTransactionAsync();
        await db.DeleteUserAsync(userId);
        await db.DeletePersonAsync(user.Person.Id);
        await transaction.CommitAsync();
        logger.LogInfo("Deleted user {UserId} and person {PersonId}", userId, user.Person.Id);

        return TypedResults.NoContent();
    }

    /// <summary>
    /// Change the role of a user
    /// Needs adim right
    /// </summary>
    /// <param name="update"></param>
    /// <param name="db"></param>
    /// <returns></returns>
    public static async Task<IResult> UpdatePersonAsync(UpdatePerson update, IRequestService request, IUserRepo db, WideRequest logger)
    {
        logger.Scope = "person.update";
        logger.Set("UserId", update.Id);
        var admin = await request.IsAdmin();
        if (admin is not null)
        {
            return admin;
        }

        var (error, user) = await request.GetUser();
        if (error is not null)
        {
            return error;
        }

        if (user.Id == update.Id && update.Types?.Contains(UserType.Admin) == false)
        {
            return TypedResults.BadRequest("Cannot remove your own admin right.");
        }

        var userToUpdate = await db.Get(update.Id) ?? throw new InvalidDataException();

        if (!ProfilePictureLogic.TryResize(update.ProfilePicture, out var resizedPicture))
        {
            return TypedResults.BadRequest("Profile picture must be a valid image.");
        }
        update.ProfilePicture = resizedPicture;

        await using var transaction = await db.BeginTransactionAsync();
        await db.UpdatePerson(update);

        await db.UpdatePatient(new UpdatePatient
        {
            Id = userToUpdate.Person.Id,
            Birth = update.Birth,
            Identifier = update.Identifier,
            Name = update.Name,
            Surname = update.Surname,
            ProfilePicture = update.ProfilePicture,
        });
        await transaction.CommitAsync();
        logger.LogDebug("Updated person for user {UserId}", update.Id);
        return TypedResults.NoContent();
    }
}
