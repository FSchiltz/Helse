import 'dart:async';

import 'package:helse/helpers/tracing/profiler.dart';
import 'package:material_ui/material_ui.dart';
import 'package:helse/helpers/date_helper.dart';
import 'package:helse/di/dependencies.dart';
import 'package:helse/services/swagger/generated_code/helseapi.enums.swagger.dart';
import 'package:helse/ui/common/inputs/date_range_picker.dart';

import 'blocs/home/widget_grid.dart';

class PatientDashboard extends StatefulWidget {
  final int? person;
  const PatientDashboard({super.key, this.person});

  @override
  State<PatientDashboard> createState() => _PatientDashboardState();
}

class _PatientDashboardState extends State<PatientDashboard> with AutomaticKeepAliveClientMixin {
  DateTimeRange date = DateHelper.now();
  Key _refreshKey = UniqueKey();
  late final StreamSubscription<({DateTime start, DateTime end})> _completedImportSubscription;

  void _setDate(DateTimeRange value) {
    setState(() {
      date = value;
    });
  }

  Future<void> _setDefaultRange() async {
    DatePreset range;

    if (widget.person == null) {
      range = Dependencies.logics.settings.getDateRange();
    } else {
      range = Dependencies.logics.patientsSettings.getPatientsDateRange(widget.person);
    }

    setState(() {
      date = DateHelper.getRange(range, null);
    });
  }

  @override
  void initState() {
    super.initState();
    Profiler.mark('patient.dashboard.opened');
    _completedImportSubscription = Dependencies.logics.import.completedImportRanges.listen((importRange) {
      if (mounted && !importRange.start.isAfter(date.end) && !importRange.end.isBefore(date.start)) {
        setState(() {
          _refreshKey = UniqueKey();
        });
      }
    });
    _setDefaultRange();
  }

  @override
  void dispose() {
    _completedImportSubscription.cancel();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    super.build(context);
    return SingleChildScrollView(
      child: Padding(
        padding: const EdgeInsets.all(8.0),
        child: Column(
          children: [
            Padding(padding: const EdgeInsets.all(8.0), child: DateRangePicker(_setDate, date)),
            WidgetGrid(key: _refreshKey, date: date, person: widget.person),
          ],
        ),
      ),
    );
  }

  @override
  bool get wantKeepAlive => true;
}
