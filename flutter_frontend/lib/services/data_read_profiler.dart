import 'package:helse/di/app_logger.dart';

const _profileDataReads = bool.fromEnvironment('PROFILE_READS');

class DataReadProfile {
  static const bool enabled = _profileDataReads;

  final String operation;
  final Stopwatch? _total = _profileDataReads ? (Stopwatch()..start()) : null;
  final Map<String, Duration> _phases = {};
  int? itemCount;
  bool _failed = false;

  DataReadProfile(this.operation);

  Future<T> measure<T>(String phase, Future<T> Function() action) async {
    if (!_profileDataReads) return action();

    final stopwatch = Stopwatch()..start();
    try {
      return await action();
    } finally {
      _phases[phase] = stopwatch.elapsed;
    }
  }

  T measureSync<T>(String phase, T Function() action) {
    if (!_profileDataReads) return action();

    final stopwatch = Stopwatch()..start();
    try {
      return action();
    } finally {
      _phases[phase] = stopwatch.elapsed;
    }
  }

  void log() {
    if (!_profileDataReads) return;

    final phases = _phases.entries
        .map((entry) => '${entry.key}=${_milliseconds(entry.value)}ms')
        .join(', ');
    final items = itemCount == null ? '' : ' items=$itemCount';
    final status = _failed ? ' status=failed' : '';
    appLogger.i(
      '[ReadProfile] $operation total=${_milliseconds(_total!.elapsed)}ms'
      '$items$status phases={$phases}',
    );
  }

  void markFailed() {
    _failed = true;
  }

  static String _milliseconds(Duration duration) =>
      (duration.inMicroseconds / 1000).toStringAsFixed(2);
}

Future<T> profileDataRead<T>(
  String operation,
  Future<T> Function(DataReadProfile profile) action,
) async {
  final profile = DataReadProfile(operation);
  try {
    return await action(profile);
  } catch (_) {
    profile.markFailed();
    rethrow;
  } finally {
    profile.log();
  }
}
