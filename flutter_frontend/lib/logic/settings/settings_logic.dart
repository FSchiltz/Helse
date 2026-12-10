import 'dart:convert';

import 'package:bloc/bloc.dart';
import 'package:collection/collection.dart';
import 'package:material_ui/material_ui.dart';
import 'package:helse/di/dependencies.dart';
import 'package:helse/di/app_logger.dart';
import 'package:helse/logic/settings/base_settings_logic.dart';
import 'package:helse/logic/settings/health_settings.dart';
import 'package:helse/logic/theme_helper.dart';
import 'package:helse/services/account.dart';
import 'package:helse/services/local/local_service.dart';
import 'package:helse/services/swagger/generated_code/helseapi.swagger.dart';

class SettingsBloc<T> extends Cubit<T> {
  SettingsBloc(super.initialState);

  void changed(T value) {
    emit(value);
  }
}

class SettingsLogic extends BaseSettingsLogic {
  static const settingsName = 'settings';

  static const fitHistory = "fitHistory";
  static const fitBackground = "fitBackground";
  static const fitStatus = 'fitStatus';
  static const fitRun = "fitLastRun";
  static const health = Account.healthSettings;

  final SettingsBloc<ThemeMode> themebloc = SettingsBloc(ThemeMode.system);
  final SettingsBloc<bool> events = SettingsBloc(false);
  final SettingsBloc<bool> metrics = SettingsBloc(false);
  bool init = false;

  SettingsLogic(super.account);

  HealthSettings getHealth() {
    var encoded = getString(health);
    if (encoded == null) {
      return HealthSettings(false, false, false, {});
    }

    return HealthSettings.fromJson(jsonDecode(encoded) as Map<String, dynamic>);
  }

  Future<void> saveHealth(HealthSettings localSettings) async {
    await save(health, localSettings.toJson());
  }

  InterfaceTheme getTheme() {
    return (userSettings()).theme ?? InterfaceTheme.system;
  }

  Future<void> saveTheme(InterfaceTheme theme) async {
    var settings = userSettings();
    await saveSettings(settings.copyWith(theme: theme), true);
    themebloc.changed(ThemeHelper.toSystem(theme));
  }

  Future<void> saveSettings(UserSettings settings, bool toServer) async {
    await save(settingsName, settings.toJson());
    if (!toServer) return;

    if (Dependencies.blocs.server.isOffline) {
      await account.setBool(Account.pendingUserSettings, true);
      await LocalService(account).markChanged();
      return;
    }

    try {
      await Dependencies.services.settings.savePersonSettings(settings);
      await account.setBool(Account.pendingUserSettings, false);
    } catch (error) {
      await account.setBool(Account.pendingUserSettings, true);
      await LocalService(account).markChanged();
      rethrow;
    }
  }

  Future<void> loadSettings() async {
    if (!account.isEnabled(Account.pendingUserSettings)) {
      final serverSettings = await Dependencies.services.settings
          .getPersonSettings();
      appLogger.d("[Settings] Settings loaded from server");
      await saveSettings(serverSettings, false);
    }

    init = true;
    Dependencies.theme.loadColors(getColors());
    metrics.changed(true);
    events.changed(true);
    themebloc.changed(
      ThemeHelper.toSystem(userSettings().theme ?? InterfaceTheme.system),
    );
  }

  UserSettings userSettings() {
    var encoded = getString(settingsName);
    appLogger.d("[Settings] settings loaded");
    if (encoded == null) {
      return UserSettings(version: settingsVersion);
    }

    var map = json.decode(encoded) as Map<String, Object?>;
    var object = UserSettings.fromJson(map);
    return object;
  }

  MetricSettings getMetrics() {
    var settings = userSettings().metricSettings;
    return settings ??
        MetricSettings(
          displaySettings: [],
          groups: MetricGroupSettings(displaySettings: []),
        );
  }

  EventSettings getEvents() {
    return (userSettings()).eventSettings ??
        EventSettings(displaySettings: [], displayValueSettings: []);
  }

  void setLastRun(String run) {
    setString(fitRun, run);
  }

  void removeLastRun() {
    remove(fitRun);
    remove(fitStatus);
  }

  String? getLastRun() {
    return getString(fitRun);
  }

  String? getLastStatus() {
    return getString(fitStatus);
  }

