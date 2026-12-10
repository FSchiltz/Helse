CREATE TABLE Person (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Name TEXT NULL,
    Surname TEXT NULL,
    Identifier TEXT NULL UNIQUE,
    Birth TEXT NULL,
    ProfilePicture BLOB NULL,
    Created TEXT NOT NULL
);

CREATE TABLE "User" (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    PersonId INTEGER NOT NULL REFERENCES Person(Id),
    Identifier TEXT NOT NULL UNIQUE,
    Password TEXT NOT NULL,
    Type INTEGER NOT NULL,
    Email TEXT NULL,
    Phone TEXT NULL,
    Created TEXT NOT NULL
);

CREATE TABLE "Right" (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    PersonId INTEGER NULL REFERENCES Person(Id),
    UserId INTEGER NOT NULL REFERENCES "User"(Id),
    Start TEXT NOT NULL,
    Stop TEXT NULL,
    Type INTEGER NOT NULL,
    Created TEXT NOT NULL
);

CREATE INDEX right_userid_type ON "Right"(UserId, Type);

CREATE TABLE Address (
    Id INTEGER PRIMARY KEY,
    PersonId INTEGER NOT NULL REFERENCES Person(Id),
    Street TEXT NULL,
    Number TEXT NULL,
    Postal TEXT NULL,
    Country TEXT NULL
);

CREATE TABLE PersonSettings (
    Id INTEGER NOT NULL,
    Name TEXT NOT NULL,
    Blob TEXT NOT NULL,
    PRIMARY KEY (Id, Name)
);

CREATE TABLE Sessions (
    UserId INTEGER NOT NULL REFERENCES "User"(Id) ON DELETE CASCADE,
    SessionId TEXT NOT NULL,
    Ip TEXT NULL,
    Location TEXT NULL,
    UserAgent TEXT NULL,
    Start TEXT NOT NULL,
    Stop TEXT NOT NULL,
    PRIMARY KEY (UserId, SessionId)
);

CREATE TABLE OauthUser (
    UserId INTEGER NOT NULL REFERENCES "User"(Id),
    OauthSub TEXT NOT NULL,
    Provider TEXT NOT NULL,
    PRIMARY KEY (OauthSub, Provider)
);

CREATE TABLE Settings (
    Name TEXT PRIMARY KEY NOT NULL,
    Blob TEXT NOT NULL
);

CREATE TABLE Units (
    Id INTEGER PRIMARY KEY,
    Code TEXT NOT NULL,
    Description TEXT NULL,
    Type INTEGER NOT NULL,
    BaseUnit INTEGER NULL REFERENCES Units(Id),
    ConversionFactor REAL NULL,
    Formula TEXT NULL
);

CREATE TABLE MetricGroup (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Name TEXT NOT NULL,
    Description TEXT NOT NULL,
    ShowTitle INTEGER NOT NULL DEFAULT 0,
    ShowOnDashboard INTEGER NOT NULL DEFAULT 0
);

CREATE TABLE MetricType (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Description TEXT NULL,
    Name TEXT NOT NULL,
    Unit INTEGER NOT NULL DEFAULT 0 REFERENCES Units(Id),
    Type INTEGER NOT NULL,
    SummaryType INTEGER NOT NULL,
    UserEditable INTEGER NOT NULL DEFAULT 1,
    Visible INTEGER NOT NULL DEFAULT 1,
    GroupId INTEGER NOT NULL DEFAULT 1 REFERENCES MetricGroup(Id),
    ShowOnDashboard INTEGER NOT NULL DEFAULT 1,
    ValueCount INTEGER NULL,
    TimeDifference TEXT NULL
);

CREATE TABLE EventType (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Description TEXT NULL,
    Name TEXT NOT NULL,
    StandAlone INTEGER NOT NULL,
    UserEditable INTEGER NOT NULL DEFAULT 1,
    Visible INTEGER NOT NULL DEFAULT 1,
    TimeDifference TEXT NULL,
    GroupId INTEGER NOT NULL DEFAULT 1 REFERENCES MetricGroup(Id)
);

CREATE TABLE Event (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    PersonId INTEGER NOT NULL REFERENCES Person(Id),
    UserId INTEGER NOT NULL REFERENCES "User"(Id),
    Type INTEGER NOT NULL REFERENCES EventType(Id),
    Description TEXT NULL,
    Start TEXT NOT NULL,
    Stop TEXT NOT NULL,
    Valid INTEGER NOT NULL DEFAULT 0,
    NotificationSent INTEGER NOT NULL DEFAULT 0,
    AddressId INTEGER NULL REFERENCES Address(Id),
    Tag TEXT NULL,
    Created TEXT NOT NULL,
    NotificationTime TEXT NULL,
    Source INTEGER NOT NULL DEFAULT 0,
    SourceId TEXT NOT NULL DEFAULT ''
);

CREATE TABLE Metric (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    PersonId INTEGER NOT NULL REFERENCES Person(Id),
    UserId INTEGER NOT NULL REFERENCES "User"(Id),
    Date TEXT NOT NULL,
    Value TEXT NOT NULL,
    Tag TEXT NULL,
    Type INTEGER NOT NULL REFERENCES MetricType(Id),
    Source INTEGER NOT NULL DEFAULT 0,
    Created TEXT NOT NULL,
    SourceId TEXT NOT NULL DEFAULT '',
    Unit INTEGER NULL REFERENCES Units(Id)
);

