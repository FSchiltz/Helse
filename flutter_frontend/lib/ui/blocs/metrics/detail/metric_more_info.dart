import 'package:collection/collection.dart';
import 'package:material_ui/material_ui.dart';
import 'package:helse/helpers/date_helper.dart';
import 'package:helse/helpers/metrics/metric_helper.dart';
import 'package:helse/helpers/translation.dart';
import 'package:helse/services/swagger/generated_code/helseapi.swagger.dart';
import 'package:helse/services/account.dart';
import 'package:helse/services/local/local_cache_service.dart';
import 'package:helse/ui/blocs/metrics/metric_file_list.dart';
import 'package:helse/ui/common/key_value_list.dart';
import 'package:helse/ui/common/layout/square_dialog.dart';
import 'package:helse/ui/common/ui_constants.dart';
import 'package:helse/di/dependencies.dart';
import 'package:helse/ui/common/audit_history_tab.dart';

class MetricMoreInfo extends StatelessWidget {
  final Metric metric;
  final MetricType type;
  final void Function() reset;
  final int? person;

  const MetricMoreInfo(this.type, this.reset, {super.key, required this.metric, this.person});

  @override
  Widget build(BuildContext context) {
    final locale = Translation.of(context);
    return SquareDialog(
      actions: MetricHelper.getButtons(metric, type, reset, context: context, open: false),
      icon: const Icon(Icons.open_in_new_sharp),
      title: Text(locale.detailof(metric.id.toString()), style: Theme.of(context).textTheme.titleLarge),
      content: DefaultTabController(
        length: 2,
        child: SizedBox(
          width: 520,
          height: 480,
          child: Column(
            children: [
              const TabBar(
                tabs: [
                  Tab(text: 'Details'),
                  Tab(text: 'History'),
                ],
              ),
              Expanded(
                child: TabBarView(
                  children: [
                    SingleChildScrollView(
                      child: Padding(
                        padding: const EdgeInsets.all(UIConstants.formPad),
                        child: Column(
                          crossAxisAlignment: CrossAxisAlignment.start,
                          spacing: UIConstants.formPad,
                          children: [
                            FutureBuilder<bool>(
                              future: LocalCacheService(Account()).metricSynced(metric.id),
                              builder: (context, snapshot) {
                                final syncLabel = snapshot.data == false ? locale.localOnlyCopy : locale.savedToServer;
                                return MetricInfoList(metric: metric, syncLabel: syncLabel, typeUnit: type.unit);
                              },
                            ),
                            MetricFileList(metric: metric.id, person: person, readonly: true),
                          ],
                        ),
                      ),
                    ),
                    AuditHistoryTab(
                      loadHistory: () async {
                        final history = await Dependencies.services.metric.metricHistory(metric.id);
                        return history
                            .map((x) {
                              final item = x.newData == null
                                  ? null
                                  : Metric.fromJson(x.newData as Map<String, dynamic>);
                              return AuditRecord(x.id, x.userId, item, x.operation, x.changedAt);
                            })
                            .toList();
                      },
                      onRevert: (historyId) async {
                        await Dependencies.services.metric.revertMetricHistory(metric.id, historyId);
                        reset();
                      },
                      display: (item) {
                        if (item == null) {
                          return SizedBox.shrink();
                        }

                        return MetricInfoList(metric: item, typeUnit: type.unit);
                      },
                    ),
                  ],
                ),
              ),
            ],
          ),
        ),
      ),
    );
  }
}

class MetricInfoList extends StatelessWidget {
  const new({super.key, required this.metric, this.syncLabel, required this.typeUnit});

  final Metric metric;
  final String? syncLabel;
  final Unit typeUnit;

  @override
  Widget build(BuildContext context) {
    final locale = Translation.of(context);
    final unit = (metric.unit ?? typeUnit) as Unit;
    return KeyValueList([
      KeyValue(locale.id, value: metric.id.toString()),
      if (syncLabel != null) KeyValue(locale.syncStatus, value: syncLabel),
      KeyValue(locale.value, value: metric.value),
      KeyValue(
        locale.unit,
        value: '',
        children: [
          KeyValue('Description', value: unit.description),
          KeyValue('Unit', value: unit.code),
        ],
      ),
      KeyValue(locale.date, value: DateHelper.format(metric.date, context: context)),
      KeyValue(locale.tag, value: metric.tag),
      KeyValue(locale.source, value: metric.source?.name),
      KeyValue("Source id", value: metric.sourceId),
    ]);
  }
}
