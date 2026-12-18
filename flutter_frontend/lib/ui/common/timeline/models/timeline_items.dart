import 'package:helse/ui/common/timeline/models/timeline_node.dart';
import 'package:material_ui/material_ui.dart';

class TimelineItems<T> {
  final List<TimelineNode<T>> items;
  final DateTimeRange date;
  final bool skipped;

  new({required this.items, required this.date, required this.skipped});
}
