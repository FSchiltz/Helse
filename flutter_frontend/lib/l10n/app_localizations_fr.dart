// ignore: unused_import
import 'package:intl/intl.dart' as intl;

import 'app_localizations.dart';

// ignore_for_file: type=lint

/// The translations for French (`fr`).
class AppLocalizationsFr extends AppLocalizations {
  AppLocalizationsFr([String locale = 'fr']) : super(locale);

  @override
  String get administration => 'Administration';

  @override
  String get administrationOnlineOnly => 'Les paramètres d’administration sont uniquement disponibles en ligne.';

  @override
  String get offlineLoginFailed => 'La connexion hors ligne n’a pas pu créer une session locale.';

  @override
  String get peopleWithCredentialsOnlineOnly =>
      'Les personnes disposant d’identifiants de connexion ne peuvent être créées qu’en ligne.';

  @override
  String get createdRecordIdMissing => 'Le serveur n’a pas renvoyé d’identifiant pour l’élément créé.';

  @override
  String get groupIdRequired => 'Un identifiant de groupe est requis.';

  @override
  String get logout => 'Déconnexion';

  @override
  String get settings => 'Configuration';

  @override
  String get import => 'Importation';

  @override
  String get days => 'jours';

  @override
  String get months => 'mois';

  @override
  String get years => 'années';

  @override
  String get yeartodate => 'Année en cours';

  @override
  String get today => 'Aujourd\'hui';

  @override
  String get importHistory => 'Historique des importations';

  @override
  String get syncHistory => 'Historique de la synchronisation';

  @override
  String get initialrange => 'Durée initale';

  @override
  String get start => 'Start';

  @override
  String get stop => 'Stop';

  @override
  String get end => 'fin';

  @override
  String get notificationTime => 'Date de notification';

  @override
  String error(String error) {
    return 'Erreur: $error';
  }

  @override
  String get errorOccurred => 'Une erreur s’est produite.';

  @override
  String get password => 'Mot de passe';

  @override
  String get username => 'Nom d\'utilisateur';

  @override
  String get name => 'Nom';

  @override
  String get surname => 'Prénom';

  @override
  String get confirmpassword => 'Confirmation du mot de passe';

  @override
  String get email => 'Email';

  @override
  String get type => 'Type';

  @override
  String get eventSettings => 'Options d\'événements';

  @override
  String get generalSettings => 'Options générales';

  @override
  String get metricSettings => 'Options des metriques';

  @override
  String get userSettings => 'Options des utilisateurs';

  @override
  String get added => 'Ajouté avec succes';

  @override
  String get add => 'Ajouter';

  @override
  String addItem(String item) {
    return 'Ajouter un $item';
  }

  @override
  String get submit => 'Soumettre';

  @override
  String get description => 'Description';

  @override
  String get addPatients => 'Ajouter un nouveau patient';

  @override
  String get edit => 'Editer';

  @override
  String get share => 'Partager';

  @override
  String get patients => 'Patients';

  @override
  String get ok => 'OK';

  @override
  String get cancel => 'Annuler';

  @override
  String get deleteMetric => 'Supprimer la métrique ?';

  @override
  String get deleteEvent => 'Supprimer l\'événement ?';

  @override
  String detailof(String item) {
    return 'Détail de $item';
  }

  @override
  String range(String from, String to) {
    return 'Du $from au $to';
  }

  @override
  String get nodata => 'Pas de données';

  @override
  String get notask => 'Pas de taches';

  @override
  String get serverurl => 'url du serveur';

  @override
  String get url => 'url';

  @override
  String invalid(String item) {
    return '$item invalide';
  }

  @override
  String get login => 'Connexion';

  @override
  String loginwith(String provider) {
    return 'Connexion via $provider';
  }

  @override
  String get create => 'Créer';

  @override
  String get createAccount => 'Créez votre compte';

  @override
  String get adminDescription => 'C\'est le compte administrateur du serveur';

  @override
  String get welcome => 'Bienvenue';

  @override
  String get welcomenew => 'Utilisateur créé, bienvenue';

  @override
  String get deleteUser => 'Supprimer l\'utilisateur ?';

  @override
  String get delete => 'Supprimer';

  @override
  String get saved => 'Sauvé avec succes';

  @override
  String get save => 'Sauver';

  @override
  String get events => 'Evénements';

  @override
  String get metrics => 'Métriques';

  @override
  String get metricgroups => 'Groupes de métriques';

  @override
  String get visible => 'Visible';

  @override
  String get widgetType => 'Type de widget';

  @override
  String get detailType => 'Type de détail';

  @override
  String get date => 'Date';

