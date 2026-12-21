import 'package:helse/helpers/translation.dart';
import 'package:helse/l10n/app_localizations.dart';
import 'package:helse/ui/common/layout/square_dialog.dart';
import 'package:helse/ui/common/square_button.dart';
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
  const AuditHistoryTab({
    super.key,
    required this.loadHistory,
    required this.onRevert,
    this.onReverted,
    required this.display,
  });

  final Future<List<AuditRecord<T>>> Function() loadHistory;
  final Future<void> Function(int historyId) onRevert;
  final VoidCallback? onReverted;
  final Widget Function(T? data) display;

  @override
  State<AuditHistoryTab<T>> createState() => _AuditHistoryTabState<T>();
}

class _AuditHistoryTabState<T> extends State<AuditHistoryTab<T>> {
  late Future<List<AuditRecord<T>>> _history;

  @override
  void initState() {
    super.initState();
    _history = widget.loadHistory();
  }

  void _reload() => setState(() => _history = widget.loadHistory());

  Future<void> _confirmRevert(AuditRecord<T> entry, AppLocalizations locale) async {
    final confirmed = await showDialog<bool>(
      context: context,
      builder: (dialogContext) => SquareDialog(
        title: Text(locale.resetAsk),
        content: Text(locale.resetConfirm),
        actions: [
          SquareButton(locale.cancel, () => Navigator.pop(dialogContext, false)),
          SquareButton('Restore version', () => Navigator.pop(dialogContext, true)),
        ],
      ),
    );
    if (confirmed != true || !mounted) return;
    try {
      await widget.onRevert(entry.id);
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(const SnackBar(content: Text('Version restored.')));
      widget.onReverted?.call();
      _reload();
    } catch (error) {
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text('Unable to restore version: $error')));
    }
  }

  @override
  Widget build(BuildContext context) {
    return FutureBuilder(
      future: _history,
      builder: (context, snapshot) {
        final locale = Translation.of(context);
        if (snapshot.connectionState != ConnectionState.done) {
          return const Center(child: CircularProgressIndicator());
        }
        if (snapshot.hasError) {
          return Center(child: Text('Unable to load history: ${snapshot.error}'));
        }
        final entries = snapshot.data ?? const [];
        if (entries.isEmpty) {
          return Center(child: Text(locale.noHistory));
        }
        return ListView.separated(
          padding: const EdgeInsets.symmetric(vertical: 8),
          itemCount: entries.length,
          separatorBuilder: (_, _) => const Divider(height: 1),
          itemBuilder: (context, index) {
            final entry = entries[index];
            final operation = entry.operation.toString().toUpperCase();
            final oldData = index + 1 < entries.length ? entries[index + 1].newData : null;
            final isLast = index == 0;
            return ExpansionTile(
              leading: Icon(switch (operation) {
                'REVERT' => Icons.history,
                'DELETE' => Icons.delete_outline,
                _ => Icons.edit_outlined,
              }),
              title: Text(operation),
              subtitle: Text('${entry.changedAt.toLocal()} · User ID ${entry.userId.toString()}'),
              trailing: IconButton(
                tooltip: 'Restore version before this change',
                icon: const Icon(Icons.restore),
                onPressed: isLast ? null : () => _confirmRevert(entry, locale),
              ),
              childrenPadding: const EdgeInsets.fromLTRB(16, 0, 16, 16),
              children: [
                if (oldData != null) ...[
                  Align(
                    alignment: Alignment.centerLeft,
                    child: Text(locale.oldValue, style: TextStyle(fontWeight: FontWeight.bold)),
                  ),
                  const SizedBox(height: 6),
                  widget.display(oldData),
                  const SizedBox(height: 12),
                ],
                if (entry.newData != null) ...[
                  Align(
                    alignment: Alignment.centerLeft,
                    child: Text(locale.newValue, style: TextStyle(fontWeight: FontWeight.bold)),
                  ),
                  const SizedBox(height: 6),
                  widget.display(entry.newData),
                ],
              ],
            );
          },
        );
      },
    );
  }
}
