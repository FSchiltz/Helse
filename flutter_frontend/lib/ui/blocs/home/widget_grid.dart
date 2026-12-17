import 'package:collection/collection.dart';
import 'package:helse/helpers/tracing/profiler.dart';
import 'package:material_ui/material_ui.dart';
import 'package:flutter_bloc/flutter_bloc.dart';
import 'package:helse/di/app_logger.dart';
import 'package:helse/helpers/translation.dart';
import 'package:helse/ui/blocs/groups/widget_group.dart';

import '../../../di/dependencies.dart';
import '../../../logic/settings/settings_logic.dart';
import '../../../services/swagger/generated_code/helseapi.swagger.dart';
import '../../common/loader.dart';
import '../../common/notification.dart';

class WidgetGrid extends StatefulWidget {
  final int? person;
  const WidgetGrid({super.key, required this.date, this.person});

  final DateTimeRange date;

  @override
  State<WidgetGrid> createState() => _WidgetGridState();
}

class _WidgetGridState extends State<WidgetGrid> {
  List<Group>? _groups;
  Map<int, List<(MetricType, OrderedItem)>>? _metrics;
  Map<int, List<(EventType, OrderedItem)>>? _events;

  @override
  void initState() {
    super.initState();
    Future.delayed(Duration.zero, () => _getData());
  }

  void _getData() async {
    final locale = Translation.of(context);

    try {
      final results = await Future.wait<Object?>([
        Profiler.measure('patient_dashboard.metric_groups', Dependencies.services.metric.metricsGroup),
        Profiler.measure<List<MetricType>>(
          'patient_dashboard.metric_types',
          () async => await Dependencies.services.metric.metricsType(true, null) ?? [],
        ),
        Profiler.measure<List<EventType>>(
          'patient_dashboard.event_types',
          () async => await Dependencies.services.event.eventsType(true) ?? [],
        ),
      ]);
      final model = results[0] as List<Group>?;
      final metrics = results[1] as List<MetricType>;
      final events = results[2] as List<EventType>;

      MetricSettings metricSettings;
      EventSettings eventSettings;
      MetricGroupSettings groupSettings;
      if (widget.person == null) {
        final settings = Dependencies.logics.settings.userSettings();
        metricSettings = settings.metricSettings ?? MetricSettings(displaySettings: []);
        eventSettings = settings.eventSettings ?? EventSettings(displaySettings: [], displayValueSettings: []);
        groupSettings = settings.groups ?? MetricGroupSettings(displaySettings: []);
      } else {
        final settings = Dependencies.logics.patientsSettings.patientSettings(widget.person);
        metricSettings = settings.metricSettings ?? MetricSettings(displaySettings: []);
        eventSettings = settings.eventSettings ?? EventSettings(displaySettings: [], displayValueSettings: []);
        groupSettings = settings.groups ?? MetricGroupSettings(displaySettings: []);
      }

      final filtered = Profiler.measureSync('patient_dashboard.filter_groups', () {
        final filteredGroups = <Group>[];
        if (model != null) {
          for (var item in model) {
            OrderedItem setting =
                groupSettings.displaySettings.firstWhereOrNull((element) => element.id == item.id) ??
                Dependencies.logics.settings.getDefaultGroupType(item);

            if (setting.visible == true) filteredGroups.add(item);
          }
        }
        return filteredGroups;
      });

      final Map<int, List<(EventType, OrderedItem)>> orderedEvent = Profiler.measureSync(
        'patient_dashboard.order_events',
        () {
          return events.groupFoldBy((e) => e.groupId, (e, type) {
            // find the settings
            e ??= [];

            OrderedItem setting =
                eventSettings.displaySettings.firstWhereOrNull((element) => element.id == type.id) ??
                Dependencies.logics.settings.getDefaultEventType(type);

            e.add((type, setting));
            return e;
          });
        },
      );

      final Map<int, List<(MetricType, OrderedItem)>> orderedMetric = Profiler.measureSync(
        'patient_dashboard.order_metrics',
        () {
          return metrics.groupFoldBy((e) => e.groupId, (e, type) {
            e ??= [];
            // find the settings
            if (type.showOnDashboard != true) {
              return e;
            }

            OrderedItem setting =
                metricSettings.displaySettings.firstWhereOrNull((element) => element.id == type.id) ??
                Dependencies.logics.settings.getDefaultMetricType(type);

            e.add((type, setting));
            return e;
          });
        },
      );

      setState(() {
        _groups = filtered;
        _events = orderedEvent;
        _metrics = orderedMetric;
      });
    } catch (ex) {
      Notify.show(locale.error(ex.toString()), context: (mounted) ? context : null, kind: NotificationKind.error);

      appLogger.e('Failed to load dashboard data', error: ex);
    }
  }

  @override
  Widget build(BuildContext context) {
    var cached = _groups;
    return cached == null
        ? const HelseLoader()
        : BlocListener<SettingsBloc<bool>, bool>(
            listener: (context, state) {
              _getData();
            },
            bloc: Dependencies.logics.settings.metrics,
            child: _getGrid(cached),
          );
  }

  Widget _getGrid(List<Group> cached) {
    if (cached.isEmpty) {
      return Text(Translation.of(context).nodata);
    } else {
      return Align(
        alignment: AlignmentGeometry.topLeft,
        child: Wrap(
          spacing: 24,
          runSpacing: 16,
          alignment: WrapAlignment.start,
          crossAxisAlignment: WrapCrossAlignment.start,
          children: cached
              .map(
                (type) => WidgetGroups(
                  date: widget.date,
                  person: widget.person,
                  group: type,
                  metrics: _metrics?[type.id] ?? [],
                  events: _events?[type.id] ?? [],
                ),
              )
              .toList(),
        ),
      );
    }
  }
}
