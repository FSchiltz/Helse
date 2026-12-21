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
  const AuditHistoryTab({super.key, required this.loadHistory, required this.onRevert, required this.display});

  final Future<List<AuditRecord<T>>> Function() loadHistory;
  final Future<void> Function(int historyId) onRevert;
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
            return ExpansionTile(
              leading: Icon(switch (entry.operation.toUpperCase()) {
                'REVERT' => Icons.history,
                'DELETE' => Icons.delete_outline,
                _ => Icons.edit_outlined,
              }),
              title: Text(entry.operation),
              subtitle: Text('${entry.changedAt.toLocal()} · User ID ${entry.userId.toString()}'),
              trailing: IconButton(
                tooltip: 'Restore to this version',
                icon: const Icon(Icons.restore),
                onPressed: index == 0 ? null : () => _confirmRevert(entry, locale),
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
