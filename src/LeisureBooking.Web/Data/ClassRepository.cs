using System.Data.Common;
using LeisureBooking.Web.Models;

namespace LeisureBooking.Web.Data
{
    /// <summary>
    /// Read access to the class timetable. Each query also returns the number of
    /// confirmed bookings so the UI can show spaces left.
    /// </summary>
    public interface IClassRepository
    {
        IReadOnlyList<FitnessClass> GetBetween(DateTime from, DateTime to);
        FitnessClass? GetById(int classId);
    }

    public class ClassRepository : IClassRepository
    {
        private const string SelectWithCounts = @"
SELECT c.ClassId, c.Title, c.InstructorId, i.FullName AS InstructorName, c.Room, c.StartTime,
       c.DurationMinutes, c.Capacity,
       (SELECT COUNT(*) FROM Bookings b WHERE b.ClassId = c.ClassId AND b.Status = 'Confirmed') AS BookedCount
FROM FitnessClasses c
JOIN Instructors i ON i.InstructorId = c.InstructorId";

        private readonly IDbConnectionFactory _connectionFactory;

        public ClassRepository(IDbConnectionFactory connectionFactory)
        {
            _connectionFactory = connectionFactory;
        }

        public IReadOnlyList<FitnessClass> GetBetween(DateTime from, DateTime to)
        {
            using DbConnection connection = _connectionFactory.CreateOpenConnection();
            using DbCommand command = connection.CreateCommand();
            command.CommandText = SelectWithCounts + " WHERE c.StartTime >= @from AND c.StartTime < @to ORDER BY c.StartTime;";
            command.AddParameter("@from", from.ToDbDateTime());
            command.AddParameter("@to", to.ToDbDateTime());

            var classes = new List<FitnessClass>();
            using DbDataReader reader = command.ExecuteReader();
            while (reader.Read())
            {
                classes.Add(Map(reader));
            }
            return classes;
        }

        public FitnessClass? GetById(int classId)
        {
            using DbConnection connection = _connectionFactory.CreateOpenConnection();
            using DbCommand command = connection.CreateCommand();
            command.CommandText = SelectWithCounts + " WHERE c.ClassId = @id;";
            command.AddParameter("@id", classId);

            using DbDataReader reader = command.ExecuteReader();
            return reader.Read() ? Map(reader) : null;
        }

        private static FitnessClass Map(DbDataReader reader) => new()
        {
            ClassId = reader.GetIntValue("ClassId"),
            Title = reader.GetStringValue("Title"),
            InstructorId = reader.GetIntValue("InstructorId"),
            InstructorName = reader.GetStringValue("InstructorName"),
            Room = reader.GetStringValue("Room"),
            StartTime = reader.GetDateValue("StartTime"),
            DurationMinutes = reader.GetIntValue("DurationMinutes"),
            Capacity = reader.GetIntValue("Capacity"),
            BookedCount = reader.GetIntValue("BookedCount")
        };
    }
}
