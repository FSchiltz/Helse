-- Store one post-operation snapshot per history entry.
-- The initial state is captured lazily only when the first update or delete occurs.
-- This avoids recording ordinary creations while allowing the first change to be reversible.
CREATE TABLE MetricHistory (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    RecordId INTEGER NOT NULL,
    PersonId INTEGER NOT NULL,
    UserId INTEGER NOT NULL,
    Operation TEXT NOT NULL,
    ChangedAt TEXT NOT NULL DEFAULT (strftime('%Y-%m-%dT%H:%M:%fZ', 'now')),
    NewData TEXT NULL
);

CREATE TABLE EventHistory (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    RecordId INTEGER NOT NULL,
    PersonId INTEGER NOT NULL,
    UserId INTEGER NOT NULL,
    Operation TEXT NOT NULL,
    ChangedAt TEXT NOT NULL DEFAULT (strftime('%Y-%m-%dT%H:%M:%fZ', 'now')),
    NewData TEXT NULL
);

CREATE INDEX metric_history_record_changedIdx ON MetricHistory (RecordId, Id DESC);
CREATE INDEX event_history_record_changedIdx ON EventHistory (RecordId, Id DESC);
CREATE INDEX metric_history_person_changedIdx ON MetricHistory (PersonId, ChangedAt DESC);
CREATE INDEX event_history_person_changedIdx ON EventHistory (PersonId, ChangedAt DESC);

CREATE TRIGGER metric_history_update
AFTER UPDATE ON Metric
WHEN OLD.PersonId IS NOT NEW.PersonId OR
    OLD.UserId IS NOT NEW.UserId OR
    OLD.Date IS NOT NEW.Date OR
    OLD.Value IS NOT NEW.Value OR
    OLD.Tag IS NOT NEW.Tag OR
    OLD.Type IS NOT NEW.Type OR
    OLD.Source IS NOT NEW.Source OR
    OLD.Created IS NOT NEW.Created OR
    OLD.SourceId IS NOT NEW.SourceId OR
    OLD.Unit IS NOT NEW.Unit
BEGIN
    INSERT INTO MetricHistory (RecordId, PersonId, UserId, Operation, NewData)
    SELECT OLD.Id, OLD.PersonId, OLD.UserId, 'INSERT',
        json_object(
            'Id', OLD.Id, 'PersonId', OLD.PersonId, 'UserId', OLD.UserId,
            'Date', OLD.Date, 'Value', OLD.Value, 'Tag', OLD.Tag, 'Type', OLD.Type,
            'Source', OLD.Source, 'Created', OLD.Created, 'SourceId', OLD.SourceId, 'Unit', OLD.Unit
        )
    WHERE NOT EXISTS (SELECT 1 FROM MetricHistory WHERE RecordId = OLD.Id);

    INSERT INTO MetricHistory (RecordId, PersonId, UserId, Operation, NewData)
    VALUES (NEW.Id, NEW.PersonId, NEW.UserId, 'UPDATE',
        json_object(
            'Id', NEW.Id, 'PersonId', NEW.PersonId, 'UserId', NEW.UserId,
            'Date', NEW.Date, 'Value', NEW.Value, 'Tag', NEW.Tag, 'Type', NEW.Type,
            'Source', NEW.Source, 'Created', NEW.Created, 'SourceId', NEW.SourceId, 'Unit', NEW.Unit
        ));
END;

CREATE TRIGGER metric_history_delete
AFTER DELETE ON Metric
BEGIN
    INSERT INTO MetricHistory (RecordId, PersonId, UserId, Operation, NewData)
    SELECT OLD.Id, OLD.PersonId, OLD.UserId, 'INSERT',
        json_object(
            'Id', OLD.Id, 'PersonId', OLD.PersonId, 'UserId', OLD.UserId,
            'Date', OLD.Date, 'Value', OLD.Value, 'Tag', OLD.Tag, 'Type', OLD.Type,
            'Source', OLD.Source, 'Created', OLD.Created, 'SourceId', OLD.SourceId, 'Unit', OLD.Unit
        )
    WHERE NOT EXISTS (SELECT 1 FROM MetricHistory WHERE RecordId = OLD.Id);

    INSERT INTO MetricHistory (RecordId, PersonId, UserId, Operation, NewData)
    VALUES (OLD.Id, OLD.PersonId, OLD.UserId, 'DELETE', NULL);
