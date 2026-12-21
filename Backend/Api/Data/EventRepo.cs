using System.Data;
using Helse.Api.Data.Helpers;
using Helse.Api.Data.Models.Health;
using Helse.Api.Data.Models.History;
using Helse.Models.Common;
using Helse.Models.Persons;
using LinqToDB;
using LinqToDB.Async;
using LinqToDB.Data;
using WideLogs;

namespace Helse.Api.Data;

internal class EventRepo(DataConnection db, WideRequest log) : BaseRepo(db, log), IEventRepo
{
    /// <inheritdoc/>
    public Task<long> Insert(Helse.Models.Events.CreateEvent e, long person, long user)
    {
        LogCall();
        return Db.GetTable<Event>().InsertWithInt64IdentityAsync(() => new Event
        {
            PersonId = person,
            UserId = user,
            Type = e.Type,
            Description = e.Description,
            Stop = e.Stop,
            Start = e.Start,
            Tag = e.Tag,
            NotificationTime = e.NotificationTime,
            Source = (int)e.Source,
            SourceId = e.SourceId,
            Valid = true,
            NotificationSent = false,
            Created = DateTime.UtcNow,
        });
    }

    /// <inheritdoc/>
    public Task DeleteEvent(long id)
    {
        LogCall();
        return Db.GetTable<Event>().DeleteAsync(x => x.Id == id);
    }

    /// <inheritdoc/>
    public Task<int> DeleteEventType(long id)
    {
        LogCall();
        return Db.GetTable<EventType>().DeleteAsync(x => x.Id == id && x.UserEditable);
    }

    /// <inheritdoc/>
    public Task<Event?> GetEvent(long id)
    {
        LogCall();
        return Db.GetTable<Event>().FirstOrDefaultAsync(x => x.Id == id);
    }

    /// <inheritdoc/>
    public Task<Event[]> GetEvents(long id, int type, DateTime start, DateTime end)
    {
        LogCall();
        return Db.GetTable<Event>()
            .Where(x => x.PersonId == id
                && x.Type == type
                && x.Start <= end && start <= x.Stop)
            .ToArrayAsync();
    }

    /// <inheritdoc/>
    public Task<Event[]> GetEvents(long user, RightType right, DateTime start, DateTime end)
    {
        LogCall();
        return (from e in Db.GetTable<Event>()
                join r in Db.GetTable<Models.Persons.Right>() on e.PersonId equals r.PersonId
                where e.Start <= end && start <= e.Stop
                where r.UserId == user && r.Type == (int)right
                select e)
            .ToArrayAsync();
    }

    public Task<Event[]> GetEventToPublish(DateTime start, DateTime end)
    {
        LogCall();
        return Db.GetTable<Event>()
            .Where(x => x.NotificationTime != null && x.NotificationTime > start && x.NotificationTime <= end && !x.NotificationSent)
            .ToArrayAsync();
    }

    public Task MarkEventNotificationSent(long id)
    {
        LogCall();
        return Db.GetTable<Event>().Where(
                x => x.Id == id)
            .Set(x => x.NotificationSent, true)
            .UpdateAsync();
    }

    /// <inheritdoc/>
    public Task<EventType[]> GetEventTypes(bool? all, bool standalone = false)
    {
        LogCall();
        var query = Db.GetTable<EventType>().Where(x => x.StandAlone);

        if (all == false)
        {
            query = query.Where(x => x.Visible);
        }

        return query.OrderBy(x => x.Id).ToArrayAsync();
    }

    /// <inheritdoc/>
    public Task<long> Insert(Helse.Models.Events.CreateEventType eventType)
    {
        LogCall();
        return Db.GetTable<EventType>().InsertWithInt64IdentityAsync(() => new EventType
        {
            Name = eventType.Name,
            Description = eventType.Description,
            StandAlone = eventType.StandAlone,
            UserEditable = true,
            Visible = eventType.Visible,
            TimeDifference = eventType.TimeDifference,
            GroupId = eventType.GroupId,
        });
    }

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public Task Update(Helse.Models.Events.UpdateEventType type)
    {
        LogCall();
        return Db.GetTable<EventType>()
            .Where(x => x.Id == type.Id)
            .Set(x => x.Name, type.Name)
            .Set(x => x.Description, type.Description)
            .Set(x => x.Visible, type.Visible)
            .Set(x => x.TimeDifference, type.TimeDifference)
            .Set(x => x.GroupId, type.GroupId)
            .UpdateAsync();
    }