  Future<void> setColors(
    Map<StateType, Map<String, Color>> colors, {
    bool toServer = true,
  }) async {
    var settings = userSettings();
    for (var group in colors.entries) {
      List<OrderedItem>? list;
      switch (group.key) {
        case StateType.events:
          list = settings.eventSettings?.displaySettings;
          if (list == null) {
            list = [];
            settings = settings.copyWith(
              eventSettings: settings.eventSettings?.copyWith(
                displaySettings: list,
              ),
            );
          }
        case StateType.metric:
          list = settings.metricSettings?.displaySettings;
          if (list == null) {
            list = [];
            settings = settings.copyWith(
              metricSettings: settings.metricSettings?.copyWith(
                displaySettings: list,
              ),
            );
          }
        case StateType.eventValue:
          list = settings.eventSettings?.displayValueSettings;
          if (list == null) {
            list = [];
            settings = settings.copyWith(
              eventSettings: settings.eventSettings?.copyWith(
                displayValueSettings: list,
              ),
            );
          }
        case StateType.metricGroup:
          list = settings.groups?.displaySettings;
          if (list == null) {
            list = [];
            settings = settings.copyWith(
              groups: settings.groups?.copyWith(displaySettings: list),
            );
          }
        case StateType.person:
          list = [];
      }

      for (var entry in group.value.entries) {
        if (!list.any((e) => e.key == entry.key)) {
          list.add(
            OrderedItem(
              key: entry.key,
              color: entry.value.toARGB32(),
              id: 0,
              name: entry.key,
              detailGraph: GraphKind.text,
              graph: GraphKind.text,
            ),
          );
        }
      }

      final newList = <OrderedItem>[];
      for (var entry in list) {
        // update the correct map
        var color = group.value.entries.firstWhereOrNull(
          (e) => e.key == (entry.key ?? entry.id.toString()),
        );
        if (color != null) {
          entry = entry.copyWith(color: color.value.toARGB32());
        }
        newList.add(entry);
      }
      list.clear();
      list.addAll(newList);
    }

    await saveSettings(settings, toServer);
  }

  Map<StateType, Map<String, Color>> getColors() {
    var settings = userSettings();

    Map<StateType, Map<String, Color>> map = {};
    map[StateType.events] = _map(settings.eventSettings?.displaySettings ?? []);
    map[StateType.eventValue] = _map(
      settings.eventSettings?.displayValueSettings ?? [],
    );
    map[StateType.metric] = _map(
      settings.metricSettings?.displaySettings ?? [],
    );
    map[StateType.metricGroup] = _map(settings.groups?.displaySettings ?? []);

    return map;
  }

  void setHasHistory(bool run) {
    setBool(fitHistory, run);
  }

  void setBackgroundAccess(bool authorized) {
    setBool(fitBackground, authorized);
  }

  bool? getHasHistory() {
    return getBool(fitHistory);
  }

  Future<void> setDateRange(DatePreset run, {bool toServer = true}) async {
    var settings = userSettings();
    await saveSettings(settings.copyWith(datePreset: run), toServer);
  }

  DatePreset getDateRange() {
    var settings = userSettings();
    return settings.datePreset ?? DatePreset.today;
  }

  Map<String, Color> _map(List<OrderedItem> settings) {
    final Map<String, Color> map = {};
    for (var item in settings) {
      final color = item.color;
      map.putIfAbsent(item.key ?? item.id.toString(), () {
        if (color == null) {
          return ThemeHelper.randomColor();
        } else {
          return Color(color);
        }
      });
    }
    return map;
  }

  void setFitRun(String value) {
    setString(fitRun, value);
  }

  void setFitStatus(String text) {
    account.set(fitStatus, text);
  }

  OrderedItem getDefaultEventType(EventType type) {
    return OrderedItem(
      name: type.name,
      id: type.id,
      showOnDashboard: type.visible,
      visible: type.visible,
      detailGraph: GraphKind.text,
      graph: GraphKind.text,
    );
  }

  OrderedItem getDefaultGroupType(Group item) {
    return OrderedItem(
      name: item.name,
      id: item.id ?? 0,
      showOnDashboard: item.showOnDashboard,
      visible: true,
      detailGraph: GraphKind.text,
      graph: GraphKind.text,
    );
  }
}
