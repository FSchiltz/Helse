import 'dart:async';

import 'package:material_ui/material_ui.dart';
import 'package:flutter_bloc/flutter_bloc.dart';
import 'package:helse/di/dependencies.dart';
import 'package:helse/l10n/app_localizations.dart';
import 'package:helse/logic/settings/settings_logic.dart';
import 'package:helse/services/trace_base.dart';
import 'package:helse/ui/common/notification.dart';
import 'package:helse/worker.dart';

import 'logic/account/authentication_bloc.dart';
import 'ui/home.dart';
import 'ui/login.dart';
import 'ui/splash.dart';

final snackbarKey = GlobalKey<ScaffoldMessengerState>();
final navigatorKey = GlobalKey<NavigatorState>();

Future<void> main() async {
  TraceBase.mark('startup.dart_main');
  TraceBase.measureSync('startup.flutter_binding', WidgetsFlutterBinding.ensureInitialized);
  await TraceBase.measure('startup.dependencies', () => Dependencies.init());
  await TraceBase.measure('startup.notifications', () => Notify.init());
  TraceBase.measureSync('startup.worker', WorkHelper.init);
  unawaited(TraceBase.measure('auth.initialization', () => Dependencies.logics.authentication.init()));

  WidgetsBinding.instance.addPostFrameCallback((_) => TraceBase.mark('startup.first_frame'));
  TraceBase.measureSync('startup.run_app', () => runApp(const App()));
}

class App extends StatelessWidget {
  const App({super.key});

  @override
  Widget build(BuildContext context) {
    return BlocBuilder<SettingsBloc<ThemeMode>, ThemeMode>(
      bloc: Dependencies.logics.settings.themebloc,
      builder: (context, theme) => MaterialApp(
        title: 'Helse',
        theme: ThemeData(
          useMaterial3: true,
          colorScheme: ColorScheme.fromSeed(seedColor: const Color.fromARGB(255, 123, 250, 123)),
        ),
        darkTheme: ThemeData(
          useMaterial3: true,
          colorScheme: ColorScheme.fromSeed(
            seedColor: const Color.fromARGB(255, 0, 97, 0),
            brightness: Brightness.dark,
          ),
          /* dark theme settings */
        ),
        themeMode: theme,
        debugShowCheckedModeBanner: false,
        navigatorKey: navigatorKey,
        scaffoldMessengerKey: snackbarKey,
        home: BlocBuilder<AuthenticationBloc, AuthenticationStatus>(
          bloc: Dependencies.blocs.auth,
          builder: (context, state) {
            switch (state) {
              case AuthenticationStatus.authenticated:
                return const Home();

              case AuthenticationStatus.unauthenticated:
                return const LoginPage();

              default:
                return const SplashPage();
            }
          },
        ),
        onGenerateRoute: (RouteSettings routeSettings) => SplashPage.route(),
        localizationsDelegates: AppLocalizations.localizationsDelegates,
        supportedLocales: AppLocalizations.supportedLocales,
      ),
    );
  }
}
