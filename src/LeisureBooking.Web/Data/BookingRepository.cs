using System.Data.Common;
using LeisureBooking.Web.Models;

namespace LeisureBooking.Web.Data
{
    /// <summary>
    /// Data access contract for class bookings.
    /// </summary>
    public interface IBookingRepository
    {
        Booking? GetById(int bookingId);
        IReadOnlyList<Booking> GetForMember(int memberId);
        IReadOnlyList<Booking> GetConfirmedForClass(int classId);
        IReadOnlyList<FitnessClass> GetConfirmedClassesForMember(int memberId);
        bool HasConfirmedBooking(int memberId, int classId);
        int? AddIfSpaceAvailable(int memberId, int classId, DateTime bookedAt);
        void Cancel(int bookingId, DateTime cancelledAt);
        int CountConfirmedSince(DateTime from);
    }

    public class BookingRepository : IBookingRepository
    {
        private const string SelectWithDetails = @"
SELECT b.BookingId, b.MemberId, b.ClassId, b.BookedAt, b.Status, b.CancelledAt,
       m.FirstName || ' ' || m.LastName AS MemberName, c.Title AS ClassTitle, c.StartTime AS ClassStart, c.Room
FROM Bookings b
JOIN Members m ON m.MemberId = b.MemberId
JOIN FitnessClasses c ON c.ClassId = b.ClassId";

        private readonly IDbConnectionFactory _connectionFactory;

        public BookingRepository(IDbConnectionFactory connectionFactory)
        {
            _connectionFactory = connectionFactory;
        }

        public Booking? GetById(int bookingId)
        {
            List<Booking> result = Query(SelectWithDetails + " WHERE b.BookingId = @id;", ("@id", bookingId));
            return result.FirstOrDefault();
        }

        public IReadOnlyList<Booking> GetForMember(int memberId) =>
            Query(SelectWithDetails + " WHERE b.MemberId = @id ORDER BY c.StartTime DESC;", ("@id", memberId));

        public IReadOnlyList<Booking> GetConfirmedForClass(int classId) =>
            Query(SelectWithDetails + " WHERE b.ClassId = @id AND b.Status = 'Confirmed' ORDER BY m.LastName;", ("@id", classId));

        public IReadOnlyList<FitnessClass> GetConfirmedClassesForMember(int memberId)
        {
            using DbConnection connection = _connectionFactory.CreateOpenConnection();
            using DbCommand command = connection.CreateCommand();
            command.CommandText = @"SELECT c.ClassId, c.Title, c.StartTime, c.DurationMinutes
                                    FROM Bookings b JOIN FitnessClasses c ON c.ClassId = b.ClassId
                                    WHERE b.MemberId = @id AND b.Status = 'Confirmed';";
            command.AddParameter("@id", memberId);

            var classes = new List<FitnessClass>();
            using DbDataReader reader = command.ExecuteReader();
            while (reader.Read())
            {
                classes.Add(new FitnessClass
                {
                    ClassId = reader.GetIntValue("ClassId"),
                    Title = reader.GetStringValue("Title"),
                    StartTime = reader.GetDateValue("StartTime"),
                    DurationMinutes = reader.GetIntValue("DurationMinutes")
                });
            }
            return classes;
        }

        public bool HasConfirmedBooking(int memberId, int classId)
        {
            using DbConnection connection = _connectionFactory.CreateOpenConnection();
            using DbCommand command = connection.CreateCommand();
            command.CommandText = "SELECT COUNT(*) FROM Bookings WHERE MemberId = @member AND ClassId = @class AND Status = 'Confirmed';";
            command.AddParameter("@member", memberId);
            command.AddParameter("@class", classId);
            return Convert.ToInt64(command.ExecuteScalar()) > 0;
        }

        /// <summary>
        /// Inserts the booking only if the class still has a free space. The capacity
        /// check and insert run as one SQL statement, so two receptionists booking the
        /// last space at the same moment cannot overbook the class.
        /// </summary>
        public int? AddIfSpaceAvailable(int memberId, int classId, DateTime bookedAt)
        {
            using DbConnection connection = _connectionFactory.CreateOpenConnection();
            using DbCommand command = connection.CreateCommand();
            command.CommandText = @"
INSERT INTO Bookings (MemberId, ClassId, BookedAt, Status)
SELECT @member, @class, @bookedAt, 'Confirmed'
WHERE (SELECT COUNT(*) FROM Bookings WHERE ClassId = @class AND Status = 'Confirmed')
      < (SELECT Capacity FROM FitnessClasses WHERE ClassId = @class);";
            command.AddParameter("@member", memberId);
            command.AddParameter("@class", classId);
            command.AddParameter("@bookedAt", bookedAt.ToDbDateTime());

            if (command.ExecuteNonQuery() == 0)
            {
                return null;
            }

            using DbCommand idCommand = connection.CreateCommand();
            idCommand.CommandText = "SELECT last_insert_rowid();";
            return Convert.ToInt32(idCommand.ExecuteScalar());
        }

        public void Cancel(int bookingId, DateTime cancelledAt)
        {
            using DbConnection connection = _connectionFactory.CreateOpenConnection();
            using DbCommand command = connection.CreateCommand();
            command.CommandText = "UPDATE Bookings SET Status = 'Cancelled', CancelledAt = @at WHERE BookingId = @id;";
            command.AddParameter("@at", cancelledAt.ToDbDateTime());
            command.AddParameter("@id", bookingId);
            command.ExecuteNonQuery();
        }

        public int CountConfirmedSince(DateTime from)
        {
            using DbConnection connection = _connectionFactory.CreateOpenConnection();
            using DbCommand command = connection.CreateCommand();
            command.CommandText = @"SELECT COUNT(*) FROM Bookings b JOIN FitnessClasses c ON c.ClassId = b.ClassId
                                    WHERE b.Status = 'Confirmed' AND c.StartTime >= @from;";
            command.AddParameter("@from", from.ToDbDateTime());
            return Convert.ToInt32(command.ExecuteScalar());
        }

        private List<Booking> Query(string sql, (string Name, object Value) parameter)
        {
            using DbConnection connection = _connectionFactory.CreateOpenConnection();
            using DbCommand command = connection.CreateCommand();
            command.CommandText = sql;
            command.AddParameter(parameter.Name, parameter.Value);

            var bookings = new List<Booking>();
            using DbDataReader reader = command.ExecuteReader();
            while (reader.Read())
            {
                bookings.Add(new Booking
                {
                    BookingId = reader.GetIntValue("BookingId"),
                    MemberId = reader.GetIntValue("MemberId"),
                    ClassId = reader.GetIntValue("ClassId"),
                    BookedAt = reader.GetDateValue("BookedAt"),
                    Status = Enum.Parse<BookingStatus>(reader.GetStringValue("Status")),
                    CancelledAt = reader.GetNullableDateValue("CancelledAt"),
                    MemberName = reader.GetStringValue("MemberName"),
                    ClassTitle = reader.GetStringValue("ClassTitle"),
                    ClassStart = reader.GetDateValue("ClassStart"),
                    Room = reader.GetStringValue("Room")
                });
            }
            return bookings;
        }
    }
}
