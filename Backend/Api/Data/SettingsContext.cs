using System.Text.Json;
using LinqToDB;
using LinqToDB.Async;
using LinqToDB.Data;
using WideLogs;

namespace Helse.Api.Data;

/// <summary>
/// Class for calling the database for the settings
/// </summary>
internal class SettingsContext(DataConnection db, WideRequest log) : BaseContext(db, log), ISettingsContext
{
    public Task Delete(string name)
    {
        LogCall();
        return Db.GetTable<Data.Models.Admin.Settings>().DeleteAsync(x => x.Name == name);
    }

    public async Task<T> GetSettings<T>(string name) where T : new()
    {
        LogCall();
        var settings = await Db.GetTable<Data.Models.Admin.Settings>().Where(x => x.Name == name).SingleOrDefaultAsync();
        if (settings?.Blob is null)
        {
            return new T();
        }

        return JsonSerializer.Deserialize<T>(settings.Blob) ?? new();
    }

    public Task Upsert(string name, string data)
    {
        LogCall();
        return Db.GetTable<Data.Models.Admin.Settings>().InsertOrUpdateAsync(() => new Data.Models.Admin.Settings
        {
            Name = name,
            Blob = data,
        },
         (x) => new Data.Models.Admin.Settings
         {
             Name = name,
             Blob = data,
         });
    }

    public Task Delete(string name, long user)
    {
        LogCall();
        return Db.GetTable<Data.Models.Persons.Settings>().DeleteAsync(x => x.Name == name && x.Id == user);
    }

    public async Task<T> GetSettings<T>(string name, long user) where T : new()
    {
        LogCall();
        var settings = await Db.GetTable<Data.Models.Persons.Settings>().Where(x => x.Name == name && x.Id == user).SingleOrDefaultAsync();
        if (settings?.Blob is null)
        {
            return new T();
        }

        return JsonSerializer.Deserialize<T>(settings.Blob) ?? new();
    }

    public async Task Upsert(string name, long user, string data)
    {
        LogCall();
        await using var transaction = await BeginTransactionAsync();
        await Delete(name, user);
        await Db.GetTable<Data.Models.Persons.Settings>().InsertAsync(() => new Data.Models.Persons.Settings
        {
            Name = name,
            Blob = data,
            Id = user,
        });

        await transaction.CommitAsync();
    }
}
