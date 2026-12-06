using System.Data.Common;
using System.Globalization;

namespace LeisureBooking.Web.Data
{
    /// <summary>
    /// Small helpers shared by the repositories: parameter binding and a single,
    /// sortable date format so date comparisons work correctly in SQL.
    /// </summary>
    public static class DbHelpers
    {
        public const string DateTimeFormat = "yyyy-MM-dd HH:mm:ss";
        public const string DateFormat = "yyyy-MM-dd";

        public static void AddParameter(this DbCommand command, string name, object? value)
        {
            DbParameter parameter = command.CreateParameter();
            parameter.ParameterName = name;
            parameter.Value = value ?? DBNull.Value;
            command.Parameters.Add(parameter);
        }

        public static string ToDbDateTime(this DateTime value) =>
            value.ToString(DateTimeFormat, CultureInfo.InvariantCulture);

        public static string ToDbDate(this DateTime value) =>
            value.ToString(DateFormat, CultureInfo.InvariantCulture);

        public static DateTime ParseDbDate(string value) =>
            DateTime.Parse(value, CultureInfo.InvariantCulture);

        public static int GetIntValue(this DbDataReader reader, string column) =>
            Convert.ToInt32(reader[column], CultureInfo.InvariantCulture);

        public static string GetStringValue(this DbDataReader reader, string column) =>
            Convert.ToString(reader[column], CultureInfo.InvariantCulture) ?? string.Empty;

        public static DateTime GetDateValue(this DbDataReader reader, string column) =>
            ParseDbDate(reader.GetStringValue(column));

        public static DateTime? GetNullableDateValue(this DbDataReader reader, string column) =>
            reader[column] is DBNull ? null : ParseDbDate(reader.GetStringValue(column));
    }
}
