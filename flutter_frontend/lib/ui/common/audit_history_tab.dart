import 'dart:convert';

import 'package:material_ui/material_ui.dart';

/// Displays audit entries and allows restoring the state immediately before an entry.
class AuditHistoryTab extends StatefulWidget {
  const AuditHistoryTab({super.key, required this.loadHistory, required this.onRevert, this.onReverted});

  final Future<List<Map<String, dynamic>>> Function() loadHistory;
  final Future<void> Function(int historyId) onRevert;
  final VoidCallback? onReverted;

  @override
  State<AuditHistoryTab> createState() => _AuditHistoryTabState();
}

class _AuditHistoryTabState extends State<AuditHistoryTab> {
  late Future<List<Map<String, dynamic>>> _history;

  @override
  void initState() {
    super.initState();
    _history = widget.loadHistory();
  }

  void _reload() => setState(() => _history = widget.loadHistory());

  Map<String, dynamic>? _decodeSnapshot(Object? value) {
    if (value == null) return null;
    if (value is Map<String, dynamic>) return value;
    if (value is Map) return Map<String, dynamic>.from(value);
    if (value is! String || value.isEmpty) return null;
    try {
      final decoded = jsonDecode(value);
      if (decoded is Map) return Map<String, dynamic>.from(decoded);
    } catch (_) {
      return {'Snapshot': value};
    }
    return null;
  }

  String _pretty(Object? value) => const JsonEncoder.withIndent('  ').convert(value ?? {});

  Future<void> _confirmRevert(Map<String, dynamic> entry) async {
    final historyId = int.tryParse((entry['id'] ?? '').toString());
    if (historyId == null) return;
    final confirmed = await showDialog<bool>(
      context: context,
      builder: (dialogContext) => AlertDialog(
        title: const Text('Restore this version?'),
        content: const Text('The record will be restored to the state immediately before this change. A new Revert history entry will be created; existing history will remain unchanged.'),
        actions: [
          TextButton(onPressed: () => Navigator.pop(dialogContext, false), child: const Text('Cancel')),
          FilledButton(onPressed: () => Navigator.pop(dialogContext, true), child: const Text('Restore version')),
        ],
      ),
    );
    if (confirmed != true || !mounted) return;
    try {
      await widget.onRevert(historyId);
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
    return FutureBuilder<List<Map<String, dynamic>>>(
      future: _history,
      builder: (context, snapshot) {
        if (snapshot.connectionState != ConnectionState.done) {
          return const Center(child: CircularProgressIndicator());
        }
        if (snapshot.hasError) {
          return Center(child: Text('Unable to load history: ${snapshot.error}'));
        }
        final entries = snapshot.data ?? const [];
        if (entries.isEmpty) {
          return const Center(child: Text('No history is available for this record.'));
        }
        return ListView.separated(
          padding: const EdgeInsets.symmetric(vertical: 8),
          itemCount: entries.length,
          separatorBuilder: (_, _) => const Divider(height: 1),
          itemBuilder: (context, index) {
            final entry = entries[index];
            final operation = (entry['operation'] ?? 'CHANGE').toString().toUpperCase();
            final changedAt = DateTime.tryParse((entry['changedAt'] ?? '').toString())?.toLocal();
            final userId = entry['userId']?.toString() ?? 'Unknown';
            final newData = _decodeSnapshot(entry['newData']);
            final oldData = index + 1 < entries.length
                ? _decodeSnapshot(entries[index + 1]['newData'])
                : null;
            final historyId = int.tryParse((entry['id'] ?? '').toString());
            final dateLabel = changedAt == null ? 'Unknown date' : changedAt.toString();
            return ExpansionTile(
              leading: Icon(switch (operation) {
                'REVERT' => Icons.history,
                'DELETE' => Icons.delete_outline,
                _ => Icons.edit_outlined,
              }),
              title: Text(operation),
              subtitle: Text('$dateLabel · User ID $userId'),
              trailing: IconButton(
                tooltip: 'Restore version before this change',
                icon: const Icon(Icons.restore),
                onPressed: historyId == null || oldData == null ? null : () => _confirmRevert(entry),
              ),
              childrenPadding: const EdgeInsets.fromLTRB(16, 0, 16, 16),
              children: [
                if (oldData != null) ...[
                  const Align(alignment: Alignment.centerLeft, child: Text('Previous values', style: TextStyle(fontWeight: FontWeight.bold))),
                  const SizedBox(height: 6),
                  SelectableText(_pretty(oldData)),
                  const SizedBox(height: 12),
                ],
                if (newData != null) ...[
                  const Align(alignment: Alignment.centerLeft, child: Text('New values', style: TextStyle(fontWeight: FontWeight.bold))),
                  const SizedBox(height: 6),
                  SelectableText(_pretty(newData)),
                ],
              ],
            );
          },
        );
      },
    );
  }
}
