import 'dart:math';

import 'package:helse/ui/common/mouse_overlay.dart';
import 'package:helse/ui/common/timeline/models/timeline_items.dart';
import 'package:helse/ui/common/timeline/models/timeline_node.dart';
import 'package:helse/ui/common/timeline/subgraph/bucket_info.dart';
import 'package:helse/ui/common/timeline/subgraph/timeline_day_header.dart';
import 'package:helse/ui/common/timeline/subgraph/timeline_grid.dart';
import 'package:helse/ui/common/timeline/subgraph/timeline_header.dart';
import 'package:material_ui/material_ui.dart';
import 'package:helse/ui/common/timeline/event_layout.dart';
import 'package:helse/ui/common/timeline/event_transition_painter.dart';
import 'package:helse/ui/common/timeline/timeline_filler.dart';

final class _ChartsWidget<T> {
  final List<Widget> bars;
  final List<EventLayout<T>> layouts;
  new(this.bars, this.layouts);
}

class TimelineSubgraph<T> extends StatelessWidget {
  static const double headerHeight = 50;
  static const double touchDetectionRadius = 20.0;

  final TimelineItems<T> events;
  final void Function(List<T> event)? onselect;
  final Color Function(String label) getColor;

  /// If the events are to be linked together by a vertical line
  final bool link;
  final double widthCoef;
  final double rowHeight;
  final BucketInfo bucket;

  const TimelineSubgraph(
    this.events, {
    super.key,
    this.onselect,
    required this.widthCoef,
    required this.getColor,
    required this.link,
    required this.rowHeight,
    required this.bucket,
  });

  @override
  Widget build(BuildContext context) {
    final labels = events.items.map((e) => e.label).toSet().toList();
    final rowCount = labels.length;
    final List<Widget> headerDay = [];
    final List<Widget> header = [];
    final List<Widget> grid = [];
    DateTime currentDate = events.date.start;
    final totalWidth = bucket.getWidth(events.date.start, events.date.end);
    final boxWidth = 60.0 * bucket.widthCoef;
    DateTime? previous;

    while (currentDate.isBefore(events.date.end)) {
      final nextDate = currentDate.add(bucket.duration);
      final bucketEnd = nextDate.isAfter(events.date.end) ? events.date.end : nextDate;

      if (previous == null ||
          (currentDate.day != previous.day &&
              currentDate.month != previous.month &&
              currentDate.year != currentDate.year)) {
        headerDay.add(TimelineDayHeader(boxWidth, currentDate));
      } else {
        headerDay.add(TimelineFiller(boxWidth));
      }

      previous = bucketEnd;

      header.add(TimelineHeader(boxWidth: boxWidth, utc: currentDate));
      grid.add(TimelineGrid(boxWidth: boxWidth));

      currentDate = bucketEnd;
    }

    final bars = _buildChartBars(events, rowHeight);

    return Stack(
      fit: StackFit.loose,
      children: [
        Row(children: grid),
        SizedBox(
          height: headerHeight / 2,
          child: Row(children: headerDay),
        ),
        Container(
          margin: EdgeInsets.only(top: headerHeight / 2),
          child: SizedBox(
            height: headerHeight / 2,
            child: Row(children: header),
          ),
        ),
        if (link)
          Positioned(
            top: headerHeight,
            left: 0,
            right: 0,
            bottom: 0,
            child: IgnorePointer(child: CustomPaint(painter: EventTransitionPainter(bars.layouts))),
          ),
        Container(
          margin: const EdgeInsets.only(top: 52.0),
          child: SizedBox(
            width: totalWidth,
            height: rowCount * rowHeight + headerHeight,
            child: TouchAreaOverlay(              
              child: GestureDetector(
                behavior: HitTestBehavior.translucent,
                onTapDown: (details) {
                  _handleTouch(details.localPosition, bars.layouts);
                },
                child: Stack(clipBehavior: Clip.none, children: bars.bars),
              ),
            ),
          ),
        ),
      ],
    );
  }

  void _handleTouch(Offset position, List<EventLayout<T>> layouts) {
    final callback = onselect;
    if (callback == null) return;

    final selectedEvents = <T>[];

    for (final layout in layouts) {
      final event = layout.event;

      // Account for the chart's top margin.
      final center = Offset((layout.left + layout.right) / 2, layout.centerY);

      final distance = (position - center).distance;

      if (distance <= touchDetectionRadius ||
          (position.dx >= layout.left - touchDetectionRadius &&
              position.dx <= layout.right + touchDetectionRadius &&
              position.dy >= layout.centerY - rowHeight / 2 - touchDetectionRadius &&
              position.dy <= layout.centerY + rowHeight / 2 + touchDetectionRadius)) {
        selectedEvents.addAll(event.items);
      }
    }

    callback(selectedEvents);
  }

  double _distance(DateTime start, DateTime end) {
    final clippedStart = start.isBefore(events.date.start) ? events.date.start : start;
    final clippedEnd = end.isAfter(events.date.end) ? events.date.end : end;
    return bucket.getWidth(clippedStart, clippedEnd);
  }

  _ChartsWidget<T> _buildChartBars(TimelineItems<T> events, double rowHeight) {
    final List<EventLayout<T>> layouts = [];
    final List<Widget> bars = [];
    final Map<String, List<TimelineNode<T>>> orderedData = {};

    for (final node in events.items) {
      orderedData.putIfAbsent(node.label, () => []).add(node);
    }

    int rowIndex = 0;

    for (final group in orderedData.entries) {
      final rowTop = rowIndex * rowHeight;
      final color = getColor.call(group.key);

      for (final item in group.value) {
        final left = _distance(events.date.start, item.start);
        final widgetWidth = max(1.0, _distance(item.start, item.stop));

        layouts.add(
          EventLayout(
            event: item,
            left: left,
            right: left + widgetWidth,
            centerY: rowTop + (rowHeight / 2),
            color: color,
          ),
        );

        bars.add(
          Positioned(
            left: left,
            top: rowTop,
            child: Container(
              width: widgetWidth,
              height: rowHeight - 8,
              decoration: BoxDecoration(color: color.withAlpha(150), borderRadius: BorderRadius.circular(3)),
            ),
          ),
        );
      }

      rowIndex++;
    }

    return _ChartsWidget(bars, layouts);
  }
}
