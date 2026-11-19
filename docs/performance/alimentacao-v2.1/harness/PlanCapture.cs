using Microsoft.Data.SqlClient;
using System.Text.Json;

public static class PlanCapture
{
    public static async Task SaveAsync(string connection, string output, List<Measurement> measurements)
    {
        var path = Path.Combine(output, "queries"); Directory.CreateDirectory(path);
        LimparGerados(path);
        var queries = measurements.DistinctBy(m => m.Scenario).SelectMany(m => m.Commands.Select(c => (m.Scenario, Command: c)))
            .DistinctBy(c => (c.Scenario, c.Command.Hash)).ToArray();
        await using var conn = new SqlConnection(connection); await conn.OpenAsync();
        foreach (var (scenario, query) in queries)
        {
            var filename = scenario + "-" + query.Hash;
            await File.WriteAllTextAsync(Path.Combine(path, filename + ".sql"), query.ReplaySql);
            if (!query.ReadOnly) continue; // Nao repetir gravacoes para obter plano real.
            await using var cmd = conn.CreateCommand(); cmd.CommandTimeout = 180;
            cmd.CommandText = "SET STATISTICS XML ON;\n" + query.Sql + "\nSET STATISTICS XML OFF;";
            foreach (var p in query.Parameters) cmd.Parameters.Add(((ICloneable)p).Clone());
            await using var reader = await cmd.ExecuteReaderAsync(); var n = 0;
            do
            {
                while (await reader.ReadAsync())
                    if (reader.FieldCount == 1 && reader.GetValue(0) is string text && text.Contains("<ShowPlanXML"))
                        await File.WriteAllTextAsync(Path.Combine(path, filename + $"-{++n}.actual.sqlplan"), text);
            } while (await reader.NextResultAsync());
        }
        await using (var flush = conn.CreateCommand()) { flush.CommandText = "EXEC sys.sp_query_store_flush_db;"; await flush.ExecuteNonQueryAsync(); }
        var plans = Path.Combine(output, "compiled-query-store"); Directory.CreateDirectory(plans);
        LimparGerados(plans);
        await using var store = conn.CreateCommand();
        store.CommandText = "SELECT p.plan_id,p.query_plan,qt.query_sql_text FROM sys.query_store_plan p JOIN sys.query_store_query q ON q.query_id=p.query_id JOIN sys.query_store_query_text qt ON qt.query_text_id=q.query_text_id WHERE qt.query_sql_text NOT LIKE '%sys.query_store%'";
        await using var data = await store.ExecuteReaderAsync();
        while (await data.ReadAsync())
        {
            var id = data.GetInt64(0); await File.WriteAllTextAsync(Path.Combine(plans, id + ".compiled.sqlplan"), data.GetString(1));
            await File.WriteAllTextAsync(Path.Combine(plans, id + ".sql"), data.GetString(2));
        }
    }

    private static void LimparGerados(string directory)
    {
        var root = Path.GetFullPath(directory) + Path.DirectorySeparatorChar;
        foreach (var file in Directory.EnumerateFiles(directory))
            if (Path.GetFullPath(file).StartsWith(root, StringComparison.OrdinalIgnoreCase)
                && Path.GetExtension(file) is ".sql" or ".sqlplan") File.Delete(file);
    }
}
