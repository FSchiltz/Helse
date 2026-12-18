final class BucketInfo {
  static const int targetBucketCount = 40;
  final Duration duration;
  final double pixelsPerMinute;
  final double widthCoef;

  new(this.duration, this.pixelsPerMinute, this.widthCoef);

  factory build(Duration duration, double widthCoef) {
    final bucketDuration = _getBucketDuration(duration);
    final pixelsPerMinute = _pixelsPerMinute(bucketDuration, widthCoef);
    return BucketInfo(bucketDuration, pixelsPerMinute, widthCoef);
  }

  static Duration _getBucketDuration(Duration duration) {
    final totalMicroseconds = duration.inMicroseconds;
    if (totalMicroseconds <= 0) {
      return const Duration(hours: 1);
    }

    final requiredMicroseconds = (totalMicroseconds / targetBucketCount).ceil();
    return Duration(microseconds: requiredMicroseconds);
  }

  /// Number of pixels used to represent one minute of elapsed time.
  /// Each selected bucket is therefore rendered at a consistent width,
  /// regardless of the total date range.
  static double _pixelsPerMinute(Duration duration, double widthCoef) {
    final bucketMinutes = duration.inMicroseconds / Duration.microsecondsPerMinute;
    return (60.0 * widthCoef) / bucketMinutes;
  }

  double getWidth(DateTime start, DateTime end) {
    final minutes = end.difference(start).inMicroseconds / Duration.microsecondsPerMinute;
    return minutes * pixelsPerMinute;
  }
}
