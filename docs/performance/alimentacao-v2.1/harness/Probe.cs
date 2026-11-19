using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore.Diagnostics;
using System.Collections;
using System.Data;
using System.Data.Common;
using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

public sealed class Measurement
{
    public string Version { get; set; } = "";
    public int Foods { get; set; }
    public string Scenario { get; set; } = "";
    public int Concurrency { get; set; }
    public string Cache { get; set; } = "";
    public double ElapsedMs { get; set; }
    public long AllocatedBytesBatch { get; set; }
    public double ProcessCpuMsBatch { get; set; }
    public long ResponseBytes { get; set; }
    public long ReturnedRows { get; set; }
    // Soma UTF-8 dos valores SQL lidos; aproximacao do payload, nao captura TDS.
    public long SqlValueBytes { get; set; }
    public long LogicalReads { get; set; }
    public long PhysicalReads { get; set; }
    public long ReadAheadReads { get; set; }
    public long SqlCpuMs { get; set; }
    public long SqlElapsedMs { get; set; }
    public List<QueryTrace> Commands { get; set; } = [];
    public void AddStatistics(string message)
    {
        if (Environment.GetEnvironmentVariable("BENCH_DEBUG_STATS") == "true") Console.WriteLine(message);
        foreach (Match m in Regex.Matches(message, @"(?<!lob )logical reads (\d+), physical reads (\d+), (?:page server reads \d+, )?read-ahead reads (\d+)", RegexOptions.IgnoreCase))
        { LogicalReads += long.Parse(m.Groups[1].Value); PhysicalReads += long.Parse(m.Groups[2].Value); ReadAheadReads += long.Parse(m.Groups[3].Value); }
        foreach (Match m in Regex.Matches(message, @"lob logical reads (\d+), lob physical reads (\d+), (?:lob page server reads \d+, )?lob read-ahead reads (\d+)", RegexOptions.IgnoreCase))
        { LogicalReads += long.Parse(m.Groups[1].Value); PhysicalReads += long.Parse(m.Groups[2].Value); ReadAheadReads += long.Parse(m.Groups[3].Value); }
        foreach (Match m in Regex.Matches(message, @"CPU time = (\d+) ms,\s*elapsed time = (\d+) ms", RegexOptions.IgnoreCase))
        { SqlCpuMs += long.Parse(m.Groups[1].Value); SqlElapsedMs += long.Parse(m.Groups[2].Value); }
    }
}
public sealed record QueryTrace(string Hash, [property: JsonIgnore] string Sql, [property: JsonIgnore] string ReplaySql, bool ReadOnly,
    [property: JsonIgnore] SqlParameter[] Parameters);
