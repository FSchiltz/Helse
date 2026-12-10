import 'dart:convert';
import 'package:helse/services/swagger/generated_code/helseapi.swagger.dart';
import 'package:shared_preferences/shared_preferences.dart';

/// Token storage abstraction
class Account {
  Future<SharedPreferencesWithCache> get _instance async =>
      _storage ??= await SharedPreferencesWithCache.create(
        cacheOptions: SharedPreferencesWithCacheOptions(),
      );

  SharedPreferencesWithCache? _storage;
  SharedPreferencesWithCache get storage {
    if (_storage == null) {
      throw Error();
    }

    return _storage!;
  }

  // call this method from iniState() function of mainApp().
  Future<void> setup() async {
    _storage = await _instance;
  }

  static const url = "urlPath";
  static const grant = "grant";
  static const redirect = "redirect";
  static const clientid = "clientid";
  static const refresh = "refresh";
  static const id = "id";
  static const offline = "offline";
  static const keepConnected = "keepConnected";
  static const healthSettings = "health";
  static const pendingUserSettings = "pendingUserSettings";
  static const pendingPatientSettings = "pendingPatientSettings";

  String? get(String name) => storage.getString(name);

  bool isEnabled(String name) => storage.getBool(name) ?? false;

  Future<void> set(String name, String value) async {
    await (storage).setString(name, value);
  }

  Future<void> setBool(String name, bool value) async {
    await (storage).setBool(name, value);
  }

  Future<void> remove(String name) async {
    await (storage).remove(name);
  }

  Future<void> clean() async {
    var s = storage;
    await s.remove(grant);
    await s.remove(redirect);
    await s.remove(clientid);
    await s.remove(refresh);
  }

  Future<void> clear({bool preserveHealthSettings = false}) async {
    var s = storage;
    var oldUrl = s.getString(url);
    var oldId = preserveHealthSettings ? s.getString(id) : null;
    var oldHealthSettings = preserveHealthSettings
        ? s.getString(healthSettings)
        : null;
    await s.clear();
    if (oldUrl != null) await s.setString(url, oldUrl);
    if (oldId != null) await s.setString(id, oldId);
    if (oldHealthSettings != null) {
      await s.setString(healthSettings, oldHealthSettings);
    }
  }

  ConnectionResponse? getToken() {
    var token = get(Account.refresh);
    if (token == null) return null;
    return ConnectionResponse.fromJson(
      json.decode(token) as Map<String, Object?>,
    );
  }

  Future<void> setToken(ConnectionResponse token) async {
    await set(refresh, json.encode(token.toJson()));
  }
}
