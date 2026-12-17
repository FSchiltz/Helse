import 'dart:async';

import 'package:flutter_test/flutter_test.dart';
import 'package:helse/services/account.dart';
import 'package:helse/services/api/cached_api_service.dart';

class _TestCachedApiService extends CachedApiService {
  _TestCachedApiService() : super(Account());
}

void main() {
  test('runs cache saves in the background', () async {
    final service = _TestCachedApiService();
    final started = Completer<void>();
    final save = Completer<void>();

    service.cacheInBackground('test', () {
      started.complete();
      return save.future;
    });

    expect(started.isCompleted, isFalse);
    await started.future;
    expect(save.isCompleted, isFalse);
    save.complete();
  });
}
