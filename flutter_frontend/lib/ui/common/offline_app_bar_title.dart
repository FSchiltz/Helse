import 'package:flutter_bloc/flutter_bloc.dart';
import 'package:material_ui/material_ui.dart';

import '../../helpers/translation.dart';
import '../../logic/account/server_state.dart';

class OfflineAppBarTitle extends StatelessWidget {
  const OfflineAppBarTitle({required this.server, super.key});

  final ServerState server;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);

    return BlocBuilder<ServerState, ServerStatus>(
      bloc: server,
      builder: (context, status) {
        if (status.offline) {
          if (status.userInitiatedOffline) {
            // TODO add a button here to allow to connect to a server from an offline mode
            return _OfflineInfoMenu(
              message: Translation.of(context).offlineLocalStorage,
              backgroundColor: theme.colorScheme.secondaryContainer,
              textColor: theme.colorScheme.onSecondaryContainer,
              child: Container(
                padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 6),
                decoration: BoxDecoration(
                  color: theme.colorScheme.secondaryContainer,
                  borderRadius: BorderRadius.circular(0),
                ),
                child: Icon(Icons.cloud_off, size: 24, color: theme.colorScheme.onSecondaryContainer),
              ),
            );
          }

          return _OfflineInfoMenu(
            message: Translation.of(context).offlineConnectionLost,
            backgroundColor: theme.colorScheme.errorContainer,
            textColor: theme.colorScheme.onErrorContainer,
            child: Container(
              padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 6),
              decoration: BoxDecoration(
                color: theme.colorScheme.errorContainer,
                borderRadius: BorderRadius.circular(0),
              ),
              child: Row(
                mainAxisSize: MainAxisSize.min,
                children: [
                  Icon(Icons.cloud_off, size: 24, color: theme.colorScheme.onErrorContainer),
                  const SizedBox(width: 6),
                  Text(
                    Translation.of(context).offlineBanner,
                    style: TextStyle(color: theme.colorScheme.onErrorContainer, fontSize: 18),
                  ),
                ],
              ),
            ),
          );
        }

        return const SizedBox.shrink();
      },
    );
  }
}

class const _OfflineInfoMenu({
  required final String message,
  final Color? backgroundColor,
  final Color? textColor,
  required final Widget child,
}) extends StatelessWidget {
  @override
  Widget build(BuildContext context) {
    return MenuAnchor(
      style: MenuStyle(backgroundColor: WidgetStatePropertyAll(backgroundColor)),
      menuChildren: [
        SizedBox(
          width: 240,
          child: Container(
            margin: const EdgeInsets.all(8),
            decoration: BoxDecoration(
              color: backgroundColor,
              border: Border.all(color: Theme.of(context).colorScheme.outlineVariant),
              borderRadius: BorderRadius.circular(8),
            ),
            child: Padding(
              padding: const EdgeInsets.all(12),
              child: Text(message, style: Theme.of(context).textTheme.bodyMedium?.copyWith(color: textColor)),
            ),
          ),
        ),
      ],
      builder: (context, controller, _) =>
          InkWell(onTap: () => controller.isOpen ? controller.close() : controller.open(), child: child),
    );
  }
}
