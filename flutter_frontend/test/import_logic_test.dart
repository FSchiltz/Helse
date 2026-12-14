import 'package:flutter_test/flutter_test.dart';
import 'package:helse/logic/import_logic.dart';
import 'package:helse/services/swagger/generated_code/helseapi.swagger.dart';

void main() {
  test('polling is disabled when there are no jobs', () {
    final logic = ImportLogic();

    expect(logic.isEnabled(), isFalse);
  });

  test('polling stops when all jobs are finished', () {
    final logic = ImportLogic();
    logic.add('job-id', 'task-id', 'Import');
    logic.jobs['job-id'] = logic.jobs['job-id']!.copyWith(status: JobStatus.done);

    expect(logic.isEnabled(), isFalse);
  });

  test('polling remains enabled while a job is unfinished', () {
    final logic = ImportLogic();
    logic.add('job-id', 'task-id', 'Import');

    expect(logic.isEnabled(), isTrue);
  });

  test('adding another task reopens a completed job for polling', () {
    final logic = ImportLogic();
    logic.add('job-id', 'first-task-id', 'Import');
    logic.jobs['job-id'] = logic.jobs['job-id']!.copyWith(status: JobStatus.done);

    logic.add('job-id', 'second-task-id', 'Import');

    expect(logic.jobs['job-id']!.status, JobStatus.notstarted);
  });

  test('derives imported date range from metric dates and event intervals', () {
    final range = ImportLogic.dateRangeFor(
      ImportData(
        source: ImportTypes.none,
        metrics: [CreateMetric(date: DateTime(2024, 3, 10), value: '1', type: 1, sourceId: 'metric')],
        events: [CreateEvent(type: 1, start: DateTime(2024, 3, 5), stop: DateTime(2024, 3, 12), sourceId: 'event')],
      ),
    );

    expect(range?.start, DateTime(2024, 3, 5));
    expect(range?.end, DateTime(2024, 3, 12));
  });
}
