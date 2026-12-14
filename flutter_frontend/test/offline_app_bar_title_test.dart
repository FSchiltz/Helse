import 'package:flutter_test/flutter_test.dart';
import 'package:helse/l10n/app_localizations.dart';
import 'package:helse/logic/account/server_state.dart';
import 'package:helse/ui/common/offline_app_bar_title.dart';
import 'package:material_ui/material_ui.dart';

void main() {
  testWidgets('shows local storage details when the user-initiated offline icon is tapped', (tester) async {
    final server = ServerState()..setOffline(userInitiated: true);

    await tester.pumpWidget(
      MaterialApp(
        localizationsDelegates: AppLocalizations.localizationsDelegates,
        supportedLocales: AppLocalizations.supportedLocales,
        home: Scaffold(
          appBar: AppBar(title: OfflineAppBarTitle(server: server)),
        ),
      ),
    );

    await tester.tap(find.byIcon(Icons.cloud_off));
    await tester.pumpAndSettle();

    expect(find.byType(Text), findsOneWidget);

    await tester.tap(find.byIcon(Icons.cloud_off));
    await tester.pumpAndSettle();

    expect(find.byType(Text), findsNothing);
  });

  testWidgets('shows connection and sync details when the connection is lost', (tester) async {
    final server = ServerState()..setOffline();

    await tester.pumpWidget(
      MaterialApp(
        localizationsDelegates: AppLocalizations.localizationsDelegates,
        supportedLocales: AppLocalizations.supportedLocales,
        home: Scaffold(
          appBar: AppBar(title: OfflineAppBarTitle(server: server)),
        ),
      ),
    );

    final popupText = find.descendant(of: find.byType(MenuAnchor), matching: find.byType(Text));
    expect(popupText, findsOneWidget);

    await tester.tap(find.byIcon(Icons.cloud_off));
    await tester.pumpAndSettle();

    expect(popupText, findsNWidgets(2));

    await tester.tap(find.byIcon(Icons.cloud_off));
    await tester.pumpAndSettle();

    expect(popupText, findsOneWidget);
  });
}