    public Task Update(Helse.Models.Events.UpdateEvent e)
    {
        LogCall();
        return Db.GetTable<Event>()
        .Where(x => x.Id == e.Id)
        .Set(x => x.Start, e.Start)
        .Set(x => x.Stop, e.Stop)
        .Set(x => x.Description, e.Description)
        .Set(x => x.Tag, e.Tag)
        .Set(x => x.NotificationTime, e.NotificationTime)
        .Set(x => x.Source, (int)e.Source)
        .Set(x => x.SourceId, e.SourceId)
        .UpdateAsync();
    }

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public Task<Event?> ExistingEvent(long person, int type, int source, string sourceId)
    {
        LogCall();
        return Db.GetTable<Event>().FirstOrDefaultAsync(x => x.PersonId == person && x.Source == source && x.SourceId == sourceId && x.Type == type);
    }

    public Task<Event[]> SearchEventsAsync(long person, Helse.Models.Events.SearchEvent search, Pagination pagination)
    {
        LogCall();
        var query = Db.GetTable<Event>()
        .Where(x => x.Type == search.Type && x.PersonId == person)
        .ApplyFilter(search)
        .Skip(pagination.Page * pagination.PageSize).Take(pagination.PageSize);

        return query.ToArrayAsync();
    }

    public Task<long> CountEventsAsync(long person, Helse.Models.Events.SearchEvent search)
    {
        LogCall();
        var query = Db.GetTable<Event>()
        .Where(x => x.Type == search.Type && x.PersonId == person)
        .ApplyFilter(search);

        return query.LongCountAsync();
    }

    public Task DeleteEvents(long[] ids, long person)
    {
        LogCall();
        return Db.GetTable<Event>().DeleteAsync(x => ids.Contains(x.Id) && x.PersonId == person);
    }

    public Task UpdateBulk(Helse.Models.Events.PatchEvent e, long person)
    {
        LogCall();
        var query = Db.GetTable<Event>()
        .Where(x => e.Ids.Contains(x.Id))
        .Where(x => x.PersonId == person).AsUpdatable();

        if (e.UpdateStart)
        {
            query = query.Set(x => x.Start, e.Start);
        }
        if (e.UpdateStop)
        {
            query = query.Set(x => x.Stop, e.Stop);
        }
        if (e.UpdateDescription)
        {
            query = query.Set(x => x.Description, e.Description);
        }
        if (e.UpdateTag)
        {
            query = query.Set(x => x.Tag, e.Tag);
        }

        return query.UpdateAsync();
    }

    public Task<EventHistory[]> GetHistory(long eventId)
    {
        LogCall();
        return Db.GetTable<EventHistory>().Where(x => x.RecordId == eventId).ToArrayAsync();
    }

    Task<EventHistory[]> IEventRepo.GetHistory(long eventId)
    {
        LogCall();
        return Db.GetTable<EventHistory>().Where(x => x.RecordId == eventId).ToArrayAsync();
    }

    public Task<EventHistory?> GetHistory(long historyId, long eventId)
    {
        LogCall();
        return Db.GetTable<EventHistory>().Where(x => x.RecordId == eventId && x.Id == historyId).FirstOrDefaultAsync();
    }

    public Task<EventHistory?> GetPreviousHistory(long historyId, long eventId)
    {
        LogCall();
        return Db.GetTable<EventHistory>().Where(x => x.RecordId == eventId && x.Id < historyId).OrderByDescending(x => x.Id).FirstOrDefaultAsync();

    }
}
