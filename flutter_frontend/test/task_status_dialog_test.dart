import 'package:material_ui/material_ui.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:helse/l10n/app_localizations.dart';
import 'package:helse/logic/event.dart';
import 'package:helse/logic/task_bloc.dart';
import 'package:helse/ui/task_status_dialog.dart';

void main() {
  testWidgets('shows an import subtask title alongside its status', (tester) async {
    final execution = Execution(DateTime.now(), SubmissionStatus.inProgress, [
      TaskExecution(title: 'Workout', status: 'Imported 2 events', state: SubmissionStatus.inProgress),
    ]);

    await tester.pumpWidget(
      MaterialApp(
        localizationsDelegates: AppLocalizations.localizationsDelegates,
        supportedLocales: AppLocalizations.supportedLocales,
        home: Scaffold(body: TaskStatusDialog([execution], 'Imports')),
      ),
    );

    expect(find.text('Workout'), findsOneWidget);
    expect(find.text('Imported 2 events'), findsOneWidget);
  });
}
