import 'dart:async';

import 'package:collection/collection.dart';
import 'package:file_selector/file_selector.dart';
import 'package:flutter/foundation.dart';
import 'package:helse/di/dependencies.dart';
import 'package:helse/logic/event.dart';
import 'package:helse/logic/task_bloc.dart';
import 'package:helse/logic/task_result.dart';
import 'package:helse/services/swagger/generated_code/helseapi.swagger.dart';
import 'package:helse/ui/common/notification.dart';
import 'package:open_file/open_file.dart';

class ImportLogic {
  final Map<String, JobResult> jobs = {};
  final Map<String, ({DateTime start, DateTime end})> _taskImportRanges = {};
  final StreamController<({DateTime start, DateTime end})> _completedImportRanges =
      StreamController<({DateTime start, DateTime end})>.broadcast();

  ImportLogic();

  Stream<({DateTime start, DateTime end})> get completedImportRanges => _completedImportRanges.stream;

  bool isEnabled() {
    return jobs.values.any((job) => job.status == JobStatus.inprogress || job.status == JobStatus.notstarted);
  }

  static ({DateTime start, DateTime end})? dateRangeFor(ImportData data) {
    DateTime? start;
    DateTime? end;

    void include(DateTime first, DateTime last) {
      final rangeStart = first.isBefore(last) ? first : last;
      final rangeEnd = first.isAfter(last) ? first : last;
      if (start == null || rangeStart.isBefore(start!)) {
        start = rangeStart;
      }
      if (end == null || rangeEnd.isAfter(end!)) {
        end = rangeEnd;
      }
    }

    for (final metric in data.metrics ?? <CreateMetric>[]) {
      include(metric.date, metric.date);
    }
    for (final event in data.events ?? <CreateEvent>[]) {
      include(event.start, event.stop);
    }

    return start == null || end == null ? null : (start: start!, end: end!);
  }

  Future<Execution> sync() async {
    var entries = jobs.entries.toList();
    SubmissionStatus result = SubmissionStatus.initial;
    double progress = 0;
    int count = 0;

    for (var serverJob in entries) {
      if (serverJob.value.status == JobStatus.inprogress || serverJob.value.status == JobStatus.notstarted) {
        var status = await Dependencies.services.import.status(serverJob.key);
        if (status != null) {
          if (status.status == JobStatus.done) {
            Notify.showSystem('${status.description} done', description: status.description, channel: "Imports");
          }

          for (final entry in status.tasks.entries) {
            final task = parseTaskResult(entry.value);
            final previousTask = serverJob.value.tasks[entry.key];
            if (task.status == JobStatus.done &&
                (previousTask == null || parseTaskResult(previousTask).status != JobStatus.done)) {
              final importRange = _taskImportRanges.remove(entry.key);
              if (importRange != null) {
                _completedImportRanges.add(importRange);
              }
            } else if (task.status == JobStatus.inerror || task.status == JobStatus.cancel) {
              _taskImportRanges.remove(entry.key);
            }

            if (status.status == JobStatus.inerror) {
              Notify.showSystem(
                '${task.description} failed',
                description: '${task.error}',
                kind: NotificationKind.error,
                channel: "Imports",
              );
            } else if (status.status == JobStatus.inprogress) {
              count++;
              result = SubmissionStatus.inProgress;
              progress = progress + (task.progress ?? 0);
            }
          }
          jobs[serverJob.key] = status;
        }
      }
    }

    return Execution(DateTime.now(), result, [TaskExecution(progress: (count > 0) ? progress / count : 100)]);
  }

  void add(String id, String taskId, String description, {ImportData? data}) {
    final importRange = data == null ? null : dateRangeFor(data);
    if (importRange != null) {
      _taskImportRanges[taskId] = importRange;
    }

    var job = jobs.putIfAbsent(
      id,
      () => JobResult(
        status: JobStatus.notstarted,
        userId: 0,
        enque: DateTime.now(),
        tasks: {},
        description: description,
      ),
    );

    final isNewTask = !job.tasks.containsKey(taskId);
    job.tasks.putIfAbsent(
      taskId,
      () => TaskResult(status: JobStatus.notstarted, progress: null, description: "", start: DateTime.now()),
    );

    if (isNewTask &&
        (job.status == JobStatus.done || job.status == JobStatus.inerror || job.status == JobStatus.cancel)) {
      jobs[id] = job.copyWith(status: JobStatus.notstarted);
    }
  }

  Future<void> import(XFile content, int type, int? patient) async {
    var id = await Dependencies.services.import.import(content, type, patient);
    if (id == null) {
      throw StateError("Incorrect job id");
    }

    // todo better description
    add(id.jobId, id.id, "Import data");
  }

  List<Execution> executions() {
    return jobs.entries
        .sortedByCompare((e) => e.value.enque, (a, b) => -a.compareTo(b))
        .map(
          (e) => Execution(
            e.value.enque,
            _getStatus(e.value.status),
            e.value.tasks.values
                .map(parseTaskResult)
                .map(
                  (t) => TaskExecution(
                    progress: t.progress,
                    title: t.description,
                    status: t.error ?? t.result,
                    state: _getStatus(t.status),
                  ),
                )
                .toList(),
            title: e.value.description,
          ),
        )
        .toList();
  }

  SubmissionStatus _getStatus(JobStatus? status) {
    switch (status) {
      case JobStatus.notstarted:
      case JobStatus.swaggerGeneratedUnknown:
      case null:
        return SubmissionStatus.initial;
      case JobStatus.inprogress:
        return SubmissionStatus.inProgress;
      case JobStatus.done:
        return SubmissionStatus.success;
      case JobStatus.inerror:
      case JobStatus.cancel:
        return SubmissionStatus.failure;
    }
  }

  Future<void> export() async {
    // Only support local for now
    // get the database path
    // downoad the file so the user can have it somewhere
    var path = await Dependencies.services.import.export();
    if (path == null) {
      return;
    }
    var dir = await Dependencies.logics.files.getSavePath("Helse", null);
    if (dir == null) {
      return;
    }

    final XFile textFile = XFile(path, mimeType: "application/vnd.sqlite3", name: "Helse.sqlite");
    await textFile.saveTo(dir);
    Notify.showSystem(
      'Database exported',
      description: 'Saved to $dir',
      kind: NotificationKind.success,
      channel: "Exports",
    );

    Notify.showIcon(NotificationKind.success);

    bool open = !kIsWeb;
    if (open) await OpenFile.open(path);
  }
}
