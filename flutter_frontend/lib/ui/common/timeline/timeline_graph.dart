import 'dart:math';

import 'package:helse/helpers/tracing/profiler.dart';
import 'package:helse/ui/common/timeline/subgraph/bucket_info.dart';
import 'package:helse/ui/common/timeline/subgraph/timeline_subgraph.dart';
import 'package:helse/ui/common/timeline/timeline_skip.dart';
import 'package:material_ui/material_ui.dart';
import 'package:helse/helpers/translation.dart';
import 'package:helse/ui/common/timeline/time_line_labels.dart';
import 'package:helse/ui/common/timeline/models/timeline_items.dart';
import 'package:helse/ui/common/timeline/models/timeline_node.dart';

class TimelineGraph<T> extends StatefulWidget {
  final List<TimelineNode<T>> events;
  final DateTimeRange date;
  final void Function(List<T> event)? onselect;
  final Color Function(String label) getColor;
  final bool link;
  final double widthCoef;
  final double rowHeight;

  const TimelineGraph(
    this.events,
    this.date, {
    super.key,
    this.onselect,
    this.widthCoef = 2,
    required this.getColor,
    this.link = true,
    this.rowHeight = 18,
  });

  @override
  State<TimelineGraph<T>> createState() => _EventsTimelineGraphState<T>();
}

class _EventsTimelineGraphState<T> extends State<TimelineGraph<T>> {
  double _timelineWidth = 0;
  List<TimelineItems<T>> _timeline = [];
  late BucketInfo _bucket;

  final ScrollController _scrollController = ScrollController();

  @override
  void initState() {
    super.initState();
    _bucket = BucketInfo.build(widget.date.duration, widget.widthCoef);
    _timeline = Profiler.measureSync('events.group', () => _group(widget.events, widget.rowHeight));
  }

  @override
  void dispose() {
    _scrollController.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final labels = widget.events.map((e) => e.label).toSet().toList();
    final rowCount = labels.length;

    return widget.events.isEmpty
        ? Padding(
            padding: const EdgeInsets.only(top: 16.0),
            child: Text(Translation.of(context).nodata, style: Theme.of(context).textTheme.labelLarge),
          )
        : Row(
            mainAxisAlignment: MainAxisAlignment.spaceBetween,
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Padding(
                padding: EdgeInsets.only(top: TimelineSubgraph.headerHeight),
                child: TimelineLabels(labels: labels, height: widget.rowHeight),
              ),
              Expanded(
                child: Scrollbar(
                  interactive: true,
                  controller: _scrollController,
                  child: SingleChildScrollView(
                    controller: _scrollController,
                    scrollDirection: Axis.horizontal,
                    child: _buildChart(_timeline, rowCount, widget.rowHeight, context),
                  ),
                ),
              ),
            ],
          );
  }

  List<TimelineItems<T>> _group(List<TimelineNode<T>> events, double rowHeight) {
    final List<TimelineItems<T>> timeline = [];

    DateTime currentDate = widget.date.start;
    bool skipping = false;
    DateTime startSkipping = widget.date.start;

    _timelineWidth = 0;

    final bucketDuration = _bucket.duration;

    if (bucketDuration <= Duration.zero) {
      throw ArgumentError.value(bucketDuration, 'bucketDuration', 'Must be greater than zero');
    }

    while (currentDate.isBefore(widget.date.end)) {
      final nextDate = currentDate.add(bucketDuration);
      final bucketEnd = nextDate.isAfter(widget.date.end) ? widget.date.end : nextDate;
      final existing = events.where((x) => x.start.isBefore(bucketEnd) && x.stop.isAfter(currentDate));
      final width = _bucket.getWidth(currentDate, bucketEnd);

      if (existing.isNotEmpty) {
        _timelineWidth += width;

        if (skipping) {
          skipping = false;

          timeline.add(
            TimelineItems(
              date: DateTimeRange(start: startSkipping, end: currentDate),
              skipped: true,
              items: [],
            ),
          );
        }

        final lastItem = timeline.isNotEmpty ? timeline.last : null;

        if (lastItem != null && !lastItem.skipped && lastItem.date.end == currentDate) {
          // Extend the existing bucket and append its events.
          lastItem.date = DateTimeRange(start: lastItem.date.start, end: bucketEnd);
          lastItem.items.addAll(existing);
        } else {
          timeline.add(
            TimelineItems(
              items: existing.toList(),
              date: DateTimeRange(start: currentDate, end: bucketEnd),
              skipped: false,
            ),
          );
        }
      } else if (!skipping) {
        _timelineWidth += TimelineSkip.skippedWidth * widget.widthCoef;
        skipping = true;
        startSkipping = currentDate;
      }

      currentDate = bucketEnd;
    }

    if (skipping) {
      timeline.add(
        TimelineItems(
          date: DateTimeRange(start: startSkipping, end: widget.date.end),
          skipped: true,
          items: [],
        ),
      );
    }

    return timeline;
  }

  Widget _buildChart(List<TimelineItems<T>> events, int rowCount, double rowHeight, BuildContext context) {
    final chartWidth = max(_timelineWidth, 500.0); // TODO use the screen width here

    return SizedBox(
      width: chartWidth,
      child: Row(
        children: events
            .map(
              (x) => x.skipped
                  ? TimelineSkip(widget.widthCoef)
                  : TimelineSubgraph(
                      x,
                      getColor: widget.getColor,
                      link: widget.link,
                      widthCoef: widget.widthCoef,
                      rowHeight: widget.rowHeight,
                      onselect: widget.onselect,
                      bucket: _bucket,
                    ),
            )
            .toList(),
      ),
    );
  }
}