  @override
  String get value => 'Valeur';

  @override
  String get tag => 'Tag';

  @override
  String get source => 'Source';

  @override
  String get treatment => 'traitement';

  @override
  String get showOnDashboard => 'Afficher sur le tableau de bord';

  @override
  String get patientsSettings => 'Options des patients';

  @override
  String get localSettings => 'Options';

  @override
  String get general => 'Général';

  @override
  String get healthsync => 'Synchro Health';

  @override
  String get users => 'Utilisateurs';

  @override
  String get enable => 'Activer';

  @override
  String lastStatus(String status) {
    return 'Dernier status: $status';
  }

  @override
  String lastRun(String date) {
    return 'Dernière execution';
  }

  @override
  String get resetLastRun => 'Réinitialiser la dernière execution';

  @override
  String get syncFit => 'Synchronisation avec Google health';

  @override
  String get syncBackgroundToggle => 'Synchroniser en arrière plan';

  @override
  String get syncHistoryToggle => 'Synchroniser aussi les données historiques';

  @override
  String get sessions => 'Connexions';

  @override
  String sessionCount(int count) {
    return '$count sessions';
  }

  @override
  String timeLeft(String time) {
    return 'Temps restant : $time';
  }

  @override
  String get expired => 'expirée';

  @override
  String accessTokenExpires(String time) {
    return 'Temps restant du jeton d\'accès : $time';
  }

  @override
  String get cleanSessions => 'Supprimer toutes les sessions';

  @override
  String get confirmCleanSessions => 'Êtes-vous sûr de vouloir supprimer toutes les sessions ?';

  @override
  String get constants => 'Constantes';

  @override
  String get id => 'Id';

  @override
  String get code => 'Code';

  @override
  String get unit => 'Unité';

  @override
  String get group => 'Groupe';

  @override
  String get summary => 'Résumé';

  @override
  String get total => 'Total';

  @override
  String get mean => 'Moyenne';

  @override
  String eventInformationSummary(String total, int length, String mean) {
    return 'Total de $total en $length sessions avec une moyenne de $mean';
  }

  @override
  String get color => 'Couleur';

  @override
  String searchItem(String item) {
    return 'Rechercher dans $item';
  }

  @override
  String get min => 'Min';

  @override
  String get max => 'Max';

  @override
  String get defaultdate => 'Range par défault';

  @override
  String get theme => 'Theme';

  @override
  String get interface => 'Interface';

  @override
  String get update => 'Edition';

  @override
  String get identifier => 'Identifiant';

  @override
  String get timeShiftExplanation =>
      'Entré une durée avec laquelle decaller la plage horaires au format  HH:mm:SS /n (Par example pour pour avoir les événements du sommeil du soir avant, utiliser 06:00:00)';

  @override
  String bulkEvent(int count) {
    return 'Edition de $count events';
  }

  @override
  String bulkMetric(int count) {
    return 'Edition de $count metriques';
  }

  @override
  String get importLabel => 'Import external metric';

  @override
  String get file => 'File';

  @override
  String get upload => 'Upload';

  @override
  String get fromExisting => 'From existing';

  @override
  String get offline => 'Utiliser l’application hors ligne';

  @override
  String get offlineBanner => 'Déconnecté';

  @override
  String get offlineConnectionLost =>
      'Connexion perdue. Les modifications effectuées hors ligne seront synchronisées une fois la connexion rétablie. Certaines données peuvent ne pas être visibles d’ici là.';

  @override
  String get offlineLocalStorage => 'Tout est stocké localement sur cet appareil dans une base de données SQLite.';

  @override
  String get savedToServer => 'Sauvegardé sur le serveur';

  @override
  String get localOnlyCopy => 'Copie locale uniquement';

  @override
  String get syncStatus => 'Statut de synchronisation';

  @override
  String get export => 'Export';

  @override
  String get keepConnected => 'Keep Connected';

  @override
  String get repairLocalChanges => 'Réparer les modifications locales';

  @override
  String get noLocalChangesToRepair => 'Aucun enregistrement local invalide à réparer.';

  @override
  String get offlineFileDataMissing => 'Les données locales du fichier sont manquantes.';

  @override
  String get replaceMissingFile => 'Sélectionner un fichier de remplacement';

  @override
  String get retrySync => 'Relancer la synchronisation';

  @override
  String get resetAsk => 'Restore this version?';

  @override
  String get resetConfirm => 'The record will be restored to the state immediately before this change.';

  @override
  String get noHistory => 'No history is available for this record.';

  @override
  String get oldValue => 'Previous value';

  @override
  String get newValue => 'Old value';
}
