import 'package:collection/collection.dart';
import 'package:helse/helpers/tracing/profiler.dart';
import 'package:helse/helpers/translation.dart';
import 'package:helse/l10n/app_localizations.dart';
import 'package:helse/ui/common/layout/square_dialog.dart';
import 'package:helse/ui/common/loading_builder.dart';
import 'package:helse/ui/common/popup_submit_state.dart';
import 'package:material_ui/material_ui.dart';

class AuditRecord<T>(
  final int id,
  final int userId,
  final T? newData,
  final String operation,
  final DateTime changedAt,
);

/// Displays audit entries and allows restoring the state immediately before an entry.
class AuditHistoryTab<T> extends StatefulWidget {
  const AuditHistoryTab({super.key, required this.loadHistory, required this.onRevert, required this.display});

  final Future<List<AuditRecord<T>>> Function() loadHistory;
  final Future<void> Function(int historyId) onRevert;
  final Widget Function(T? data) display;

  @override
  State<AuditHistoryTab<T>> createState() => _AuditHistoryTabState<T>();
}

class _AuditHistoryTabState<T> extends PopupSubmitState<AuditHistoryTab<T>> {
  Future<List<AuditRecord<T>>> _loadHistory(bool change) => Profiler.measure('history.load', widget.loadHistory);

  Future<void> _confirmRevert(AuditRecord<T> entry, AppLocalizations locale, void Function() reset) async {
    await showDialog<bool>(
      context: context,
      builder: (dialogContext) => SquareDialog(
        title: Text(locale.resetAsk),
        content: Text(locale.resetConfirm),
        actions: [submitButton('Restore version', () => _submit(entry.id, reset))],
      ),
    );
  }

  Future<void> _submit(int id, void Function() reset) async {
    await widget.onRevert(id);
    reset();
  }

  @override
  Widget build(BuildContext context) {
    return LoadingBuilder(
      _loadHistory,
      builder: (context, entries, reset) {
        final locale = Translation.of(context);

        entries.sortBy((x) => x.id);
        if (entries.isEmpty) {
          return Center(child: Text(locale.noHistory));
        }
        return ListView.separated(
          padding: const EdgeInsets.symmetric(vertical: 8),
          itemCount: entries.length,
          separatorBuilder: (_, _) => const Divider(height: 1),
          itemBuilder: (context, index) {
            final entry = entries[index];
            return ExpansionTile(
              leading: Icon(switch (entry.operation.toUpperCase()) {
                'REVERT' => Icons.history,
                'DELETE' => Icons.delete_outline,
                'INSERT' => Icons.add_box_outlined,
                _ => Icons.edit_outlined,
              }),
              title: Text(entry.operation),
              subtitle: Text('${entry.changedAt.toLocal()} · User ID ${entry.userId.toString()}'),
              trailing: IconButton(
                tooltip: 'Restore to this version',
                icon: const Icon(Icons.restore),
                onPressed: index == entries.length - 1 ? null : () => _confirmRevert(entry, locale, reset),
              ),
              childrenPadding: const EdgeInsets.fromLTRB(16, 0, 16, 16),
              children: [if (entry.newData != null) widget.display(entry.newData)],
            );
          },
        );
      },
    );
  }
}
