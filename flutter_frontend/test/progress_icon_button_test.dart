import 'package:flutter_test/flutter_test.dart';
import 'package:helse/logic/event.dart';
import 'package:helse/ui/common/progress_icon_button.dart';
import 'package:material_ui/material_ui.dart';

void main() {
  testWidgets('shows progress only while a task is in progress', (tester) async {
    await tester.pumpWidget(MaterialApp(home: ProgressIconButton(state: SubmissionStatus.success, progress: 100)));

    expect(find.byType(LinearProgressIndicator), findsNothing);

    await tester.pumpWidget(MaterialApp(home: ProgressIconButton(state: SubmissionStatus.inProgress, progress: 50)));

    expect(find.byType(LinearProgressIndicator), findsOneWidget);
  });
}