public sealed class Probe(Measurement? measurement) : DbCommandInterceptor
{
    private void Record(DbCommand command)
    {
        if (measurement is null) return;
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(command.CommandText))).ToLowerInvariant()[..16];
        var declarations = string.Join("\n", command.Parameters.Cast<SqlParameter>().Select(p => $"DECLARE {p.ParameterName} {SqlType(p)} = {Literal(p.Value)};"));
        // A busca apenas popula tabelas temporarias da sessao. Nao repete escritas persistidas.
        var persistentSql = Regex.Replace(command.CommandText, @"\bINSERT\s+#(termos|itens|principais)\b", "", RegexOptions.IgnoreCase);
        measurement.Commands.Add(new(hash, command.CommandText, declarations + "\n" + command.CommandText,
            !Regex.IsMatch(persistentSql, @"\b(INSERT|UPDATE|DELETE|MERGE)\b", RegexOptions.IgnoreCase),
            command.Parameters.Cast<SqlParameter>().Select(p => new SqlParameter(p.ParameterName, p.SqlDbType, p.Size)
                { Precision = p.Precision, Scale = p.Scale, Value = p.Value, IsNullable = p.IsNullable }).ToArray()));
    }
    private static string SqlType(SqlParameter p) => p.SqlDbType switch
    {
        SqlDbType.NVarChar => $"nvarchar({(p.Size <= 0 ? "max" : p.Size.ToString())})",
        SqlDbType.VarChar => $"varchar({(p.Size <= 0 ? "max" : p.Size.ToString())})",
        SqlDbType.Decimal => $"decimal({(p.Precision == 0 ? 18 : p.Precision)},{p.Scale})",
        SqlDbType.DateTime2 => "datetime2", SqlDbType.UniqueIdentifier => "uniqueidentifier",
        SqlDbType.VarBinary => "varbinary(max)", _ => p.SqlDbType.ToString().ToLowerInvariant()
    };
    private static string Literal(object? value) => value switch
    {
        null or DBNull => "NULL", byte[] b => "0x" + Convert.ToHexString(b), bool b => b ? "1" : "0",
        string s => "N'" + s.Replace("'", "''") + "'", Guid g => "'" + g + "'",
        DateTime d => "'" + d.ToString("yyyy-MM-ddTHH:mm:ss.fffffff", CultureInfo.InvariantCulture) + "'",
        _ => Convert.ToString(value, CultureInfo.InvariantCulture)!
    };
    public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand cmd, CommandEventData data, InterceptionResult<DbDataReader> result, CancellationToken ct = default)
    { Record(cmd); return ValueTask.FromResult(result); }
    public override ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(DbCommand cmd, CommandEventData data, InterceptionResult<int> result, CancellationToken ct = default)
    { Record(cmd); return ValueTask.FromResult(result); }
    public override ValueTask<DbDataReader> ReaderExecutedAsync(DbCommand cmd, CommandExecutedEventData data, DbDataReader result, CancellationToken ct = default)
        => ValueTask.FromResult<DbDataReader>(measurement is null ? result : new Reader(result, measurement));
    private sealed class Reader(DbDataReader inner, Measurement m) : DbDataReader
    {
        private void Count(bool read)
        {
            if (!read) return; m.ReturnedRows++;
            for (var i = 0; i < inner.FieldCount; i++)
            {
                var v = inner.GetValue(i);
                m.SqlValueBytes += v is DBNull ? 0 : v is byte[] bytes ? bytes.Length : Encoding.UTF8.GetByteCount(Convert.ToString(v, CultureInfo.InvariantCulture) ?? "");
            }
        }
        public override bool Read() { var read = inner.Read(); Count(read); return read; }
        public override async Task<bool> ReadAsync(CancellationToken ct) { var read = await inner.ReadAsync(ct); Count(read); return read; }
        public override bool NextResult() => inner.NextResult();
        public override Task<bool> NextResultAsync(CancellationToken ct) => inner.NextResultAsync(ct);
        public override int FieldCount => inner.FieldCount;
        public override bool HasRows => inner.HasRows;
        public override bool IsClosed => inner.IsClosed;
        public override int RecordsAffected => inner.RecordsAffected;
        public override int Depth => inner.Depth;
        public override object this[int ordinal] => inner[ordinal];
        public override object this[string name] => inner[name];
        public override string GetName(int ordinal) => inner.GetName(ordinal);
        public override string GetDataTypeName(int ordinal) => inner.GetDataTypeName(ordinal);
        public override Type GetFieldType(int ordinal) => inner.GetFieldType(ordinal);
        public override object GetValue(int ordinal) => inner.GetValue(ordinal);
        public override int GetValues(object[] values) => inner.GetValues(values);
        public override int GetOrdinal(string name) => inner.GetOrdinal(name);
        public override bool GetBoolean(int ordinal) => inner.GetBoolean(ordinal);
        public override byte GetByte(int ordinal) => inner.GetByte(ordinal);
        public override long GetBytes(int o, long off, byte[]? buffer, int bo, int length) => inner.GetBytes(o, off, buffer, bo, length);
        public override char GetChar(int ordinal) => inner.GetChar(ordinal);
        public override long GetChars(int o, long off, char[]? buffer, int bo, int length) => inner.GetChars(o, off, buffer, bo, length);
        public override Guid GetGuid(int ordinal) => inner.GetGuid(ordinal);
        public override short GetInt16(int ordinal) => inner.GetInt16(ordinal);
        public override int GetInt32(int ordinal) => inner.GetInt32(ordinal);
        public override long GetInt64(int ordinal) => inner.GetInt64(ordinal);
        public override float GetFloat(int ordinal) => inner.GetFloat(ordinal);
        public override double GetDouble(int ordinal) => inner.GetDouble(ordinal);
        public override string GetString(int ordinal) => inner.GetString(ordinal);
        public override decimal GetDecimal(int ordinal) => inner.GetDecimal(ordinal);
        public override DateTime GetDateTime(int ordinal) => inner.GetDateTime(ordinal);
        public override bool IsDBNull(int ordinal) => inner.IsDBNull(ordinal);
        public override Task<bool> IsDBNullAsync(int ordinal, CancellationToken ct) => inner.IsDBNullAsync(ordinal, ct);
        public override T GetFieldValue<T>(int ordinal) => inner.GetFieldValue<T>(ordinal);
        public override IEnumerator GetEnumerator() => ((IEnumerable)inner).GetEnumerator();
        public override DataTable? GetSchemaTable() => inner.GetSchemaTable();
        private void Drain()
        {
            if (inner.IsClosed) return;
            while (inner.NextResult()) while (inner.Read()) { }
        }
        public override void Close() { Drain(); inner.Close(); }
        protected override void Dispose(bool disposing) { if (disposing) { Drain(); inner.Dispose(); } base.Dispose(disposing); }
        public override async ValueTask DisposeAsync()
        {
            if (!inner.IsClosed) while (await inner.NextResultAsync()) while (await inner.ReadAsync()) { }
            await inner.DisposeAsync();
        }
    }
}
