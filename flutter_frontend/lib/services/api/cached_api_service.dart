import 'dart:async';

import 'package:helse/di/app_logger.dart';
import 'package:helse/helpers/tracing/profiler.dart';
import 'package:helse/services/api/api_service.dart';
import 'package:helse/services/local/local_cache_service.dart';

/// Base class for all the service calls that needs to locally cache data for offline usage.
abstract class CachedApiService extends ApiService {
  final LocalCacheService cache;

  CachedApiService(super.account) : cache = LocalCacheService(account);

  void cacheInBackground(String operation, Future<void> Function() save) {
    unawaited(
      Profiler.measure(
        'OfflineCache.$operation',
        () => Future<void>(() => save()).catchError((Object error, StackTrace stackTrace) {
          appLogger.e('[OfflineCache] Failed to save $operation', error: error, stackTrace: stackTrace);
        }),
      ),
    );
  }
}
