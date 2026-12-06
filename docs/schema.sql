-- Riverside Leisure booking system: SQLite schema (generated from DatabaseInitialiser.Schema)
CREATE TABLE IF NOT EXISTS Members (
    MemberId        INTEGER PRIMARY KEY AUTOINCREMENT,
    FirstName       TEXT    NOT NULL,
    LastName        TEXT    NOT NULL,
    Email           TEXT    NOT NULL UNIQUE COLLATE NOCASE,
    Phone           TEXT    NOT NULL,
    DateOfBirth     TEXT    NOT NULL,
    MembershipType  TEXT    NOT NULL CHECK (MembershipType IN ('Standard','Premium','Concession')),
    JoinDate        TEXT    NOT NULL,
    IsActive        INTEGER NOT NULL DEFAULT 1
);

CREATE TABLE IF NOT EXISTS Instructors (
    InstructorId    INTEGER PRIMARY KEY AUTOINCREMENT,
    FullName        TEXT    NOT NULL,
    Specialism      TEXT    NOT NULL,
    Email           TEXT    NOT NULL UNIQUE
);

CREATE TABLE IF NOT EXISTS FitnessClasses (
    ClassId         INTEGER PRIMARY KEY AUTOINCREMENT,
    Title           TEXT    NOT NULL,
    InstructorId    INTEGER NOT NULL REFERENCES Instructors(InstructorId),
    Room            TEXT    NOT NULL,
    StartTime       TEXT    NOT NULL,
    DurationMinutes INTEGER NOT NULL CHECK (DurationMinutes > 0),
    Capacity        INTEGER NOT NULL CHECK (Capacity > 0)
);

CREATE TABLE IF NOT EXISTS Bookings (
    BookingId       INTEGER PRIMARY KEY AUTOINCREMENT,
    MemberId        INTEGER NOT NULL REFERENCES Members(MemberId),
    ClassId         INTEGER NOT NULL REFERENCES FitnessClasses(ClassId),
    BookedAt        TEXT    NOT NULL,
    Status          TEXT    NOT NULL CHECK (Status IN ('Confirmed','Cancelled')),
    CancelledAt     TEXT    NULL
);

CREATE INDEX IF NOT EXISTS IX_Bookings_Member ON Bookings(MemberId);
CREATE INDEX IF NOT EXISTS IX_Bookings_Class  ON Bookings(ClassId);
CREATE INDEX IF NOT EXISTS IX_Classes_Start   ON FitnessClasses(StartTime);
