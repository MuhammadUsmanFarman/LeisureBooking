using System.Data.Common;

namespace LeisureBooking.Web.Data
{
    /// <summary>
    /// Creates the database schema on first run and loads sample data so the
    /// application can be demonstrated immediately. Safe to run on every start-up.
    /// </summary>
    public class DatabaseInitialiser
    {
        public const string Schema = @"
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
CREATE INDEX IF NOT EXISTS IX_Classes_Start   ON FitnessClasses(StartTime);";

        private readonly IDbConnectionFactory _connectionFactory;

        public DatabaseInitialiser(IDbConnectionFactory connectionFactory)
        {
            _connectionFactory = connectionFactory;
        }

        /// <summary>Creates tables and, when the database is empty, inserts sample data.</summary>
        public void Initialise(bool seedSampleData, DateTime today)
        {
            using DbConnection connection = _connectionFactory.CreateOpenConnection();
            Execute(connection, Schema);

            if (seedSampleData && CountRows(connection, "Members") == 0)
            {
                Seed(connection, today.Date);
            }
        }

        private static void Seed(DbConnection connection, DateTime today)
        {
            using DbTransaction transaction = connection.BeginTransaction();

            Execute(connection, @"
INSERT INTO Instructors (FullName, Specialism, Email) VALUES
 ('Sarah Okafor', 'Yoga and Pilates', 'sarah.okafor@riversideleisure.co.uk'),
 ('James Patel',  'HIIT and Spin',    'james.patel@riversideleisure.co.uk'),
 ('Emma Clarke',  'Aqua Fitness',     'emma.clarke@riversideleisure.co.uk');", transaction);

            string[] members =
            {
                "('Aisha','Khan','aisha.khan@example.com','07700 900101','1994-03-12','Premium','2025-09-01',1)",
                "('Tom','Hughes','tom.hughes@example.com','07700 900102','1988-11-02','Standard','2025-10-15',1)",
                "('Priya','Sharma','priya.sharma@example.com','07700 900103','2001-06-23','Concession','2026-01-10',1)",
                "('Daniel','Evans','daniel.evans@example.com','07700 900104','1979-01-30','Standard','2024-05-20',1)",
                "('Grace','Lee','grace.lee@example.com','07700 900105','1996-08-08','Premium','2026-03-03',1)",
                "('Oliver','Brown','oliver.brown@example.com','07700 900106','1985-12-19','Standard','2023-02-11',0)"
            };
            Execute(connection,
                "INSERT INTO Members (FirstName, LastName, Email, Phone, DateOfBirth, MembershipType, JoinDate, IsActive) VALUES "
                + string.Join(",", members) + ";", transaction);

            // Classes are generated relative to today so the timetable always has future sessions.
            var classes = new (string Title, int Instructor, string Room, int DayOffset, int Hour, int Minutes, int Capacity)[]
            {
                ("Morning Yoga",      1, "Studio 1",   1,  7, 60, 15),
                ("HIIT Blast",        2, "Main Hall",  1, 18, 45, 20),
                ("Spin Express",      2, "Spin Room",  2, 12, 30,  3),
                ("Aqua Aerobics",     3, "Pool",       3, 10, 45, 25),
                ("Pilates Core",      1, "Studio 1",   4, 19, 60, 12),
                ("Evening Spin",      2, "Spin Room",  6, 18, 45, 16),
                ("Weekend Yoga Flow", 1, "Studio 2",  10,  9, 75, 18),
                ("Family Swim Fit",   3, "Pool",      12, 11, 60, 30)
            };

            foreach (var c in classes)
            {
                using DbCommand command = connection.CreateCommand();
                command.Transaction = transaction;
                command.CommandText = @"INSERT INTO FitnessClasses (Title, InstructorId, Room, StartTime, DurationMinutes, Capacity)
                                        VALUES (@title, @instructor, @room, @start, @duration, @capacity);";
                command.AddParameter("@title", c.Title);
                command.AddParameter("@instructor", c.Instructor);
                command.AddParameter("@room", c.Room);
                command.AddParameter("@start", today.AddDays(c.DayOffset).AddHours(c.Hour).ToDbDateTime());
                command.AddParameter("@duration", c.Minutes);
                command.AddParameter("@capacity", c.Capacity);
                command.ExecuteNonQuery();
            }

            // Sample bookings: Spin Express (capacity 3) is filled to show the "class full" rule.
            string bookedAt = today.AddDays(-1).AddHours(9).ToDbDateTime();
            Execute(connection, $@"
INSERT INTO Bookings (MemberId, ClassId, BookedAt, Status) VALUES
 (1, 1, '{bookedAt}', 'Confirmed'),
 (2, 1, '{bookedAt}', 'Confirmed'),
 (1, 3, '{bookedAt}', 'Confirmed'),
 (2, 3, '{bookedAt}', 'Confirmed'),
 (4, 3, '{bookedAt}', 'Confirmed'),
 (3, 4, '{bookedAt}', 'Confirmed'),
 (5, 2, '{bookedAt}', 'Confirmed');", transaction);

            transaction.Commit();
        }

        private static void Execute(DbConnection connection, string sql, DbTransaction? transaction = null)
        {
            using DbCommand command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = sql;
            command.ExecuteNonQuery();
        }

        private static long CountRows(DbConnection connection, string table)
        {
            using DbCommand command = connection.CreateCommand();
            command.CommandText = $"SELECT COUNT(*) FROM {table};";
            return Convert.ToInt64(command.ExecuteScalar());
        }
    }
}
