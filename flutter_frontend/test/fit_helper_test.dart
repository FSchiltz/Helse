import 'package:flutter_test/flutter_test.dart';
import 'package:health/health.dart';
import 'package:helse/logic/fit/fit_helper.dart';

void main() {
  test('builds task names from distinct metric and event source types', () {
    expect(
      FitHelper.taskNameForTypes([HealthDataType.HEART_RATE, HealthDataType.WORKOUT, HealthDataType.HEART_RATE]),
      'Heart rate, Workout',
    );
  });

  test('returns null when the page contains no source types', () {
    expect(FitHelper.taskNameForTypes([]), isNull);
  });
}
