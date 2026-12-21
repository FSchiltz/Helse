import 'package:material_ui/material_ui.dart';
import 'package:helse/helpers/date_helper.dart';
import 'package:helse/helpers/event_helper.dart';
import 'package:helse/helpers/translation.dart';
import 'package:helse/services/account.dart';
import 'package:helse/services/local/local_cache_service.dart';
import 'package:helse/services/swagger/generated_code/helseapi.swagger.dart';
import 'package:helse/ui/common/key_value_list.dart';
import 'package:helse/ui/common/layout/square_dialog.dart';
import 'package:helse/di/dependencies.dart';
import 'package:helse/ui/common/audit_history_tab.dart';

class EventMoreInfo extends StatelessWidget {
  final Event event;
  final EventType type;
  final void Function() reset;
  final int? person;

  const EventMoreInfo(this.type, this.reset, {super.key, required this.event, this.person});

  @override
  Widget build(BuildContext context) {
    final locale = Translation.of(context);
    return SquareDialog(
      actions: EventHelper.getButtons(event, type, reset, context: context, open: false),
      icon: const Icon(Icons.open_in_new_sharp),
      title: Text(locale.detailof(event.id.toString()), style: Theme.of(context).textTheme.titleLarge),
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
                      child: FutureBuilder<bool>(
                        future: LocalCacheService(Account()).eventSynced(event.id),
                        builder: (context, snapshot) {
                          final syncLabel = snapshot.data == false ? locale.localOnlyCopy : locale.savedToServer;
                          return KeyValueList([
                            KeyValue(locale.id, value: event.id.toString()),
                            KeyValue(locale.syncStatus, value: syncLabel),
                            KeyValue(locale.description, value: event.description),
                            KeyValue(locale.start, value: DateHelper.format(event.start, context: context)),
                            KeyValue(locale.stop, value: DateHelper.format(event.stop, context: context)),
                            KeyValue(locale.tag, value: event.tag),
                            KeyValue(locale.source, value: event.source?.name),
                            KeyValue("Source id", value: event.sourceId),
                            KeyValue(
                              locale.notificationTime,
                              value: DateHelper.format(event.notificationTime, context: context),
                            ),
                          ]);
                        },
                      ),
                    ),
                    AuditHistoryTab(
                      loadHistory: () async {
                        var history = await Dependencies.services.event.eventHistory(event.id);
                        return history
                            .map((x) => AuditRecord(x.id, x.userId, x.newData as Event?, x.operation, x.changedAt))
                            .toList();
                      },
                      onRevert: (historyId) => Dependencies.services.event.revertEventHistory(event.id, historyId),
                      onReverted: reset,
                      display: (item) {
                        if (item == null) {
                          return SizedBox.shrink();
                        }

                        return KeyValueList([
                          KeyValue(locale.id, value: item.id.toString()),
                          KeyValue(locale.description, value: item.description),
                          KeyValue(locale.start, value: DateHelper.format(item.start, context: context)),
                          KeyValue(locale.stop, value: DateHelper.format(item.stop, context: context)),
                          KeyValue(locale.tag, value: item.tag),
                          KeyValue(locale.source, value: item.source?.name),
                          KeyValue("Source id", value: item.sourceId),
                          KeyValue(
                            locale.notificationTime,
                            value: DateHelper.format(event.notificationTime, context: context),
                          ),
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
