using Npgsql;
using NpgsqlTypes;

namespace HCMUE.DRL.DAL.Database;

/// <summary>
/// Typed Npgsql parameter helpers preventing PostgreSQL 42P18 errors on nullable DBNull parameters
/// and DateTimeKind.Utc mismatch errors on timestamp without time zone columns.
/// </summary>
internal static class DbParam
{
    public static void AddVarchar(this NpgsqlCommand cmd, string name, string? value)
    {
        var p = new NpgsqlParameter(name, NpgsqlDbType.Varchar)
        {
            Value = value is null ? DBNull.Value : value
        };
        cmd.Parameters.Add(p);
    }

    public static void AddText(this NpgsqlCommand cmd, string name, string? value)
    {
        var p = new NpgsqlParameter(name, NpgsqlDbType.Text)
        {
            Value = value is null ? DBNull.Value : value
        };
        cmd.Parameters.Add(p);
    }

    public static void AddBytea(this NpgsqlCommand cmd, string name, byte[]? value)
    {
        var p = new NpgsqlParameter(name, NpgsqlDbType.Bytea)
        {
            Value = value is null ? DBNull.Value : value
        };
        cmd.Parameters.Add(p);
    }

    public static void AddDouble(this NpgsqlCommand cmd, string name, double? value)
    {
        var p = new NpgsqlParameter(name, NpgsqlDbType.Double)
        {
            Value = value.HasValue ? value.Value : DBNull.Value
        };
        cmd.Parameters.Add(p);
    }

    public static void AddInt(this NpgsqlCommand cmd, string name, int? value)
    {
        var p = new NpgsqlParameter(name, NpgsqlDbType.Integer)
        {
            Value = value.HasValue ? value.Value : DBNull.Value
        };
        cmd.Parameters.Add(p);
    }

    public static void AddSmallInt(this NpgsqlCommand cmd, string name, short value)
    {
        cmd.Parameters.Add(new NpgsqlParameter(name, NpgsqlDbType.Smallint) { Value = value });
    }

    public static void AddTimestamp(this NpgsqlCommand cmd, string name, DateTime? value)
    {
        var p = new NpgsqlParameter(name, NpgsqlDbType.Timestamp)
        {
            Value = value.HasValue ? DateTime.SpecifyKind(value.Value, DateTimeKind.Unspecified) : DBNull.Value
        };
        cmd.Parameters.Add(p);
    }
}
