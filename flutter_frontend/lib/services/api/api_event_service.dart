import 'package:helse/services/api/cached_api_service.dart';
import 'package:helse/helpers/tracing/data_profiler.dart';
import 'package:helse/services/event_service.dart';

import '../swagger/generated_code/helseapi.swagger.dart';

class ApiEventService extends CachedApiService implements EventService {
  ApiEventService(super.account);

  @override
  Future<List<EventType>?> eventsType(bool all) async {
    return profileDataRead('event.api.types', (profile) async {
      final api = await profile.measure('service', getService);
      final result = await profile.measure('request', () => call(() => api.apiEventsTypeGet(all: all)));
      profile.itemCount = result?.length;
      if (result != null) {
        cacheInBackground('event types', () => cache.saveEventTypes(result));
      }
      return result;
    });
  }

  @override
  Future<int?> addEventsType(CreateEventType event) async {
    final api = await getService();
    final id = await call(() => api.apiEventsTypePost(body: event));
    return createdId(id);
  }

  @override
  Future<void> updateEventsType(UpdateEventType event) async {
    final api = await getService();
    await call(() => api.apiEventsTypePut(body: event));
  }

  @override
  Future<void> deleteEventsType(int event) async {
    final api = await getService();
    await call(() => api.apiEventsTypeIdDelete(id: event));
  }

  @override
  Future<List<Event>?> events(int type, DateTime start, DateTime end, {int? person}) async {
    return profileDataRead('event.api.events', (profile) async {
      final api = await profile.measure('service', getService);
      final result = await profile.measure(
        'request',
        () => call(() => api.apiEventsGet(type: type, start: start.toUtc(), end: end.toUtc(), personId: person)),
      );
      profile.itemCount = result?.length;
      if (result != null) {
        cacheInBackground('events', () => cache.saveEvents(result));
      }
      return result;
    });
  }

  @override
  Future<EventStats?> eventsSummary(int type, DateTime start, DateTime end, {int? person}) async {
    return profileDataRead('event.api.summaries', (profile) async {
      final api = await profile.measure('service', getService);
      final result = await profile.measure(
        'request',
        () => call(() => api.apiEventsSummaryGet(type: type, start: start.toUtc(), end: end.toUtc(), personId: person)),
      );
      final events = result?.events;
      profile.itemCount = events?.length;
      if (events != null) {
        cacheInBackground('events', () => cache.saveEvents(events));
      }
      return result;
    });
  }

  @override
  Future<List<Event>?> agenda(DateTime? start, DateTime? end) async {
    return profileDataRead('event.api.agenda', (profile) async {
      final api = await profile.measure('service', getService);
      final result = await profile.measure(
        'request',
        () => call(() => api.apiPatientsAgendaGet(start: start?.toUtc(), end: end?.toUtc())),
      );
      profile.itemCount = result?.length;
      if (result != null) {
        cacheInBackground('events', () => cache.saveEvents(result));
      }
      return result;
    });
  }

  @override
  Future<int?> addEvent(CreateEvent event, {int? person}) async {
    final api = await getService();
    return await call(() => api.apiEventsPost(body: event, personId: person));
  }

  @override
  Future<void> updateEvent(UpdateEvent event) async {
    final api = await getService();
    final id = await cache.eventServerId(event.id);
    await call(
      () => api.apiEventsPut(
        body: UpdateEvent(
          id: id,
          type: event.type,
          description: event.description,
          start: event.start,
          stop: event.stop,
          tag: event.tag,
          notificationTime: event.notificationTime,
          source: event.source,
          sourceId: event.sourceId,
        ),
      ),
    );
  }

  @override
  Future<List<EventHistory>> eventHistory(int id) async {
    final api = await getService();
    final serverId = await cache.eventServerId(id);
    return await call(() => api.apiEventsEventIdHistoryGet(eventId: serverId)) ?? [];
  }

  @override
  Future<void> revertEventHistory(int id, int historyId) async {
    final api = await getService();
    final serverId = await cache.eventServerId(id);
    await call(() => api.apiEventsEventIdHistoryHistoryIdRevertPut(eventId: serverId, historyId: historyId));
  }

  @override
  Future<void> deleteEvent(int event) async {
    final api = await getService();
    final serverId = await cache.eventServerId(event);
    await call(() => api.apiEventsIdDelete(id: serverId));
    await cache.removeEvent(serverId);
  }

  @override
  Future<List<Event>?> searchEvents(int? person, SearchEvent search, int page, int pageSize) async {
    return profileDataRead('event.api.search', (profile) async {
      final api = await profile.measure('service', getService);
      final result = await profile.measure(
        'request',
        () => call(() => api.apiEventsSearchPost(body: search, personId: person, page: page, pageSize: pageSize)),
      );
      profile.itemCount = result?.length;
      if (result != null) {
        cacheInBackground('events', () => cache.saveEvents(result));
      }
      return result;
    });
  }

  @override
  Future<int?> countEvents(int? person, SearchEvent search) async {
    return profileDataRead('event.api.count', (profile) async {
      final api = await profile.measure('service', getService);
      final count = await profile.measure(
        'request',
        () => call(() => api.apiEventsCountPost(body: search, personId: person)),
      );
      profile.itemCount = count;
      return count;
    });
  }

  @override
  Future<void> deleteEvents(List<Event> events, {int? person}) async {
    final api = await getService();
    final ids = await Future.wait(events.map((event) => cache.eventServerId(event.id)));
    await call(() => api.apiEventsDeletePost(body: ids, person: person));
    for (final id in ids) {
      await cache.removeEvent(id);
    }
  }

  @override
  Future<void> updateEvents(PatchEvent patch, {int? person}) async {
    final api = await getService();
    await call(() => api.apiEventsUpdatePut(body: patch, personId: person));
  }
}
