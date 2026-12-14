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
            return MenuAnchor(
              menuChildren: [
                SizedBox(
                  width: 240,
                  child: Padding(
                    padding: const EdgeInsets.all(12),
                    child: Text(Translation.of(context).offlineLocalStorage),
                    // TODO add a button here to allow to connect to a server from an offline mode
                  ),
                ),
              ],
              builder: (context, controller, child) => InkWell(
                onTap: () => controller.isOpen ? controller.close() : controller.open(),
                child: Container(
                  padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 6),
                  decoration: BoxDecoration(
                    color: theme.colorScheme.secondaryContainer,
                    borderRadius: BorderRadius.circular(0),
                  ),
                  child: Icon(Icons.cloud_off, size: 24, color: theme.colorScheme.onSecondaryContainer),
                ),
              ),
            );
          }

          return Container(
            padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 6),
            decoration: BoxDecoration(color: theme.colorScheme.errorContainer, borderRadius: BorderRadius.circular(0)),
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
          );
        }

        return const SizedBox.shrink();
      },
    );
  }
}
