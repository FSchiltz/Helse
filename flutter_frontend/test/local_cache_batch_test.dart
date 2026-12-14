import 'package:drift/drift.dart';
import 'package:drift/native.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:helse/services/account.dart';
import 'package:helse/services/local/database/database.dart';
import 'package:helse/services/local/local_cache_service.dart';
import 'package:helse/services/swagger/generated_code/helseapi.swagger.dart' as api;

class _TestCacheService extends LocalCacheService {
  _TestCacheService(super.account, this.testDatabase);

  final Database testDatabase;

  @override
  Database get database => testDatabase;
}

void main() {
  test('batch caches and refreshes metric and event records', () async {
    final database = Database(NativeDatabase.memory());
    addTearDown(database.close);
    final cache = _TestCacheService(Account(), database);
    final date = DateTime.utc(2026);

    api.Metric metric(int id, String value) =>
        api.Metric(id: id, person: 0, date: date, value: value, type: 1, sourceId: '');
    api.Event event(int id, String description) => api.Event(
      id: id,
      person: 0,
      type: 1,
      description: description,
      start: date,
      stop: date.add(const Duration(minutes: 1)),
      sourceId: '',
    );

    await cache.saveMetrics([metric(100, '1'), metric(101, '2')]);
    await cache.saveMetrics([metric(100, '3'), metric(101, '4')]);
    await cache.saveEvents([event(200, 'first'), event(201, 'second')]);
    await cache.saveEvents([event(200, 'updated'), event(201, 'second')]);

    final metrics = await (database.select(database.metric)..where((row) => row.serverId.isIn([100, 101]))).get();
    final events = await (database.select(database.event)..where((row) => row.serverId.isIn([200, 201]))).get();

    expect(metrics, hasLength(2));
    expect(metrics.map((row) => row.value), containsAll(['3', '4']));
    expect(events, hasLength(2));
    expect(events.map((row) => row.description), containsAll(['updated', 'second']));
  });

  test('batch cache leaves unsynced metric and event records untouched', () async {
    final database = Database(NativeDatabase.memory());
    addTearDown(database.close);
    final cache = _TestCacheService(Account(), database);
    final date = DateTime.utc(2026);

    await database
        .into(database.metric)
        .insert(
          MetricCompanion.insert(
            id: const Value(300),
            person: 0,
            type: 1,
            date: date,
            value: 'local metric',
            source: 'none',
            sourceId: '',
            created: date,
            synced: const Value(false),
            serverId: const Value(30),
          ),
        );
    await database
        .into(database.event)
        .insert(
          EventCompanion.insert(
            id: const Value(400),
            person: 0,
            type: 1,
            start: date,
            end: date,
            source: 'none',
            sourceId: '',
            created: date,
            synced: const Value(false),
            serverId: const Value(40),
          ),
        );

    await cache.saveMetrics([api.Metric(id: 30, person: 0, date: date, value: 'server metric', type: 1, sourceId: '')]);
    await cache.saveEvents([api.Event(id: 40, person: 0, type: 1, start: date, stop: date, sourceId: '')]);

    final metric = await (database.select(database.metric)..where((row) => row.serverId.equals(30))).getSingle();
    final event = await (database.select(database.event)..where((row) => row.serverId.equals(40))).getSingle();

    expect(metric.value, 'local metric');
    expect(metric.synced, isFalse);
    expect(event.synced, isFalse);
  });
}
