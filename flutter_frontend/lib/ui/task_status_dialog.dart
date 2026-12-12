import 'package:material_ui/material_ui.dart';
import 'package:helse/helpers/date_helper.dart';
import 'package:helse/helpers/translation.dart';
import 'package:helse/logic/event.dart';
import 'package:helse/logic/task_bloc.dart';
import 'package:helse/ui/common/layout/square_dialog.dart';
import 'package:helse/ui/common/ui_constants.dart';
import 'package:helse/ui/local_change_repair_dialog.dart';

class TaskStatusDialog extends StatelessWidget {
  final List<Execution> tasks;
  final String title;
  const TaskStatusDialog(this.tasks, this.title, {super.key});

  @override
  Widget build(BuildContext context) {
    var locale = Translation.of(context);
    return SquareDialog(
      title: Text(title),
      content: tasks.isEmpty
          ? Text(locale.notask)
          : SizedBox(
              height: 800,
              width: 400,
              child: ListView(shrinkWrap: true, children: [for (final job in tasks) _jobCard(job, context)]),
            ),
    );
  }

  Widget _jobCard(Execution job, BuildContext context) {
    if (job.tasks.length <= 1) {
      final task = job.tasks.isEmpty
          ? TaskExecution(title: job.title, status: job.status, progress: job.progress, state: job.state)
          : job.tasks.single;
      return _taskCard(job, task, context, nested: false);
    }

    return Container(
      margin: const EdgeInsets.all(UIConstants.tablePad),
      color: Theme.of(context).colorScheme.surfaceContainerHighest,
      child: ExpansionTile(
        tilePadding: const EdgeInsets.symmetric(horizontal: UIConstants.formPad),
        childrenPadding: const EdgeInsets.fromLTRB(UIConstants.formPad, 0, UIConstants.formPad, UIConstants.formPad),
        title: Text(job.title ?? job.state.name, style: Theme.of(context).textTheme.titleMedium),
        subtitle: Text('at ${DateHelper.format(job.date, context: context)}'),
        children: [for (final task in job.tasks) _taskCard(job, task, context)],
      ),
    );
  }

  Container _taskCard(Execution job, TaskExecution task, BuildContext context, {bool nested = true}) {
    var theme = Theme.of(context).textTheme;
    var colorScheme = Theme.of(context).colorScheme;
    Color color = colorScheme.surfaceContainerHighest;
    IconData icon;
    final state = task.state ?? job.state;
    switch (state) {
      case SubmissionStatus.failure:
        color = colorScheme.errorContainer;
        icon = Icons.dangerous_sharp;
      case SubmissionStatus.success:
        color = colorScheme.primaryContainer;
        icon = Icons.check_circle_sharp;
      case SubmissionStatus.inProgress:
        color = colorScheme.secondaryContainer;
        icon = Icons.hourglass_bottom_sharp;
      case SubmissionStatus.initial:
        color = colorScheme.surfaceContainerLowest;
        icon = Icons.hourglass_top_sharp;
      case SubmissionStatus.waiting:
      case SubmissionStatus.skipped:
      case SubmissionStatus.unkown:
        icon = Icons.hourglass_disabled_sharp;
    }

    final progress = task.progress ?? 0;
    final showProgress = !nested ? progress < 100 : task.progress != null;

    if (nested) {
      return Container(
        margin: const EdgeInsets.only(top: UIConstants.tablePad),
        padding: const EdgeInsets.symmetric(horizontal: UIConstants.formPad, vertical: UIConstants.tablePad),
        color: color,
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Row(
              children: [
                Icon(icon, size: 18),
                const SizedBox(width: UIConstants.tablePad),
                Expanded(
                  child: Text(
                    task.title ?? state.name,
                    maxLines: 1,
                    overflow: TextOverflow.ellipsis,
                    style: theme.bodyMedium,
                  ),
                ),
                const SizedBox(width: UIConstants.tablePad),
                Text(state.name, style: theme.bodySmall),
              ],
            ),
            if (task.status?.isNotEmpty == true)
              Padding(
                padding: const EdgeInsets.only(top: UIConstants.tablePad),
                child: Text(task.status!, maxLines: 2, overflow: TextOverflow.ellipsis, style: theme.bodySmall),
              ),
            if (task.status?.contains('Skipped invalid local records') == true)
              TextButton.icon(
                onPressed: () =>
                    showDialog<void>(context: context, builder: (context) => const LocalChangeRepairDialog()),
                icon: const Icon(Icons.edit),
                label: Text(Translation.of(context).repairLocalChanges),
              ),
            if (showProgress)
              Padding(
                padding: const EdgeInsets.only(top: UIConstants.tablePad),
                child: Row(
                  children: [
                    Expanded(child: LinearProgressIndicator(value: progress / 100, minHeight: 6)),
                    const SizedBox(width: UIConstants.tablePad),
                    Text('${progress.toStringAsFixed(2)}%', style: theme.bodySmall),
                  ],
                ),
              ),
          ],
        ),
      );
    }

    return Container(
      margin: const EdgeInsets.all(UIConstants.tablePad),
      padding: const EdgeInsets.all(UIConstants.formPad),
      color: color,
      child: Wrap(
        alignment: WrapAlignment.start,
        spacing: UIConstants.tablePad,
        children: [
          Icon(icon),
          Text(task.title ?? state.name, style: theme.bodyMedium),
          Text('at ${DateHelper.format(job.date, context: context)}', style: theme.bodyMedium),
          Text(task.status ?? '', style: theme.bodySmall),
          if (task.status?.contains('Skipped invalid local records') == true)
            TextButton.icon(
              onPressed: () =>
                  showDialog<void>(context: context, builder: (context) => const LocalChangeRepairDialog()),
              icon: const Icon(Icons.edit),
              label: Text(Translation.of(context).repairLocalChanges),
            ),
          if (showProgress)
            Stack(
              children: [
                LinearProgressIndicator(value: progress / 100, minHeight: 20),
                Center(child: Text('${progress.toStringAsFixed(2)}%')),
              ],
            ),
        ],
      ),
    );
  }
}
