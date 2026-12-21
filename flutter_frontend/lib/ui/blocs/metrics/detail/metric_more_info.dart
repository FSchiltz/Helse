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
    final Unit unit = (metric.unit ?? type.unit) as Unit;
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
                      child: Column(
                        crossAxisAlignment: CrossAxisAlignment.start,
                        spacing: UIConstants.formPad,
                        children: [
                          FutureBuilder<bool>(
                            future: LocalCacheService(Account()).metricSynced(metric.id),
                            builder: (context, snapshot) {
                              final syncLabel = snapshot.data == false ? locale.localOnlyCopy : locale.savedToServer;
                              return KeyValueList([
                                KeyValue(locale.id, value: metric.id.toString()),
                                KeyValue(locale.syncStatus, value: syncLabel),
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
                            },
                          ),
                          MetricFileList(metric: metric.id, person: person, readonly: true),
                        ],
                      ),
                    ),
                    AuditHistoryTab(
                      loadHistory: () async {
                        final history = await Dependencies.services.metric.metricHistory(metric.id);
                        return history
                            .map((x) => AuditRecord(x.id, x.userId, x.newData as Metric?, x.operation, x.changedAt))
                            .toList();
                      },
                      onRevert: (historyId) => Dependencies.services.metric.revertMetricHistory(metric.id, historyId),
                      onReverted: reset,
                      display: (item) {
                        if (item == null) {
                          return SizedBox.shrink();
                        }

                        final jsonUnit = (metric.unit ?? type.unit) as Unit;
                        return KeyValueList([
                          KeyValue(locale.id, value: item.id.toString()),
                          KeyValue(locale.value, value: item.value),
                          KeyValue(
                            locale.unit,
                            value: '',
                            children: [
                              KeyValue('Description', value: jsonUnit.description),
                              KeyValue('Unit', value: jsonUnit.code),
                            ],
                          ),
                          KeyValue(locale.date, value: DateHelper.format(item.date, context: context)),
                          KeyValue(locale.tag, value: item.tag),
                          KeyValue(locale.source, value: item.source?.name),
                          KeyValue("Source id", value: item.sourceId),
                        ]);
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
