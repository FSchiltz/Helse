import 'package:collection/collection.dart';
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
                          return EventInfoList(event: event, syncLabel: syncLabel);
                        },
                      ),
                    ),
                    AuditHistoryTab(
                      loadHistory: () async {
                        var history = await Dependencies.services.event.eventHistory(event.id);
                        return history.map((x) {
                          final item = x.newData == null ? null : Event.fromJson(x.newData as Map<String, dynamic>);
                          return AuditRecord(x.id, x.userId, item, x.operation, x.changedAt);
                        }).toList();
                      },
                      onRevert: (historyId) async {
                        await Dependencies.services.event.revertEventHistory(event.id, historyId);
                        reset();
                      },
                      display: (item) {
                        if (item == null) {
                          return SizedBox.shrink();
                        }

                        return EventInfoList(event: item);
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

class EventInfoList extends StatelessWidget {
  const new({super.key, required this.event, this.syncLabel});
  final Event event;
  final String? syncLabel;

  @override
  Widget build(BuildContext context) {
    final locale = Translation.of(context);
    return KeyValueList([
      KeyValue(locale.id, value: event.id.toString()),
      if (syncLabel != null) KeyValue(locale.syncStatus, value: syncLabel),
      KeyValue(locale.description, value: event.description),
      KeyValue(locale.start, value: DateHelper.format(event.start, context: context)),
      KeyValue(locale.stop, value: DateHelper.format(event.stop, context: context)),
      KeyValue(locale.tag, value: event.tag),
      KeyValue(locale.source, value: event.source?.name),
      KeyValue("Source id", value: event.sourceId),
      KeyValue(locale.notificationTime, value: DateHelper.format(event.notificationTime, context: context)),
    ]);
  }
}
