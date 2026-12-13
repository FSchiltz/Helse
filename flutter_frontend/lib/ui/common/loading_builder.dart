import 'package:material_ui/material_ui.dart';
import 'package:helse/l10n/app_localizations.dart';
import 'package:helse/ui/common/loader.dart';

class LoadingBuilder<T> extends StatefulWidget {
  final Future<T> Function(bool refresh) getData;
  final Widget Function(BuildContext context, T data, void Function() callback) builder;
  final Widget Function(BuildContext context, Object error, StackTrace? stackTrace)? errorBuilder;
  const LoadingBuilder(this.getData, {super.key, required this.builder, this.errorBuilder});

  @override
  State<LoadingBuilder<T>> createState() => _LoadingBuilderState<T>();
}

class _LoadingBuilderState<T> extends State<LoadingBuilder<T>> {
  bool _refresh = false;

  void reset() {
    setState(() {
      _refresh = !_refresh;
    });
  }

  @override
  Widget build(Object context) {
    return FutureBuilder<T>(
      future: widget.getData(_refresh),
      builder: (context, snapshot) {
        // Checking if future is resolved
        if (snapshot.connectionState == ConnectionState.done) {
          // If we got an error
          if (snapshot.hasError) {
            if (widget.errorBuilder != null) {
              return widget.errorBuilder!(context, snapshot.error!, snapshot.stackTrace);
            }
            return Center(
              child: Column(
                mainAxisSize: MainAxisSize.min,
                children: [
                  Icon(Icons.error_outline, color: Theme.of(context).colorScheme.error),
                  Text(AppLocalizations.of(context).errorOccurred),
                ],
              ),
            );
            // if we got our data
          } else if (snapshot.hasData) {
            return widget.builder(context, snapshot.requireData, reset);
          }
        }
        return const Center(child: SizedBox(width: 50, height: 50, child: HelseLoader()));
      },
    );
  }
}
