import 'package:helse/di/app_logger.dart';
import 'package:helse/helpers/tracing/trace_base.dart';

class Profiler extends TraceBase {
  Profiler._();

  static final Stopwatch _sinceStart = Stopwatch()..start();

  static Future<T> measure<T>(String step, Future<T> Function() action) async {
    if (!TraceBase.enabled) return action();

    final stopwatch = Stopwatch()..start();
    var failed = false;
    try {
      return await action();
    } catch (_) {
      failed = true;
      rethrow;
    } finally {
      _log(step, stopwatch.elapsed, failed);
    }
  }

  static T measureSync<T>(String step, T Function() action) {
    if (!TraceBase.enabled) return action();

    final stopwatch = Stopwatch()..start();
    var failed = false;
    try {
      return action();
    } catch (_) {
      failed = true;
      rethrow;
    } finally {
      _log(step, stopwatch.elapsed, failed);
    }
  }

  static void mark(String step) {
    if (!TraceBase.enabled) return;
    _log(step, null, false);
  }

  static void _log(String step, Duration? duration, bool failed) {
    final elapsed = _milliseconds(_sinceStart.elapsed);
    final operation = duration == null ? '' : ' duration=${_milliseconds(duration)}ms';
    final status = failed ? ' status=failed' : '';
    appLogger.i('[PerfTrace] $step since_start=${elapsed}ms$operation$status');
  }

  static String _milliseconds(Duration duration) => (duration.inMicroseconds / 1000).toStringAsFixed(2);
}