END;

CREATE TRIGGER event_history_update
AFTER UPDATE ON Event
WHEN OLD.PersonId IS NOT NEW.PersonId OR
    OLD.UserId IS NOT NEW.UserId OR
    OLD.Type IS NOT NEW.Type OR
    OLD.Description IS NOT NEW.Description OR
    OLD.Start IS NOT NEW.Start OR
    OLD.Stop IS NOT NEW.Stop OR
    OLD.Valid IS NOT NEW.Valid OR
    OLD.NotificationSent IS NOT NEW.NotificationSent OR
    OLD.AddressId IS NOT NEW.AddressId OR
    OLD.Tag IS NOT NEW.Tag OR
    OLD.Created IS NOT NEW.Created OR
    OLD.NotificationTime IS NOT NEW.NotificationTime OR
    OLD.Source IS NOT NEW.Source OR
    OLD.SourceId IS NOT NEW.SourceId
BEGIN
    INSERT INTO EventHistory (RecordId, PersonId, UserId, Operation, NewData)
    SELECT OLD.Id, OLD.PersonId, OLD.UserId, 'INSERT',
        json_object(
            'Id', OLD.Id, 'PersonId', OLD.PersonId, 'UserId', OLD.UserId,
            'Type', OLD.Type, 'Description', OLD.Description, 'Start', OLD.Start,
            'Stop', OLD.Stop, 'Valid', OLD.Valid, 'NotificationSent', OLD.NotificationSent,
            'AddressId', OLD.AddressId, 'Tag', OLD.Tag, 'Created', OLD.Created,
            'NotificationTime', OLD.NotificationTime, 'Source', OLD.Source, 'SourceId', OLD.SourceId
        )
    WHERE NOT EXISTS (SELECT 1 FROM EventHistory WHERE RecordId = OLD.Id);

    INSERT INTO EventHistory (RecordId, PersonId, UserId, Operation, NewData)
    VALUES (NEW.Id, NEW.PersonId, NEW.UserId, 'UPDATE',
        json_object(
            'Id', NEW.Id, 'PersonId', NEW.PersonId, 'UserId', NEW.UserId,
            'Type', NEW.Type, 'Description', NEW.Description, 'Start', NEW.Start,
            'Stop', NEW.Stop, 'Valid', NEW.Valid, 'NotificationSent', NEW.NotificationSent,
            'AddressId', NEW.AddressId, 'Tag', NEW.Tag, 'Created', NEW.Created,
            'NotificationTime', NEW.NotificationTime, 'Source', NEW.Source, 'SourceId', NEW.SourceId
        ));
END;

CREATE TRIGGER event_history_delete
AFTER DELETE ON Event
BEGIN
    INSERT INTO EventHistory (RecordId, PersonId, UserId, Operation, NewData)
    SELECT OLD.Id, OLD.PersonId, OLD.UserId, 'INSERT',
        json_object(
            'Id', OLD.Id, 'PersonId', OLD.PersonId, 'UserId', OLD.UserId,
            'Type', OLD.Type, 'Description', OLD.Description, 'Start', OLD.Start,
            'Stop', OLD.Stop, 'Valid', OLD.Valid, 'NotificationSent', OLD.NotificationSent,
            'AddressId', OLD.AddressId, 'Tag', OLD.Tag, 'Created', OLD.Created,
            'NotificationTime', OLD.NotificationTime, 'Source', OLD.Source, 'SourceId', OLD.SourceId
        )
    WHERE NOT EXISTS (SELECT 1 FROM EventHistory WHERE RecordId = OLD.Id);

    INSERT INTO EventHistory (RecordId, PersonId, UserId, Operation, NewData)
    VALUES (OLD.Id, OLD.PersonId, OLD.UserId, 'DELETE', NULL);
END;
