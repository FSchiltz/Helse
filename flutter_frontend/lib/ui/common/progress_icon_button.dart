import 'package:material_ui/material_ui.dart';
import 'package:helse/logic/event.dart';
import 'package:helse/ui/common/loader.dart';

class ProgressIconButton extends StatelessWidget {
  const ProgressIconButton({super.key, required this.state, this.icon, this.onOpen, this.progress, this.info});

  final SubmissionStatus state;
  final IconData? icon;
  final void Function()? onOpen;
  final double? progress;
  final String? info;

  @override
  Widget build(BuildContext context) {
    Color? color;
    bool static = true;
    switch (state) {
      case SubmissionStatus.success:
        color = Colors.green;
        break;
      case SubmissionStatus.failure:
        color = Colors.red;
        break;
      case SubmissionStatus.inProgress:
        static = false;
        break;
      default:
        color = null;
    }

    final progressValue = progress;

    return Stack(
      children: [
        if (info != null) Positioned(top: 0, child: Text(info ?? '')),
        if (state == SubmissionStatus.inProgress && progressValue != null)
          Positioned(
            left: 0,
            right: 0,
            bottom: 0,
            child: SizedBox(width: 40, height: 6, child: LinearProgressIndicator(value: progressValue / 100)),
          ),
        HelseLoader(static: static, color: color, size: 22, onTouch: onOpen, icon: icon),
      ],
    );
  }
}
