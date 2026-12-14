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
            return Container(
              padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 6),
              decoration: BoxDecoration(
                color: theme.colorScheme.secondaryContainer,
                borderRadius: BorderRadius.circular(0),
              ),
              child: Icon(Icons.cloud_off, size: 24, color: theme.colorScheme.onSecondaryContainer),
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
