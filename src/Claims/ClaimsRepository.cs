using Microsoft.Data.Sqlite;

namespace Claims;

public class ClaimsRepository
{
    private readonly SqliteConnection _db;

    public ClaimsRepository(SqliteConnection db)
    {
        _db = db;
        _db.CreateFunction<string?, string, bool>("contains_ignore_case",
            (value, text) => value?.Contains(text, StringComparison.OrdinalIgnoreCase) == true,
            isDeterministic: true);
    }

    // Search the claims of one member. Called by the claims page of the member website and by the support tool.
    public IReadOnlyList<Claim> Search(int memberId, string? text, string? sortBy = "date", string? sortDir = "desc", int page = 0)
    {
        // Any casing is accepted and null means the default. Only these fixed strings reach the SQL.
        var column = (sortBy ?? "date").ToLowerInvariant() switch
        {
            "date" => "submitted_at",
            "amount" => "amount",
            "status" => "status",
            _ => throw new ArgumentException("Sort field must be date, amount, or status.", nameof(sortBy))
        };
        var direction = (sortDir ?? "desc").ToLowerInvariant() switch
        {
            "asc" => "ASC",
            "desc" => "DESC",
            _ => throw new ArgumentException("Sort direction must be asc or desc.", nameof(sortDir))
        };

        using var cmd = _db.CreateCommand();
        cmd.CommandText =
            "SELECT id, provider, description, amount, status, submitted_at FROM claims " +
            "WHERE member_id = @member AND (contains_ignore_case(description, @text) OR contains_ignore_case(provider, @text)) " +
            $"ORDER BY {column} {direction}, id ASC LIMIT 20 OFFSET @offset";
        cmd.Parameters.AddWithValue("@member", memberId);
        cmd.Parameters.AddWithValue("@text", text ?? "");
        cmd.Parameters.AddWithValue("@offset", page * 20L);

        var results = new List<Claim>();
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
            results.Add(new Claim(reader.GetInt64(0), reader.GetString(1), reader.GetString(2),
                                  reader.GetDouble(3), reader.GetString(4), reader.GetString(5)));
        return results;
    }
}
