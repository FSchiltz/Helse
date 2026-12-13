import 'package:flutter_test/flutter_test.dart';
import 'package:helse/ui/common/loading_builder.dart';
import 'package:material_ui/material_ui.dart';

void main() {
  testWidgets('renders the custom error state without exposing the error', (tester) async {
    await tester.pumpWidget(
      MaterialApp(
        home: LoadingBuilder<int>(
          (_) async => throw StateError('sensitive error details'),
          errorBuilder: (context, error, stackTrace) => const Icon(Icons.error_outline),
          builder: (context, data, reset) => Text('$data'),
        ),
      ),
    );
    await tester.pumpAndSettle();

    expect(find.byIcon(Icons.error_outline), findsOneWidget);
    expect(find.textContaining('sensitive error details'), findsNothing);
  });
}
