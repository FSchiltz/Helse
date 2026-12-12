import 'package:helse/services/swagger/generated_code/helseapi.swagger.dart';

TaskResult parseTaskResult(Object? value) {
  if (value is TaskResult) {
    return value;
  }
  if (value is Map<String, dynamic>) {
    return TaskResult.fromJson(value);
  }

  throw FormatException(
    'Expected a task result or JSON object, received ${value.runtimeType}',
  );
}