CREATE TABLE Files (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Created TEXT NOT NULL,
    Data BLOB NOT NULL,
    DataType TEXT NOT NULL,
    Type INTEGER NOT NULL,
    PersonId INTEGER NOT NULL REFERENCES Person(Id),
    Start TEXT NOT NULL,
    Stop TEXT NULL,
    Name TEXT NOT NULL,
    Description TEXT NOT NULL,
    Valid INTEGER NOT NULL DEFAULT 0
);

CREATE TABLE MetricFiles (
    FileId INTEGER NOT NULL REFERENCES Files(Id),
    MetricId INTEGER NOT NULL REFERENCES Metric(Id),
    Created TEXT NOT NULL,
    PRIMARY KEY (FileId, MetricId)
);

CREATE TABLE EventFiles (
    FileId INTEGER NOT NULL REFERENCES Files(Id),
    EventId INTEGER NOT NULL REFERENCES Event(Id),
    Created TEXT NOT NULL,
    PRIMARY KEY (FileId, EventId)
);

CREATE INDEX event_personid_type_start_idx ON Event(PersonId, Type, Start, Stop);
CREATE INDEX event_notification_time_pending_idx ON Event(NotificationTime)
    WHERE NotificationTime IS NOT NULL AND NotificationSent = 0;
CREATE INDEX metric_personid_type_date_idx ON Metric(PersonId, Type, Date);
CREATE INDEX metric_source_id_type_idx ON Metric(PersonId, Source, SourceId, Type);
CREATE INDEX event_source_id_type_idx ON Event(PersonId, Source, SourceId, Type);

INSERT INTO Units (Id, Code, Description, Type, BaseUnit, ConversionFactor) VALUES
    (0, '', 'None', 0, NULL, NULL),
    (1, 'm', 'Meter', 1, NULL, NULL),
    (2, 'cm', 'Centimeter', 1, 1, 0.01),
    (3, 'mm', 'Millimeter', 1, 1, 0.001),
    (4, 'km', 'Kilometer', 1, 1, 1000),
    (5, 'g', 'Gram', 2, NULL, NULL),
    (6, 'kg', 'Kilogram', 2, 5, 1000),
    (7, 'mg', 'Milligram', 2, 5, 0.001),
    (8, 'bpm', 'BPM', 3, NULL, NULL),
    (9, 'C', 'Celsius', 4, NULL, NULL),
    (10, 'kcal', 'Calories', 5, NULL, NULL),
    (11, '%', 'Percent', 6, NULL, NULL);

INSERT INTO MetricGroup (Id, Name, Description, ShowTitle, ShowOnDashboard) VALUES
    (1, 'Other', '', 0, 0),
    (2, 'Measure', '', 0, 1),
    (3, 'Women Health', '', 1, 0),
    (4, 'Activity', '', 1, 1),
    (5, 'Treatments', '', 1, 1),
    (6, 'Sleep', '', 1, 1);

INSERT INTO MetricType
    (Id, Description, Name, Unit, Type, SummaryType, UserEditable, Visible, GroupId, ShowOnDashboard, ValueCount)
VALUES
    (1, NULL, 'Heart', 8, 1, 0, 0, 1, 2, 1, NULL),
    (2, NULL, 'Oxygen', 11, 1, 0, 0, 1, 2, 1, NULL),
    (3, NULL, 'Weight', 6, 1, 0, 0, 1, 2, 1, NULL),
    (4, NULL, 'Height', 2, 1, 0, 0, 1, 2, 1, NULL),
    (5, NULL, 'Temperature', 9, 1, 0, 0, 1, 2, 1, NULL),
    (6, NULL, 'Steps', 0, 1, 1, 0, 1, 4, 1, NULL),
    (7, NULL, 'Calories', 10, 1, 1, 0, 1, 4, 1, NULL),
    (8, NULL, 'Distance', 1, 1, 1, 0, 1, 4, 1, NULL),
    (9, NULL, 'Menstruation', 0, 0, 0, 0, 1, 3, 1, NULL),
    (10, NULL, 'Pain', 0, 0, 0, 0, 1, 3, 1, NULL),
    (11, NULL, 'Mood', 0, 0, 0, 0, 1, 3, 1, NULL),
    (12, NULL, 'Medication', 0, 0, 0, 0, 1, 5, 1, NULL),
    (13, NULL, 'Checkups', 0, 0, 0, 0, 1, 5, 1, NULL),
    (14, NULL, 'Sex', 0, 0, 0, 0, 1, 1, 1, NULL),
    (15, NULL, 'Stool', 0, 0, 0, 0, 1, 1, 1, NULL),
    (16, NULL, 'Spotting', 0, 0, 0, 0, 1, 3, 1, NULL),
    (17, NULL, 'Head Diameter', 2, 1, 0, 0, 1, 2, 1, NULL),
    (18, NULL, 'Diapper', 0, 0, 0, 0, 1, 1, 1, NULL),
    (19, NULL, 'Blood pressure', 0, 3, 0, 0, 1, 2, 1, 2);

INSERT INTO EventType
    (Id, Description, Name, StandAlone, UserEditable, Visible, GroupId)
VALUES
    (1, NULL, 'Sleep', 1, 0, 1, 6),
    (2, NULL, 'Care', 1, 0, 1, 5),
    (3, NULL, 'Workout', 1, 0, 1, 4),
    (4, NULL, 'Bath', 1, 0, 1, 1),
    (5, NULL, 'Feeding', 1, 0, 1, 1);
