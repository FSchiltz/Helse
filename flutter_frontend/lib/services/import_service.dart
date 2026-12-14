import 'package:file_selector/file_selector.dart';
import 'package:helse/services/swagger/generated_code/helseapi.swagger.dart';

abstract interface class ImportService {
  Future<List<ImportType>?> fileTypes();

  Future<TaskId?> import(XFile file, int type, int? patient);

  Future<JobResult?> status(String id);

  Future<TaskId?> importData(ImportData file, String? jobId, {int? patient, String? taskName, String? name});

  Future<List<JobResultInfo>> getJobs();

  Future<String?> export();
}
