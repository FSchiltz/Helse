import 'package:flutter_test/flutter_test.dart';
import 'package:helse/logic/import_logic.dart';
import 'package:helse/services/swagger/generated_code/helseapi.swagger.dart';

void main() {
  test('adding another task reopens a completed job for polling', () {
    final logic = ImportLogic();
    logic.add('job-id', 'first-task-id', 'Import');
    logic.jobs['job-id'] = logic.jobs['job-id']!.copyWith(status: JobStatus.done);

    logic.add('job-id', 'second-task-id', 'Import');

    expect(logic.jobs['job-id']!.status, JobStatus.notstarted);
  });
}
