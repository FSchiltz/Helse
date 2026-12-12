import 'package:flutter_test/flutter_test.dart';
import 'package:helse/logic/task_result.dart';
import 'package:helse/services/swagger/generated_code/helseapi.swagger.dart';

void main() {
  test('converts a decoded task-result map before consuming it', () {
    final task = parseTaskResult({
      'start': '2026-12-12T12:00:00.000Z',
      'description': 'Import data',
      'status': 'InProgress',
      'progress': 50,
    });

    expect(task, isA<TaskResult>());
    expect(task.progress, 50);
  });
}
