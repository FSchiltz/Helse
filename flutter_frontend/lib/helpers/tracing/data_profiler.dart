import 'package:helse/di/app_logger.dart';
import 'package:helse/helpers/tracing/trace_base.dart';

/// Tracing class for multisteps process, allows a single line to be output to help debugging heavy methods
class DataProfiler extends TraceBase {
  final String operation;
  final Stopwatch? _total = TraceBase.enabled ? (Stopwatch()..start()) : null;
  final Map<String, Duration> _phases = {};
  int? itemCount;
  bool _failed = false;

  DataProfiler(this.operation);

  Future<T> measure<T>(String phase, Future<T> Function() action) async {
    if (!TraceBase.enabled) return action();

    final stopwatch = Stopwatch()..start();
    try {
      return await action();
    } finally {
      _phases[phase] = stopwatch.elapsed;
    }
  }

  T measureSync<T>(String phase, T Function() action) {
    if (!TraceBase.enabled) return action();

    final stopwatch = Stopwatch()..start();
    try {
      return action();
    } finally {
      _phases[phase] = stopwatch.elapsed;
    }
  }

  void log() {
    if (!TraceBase.enabled) return;

    final phases = _phases.entries.map((entry) => '${entry.key}=${_milliseconds(entry.value)}ms').join(', ');
    final items = itemCount == null ? '' : ' items=$itemCount';
    final status = _failed ? ' status=failed' : '';
    appLogger.i(
      '[PerfTrace] $operation total=${_milliseconds(_total!.elapsed)}ms'
      '$items$status phases={$phases}',
    );
  }

  void markFailed() {
    _failed = true;
  }

  static String _milliseconds(Duration duration) => (duration.inMicroseconds / 1000).toStringAsFixed(2);
}

Future<T> profileDataRead<T>(String operation, Future<T> Function(DataProfiler profile) action) async {
  final profile = DataProfiler(operation);
  try {
    return await action(profile);
  } catch (_) {
    profile.markFailed();
    rethrow;
  } finally {
    profile.log();
  }
}
