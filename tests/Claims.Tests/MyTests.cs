namespace Claims.Tests;

public class MyTests
{
    [Theory]
    [InlineData("submitted_at")]
    [InlineData("provider")]
    [InlineData("")]
    public void Search_RejectsUnlistedSortFields(string? sortBy)
    {
        using var db = Db.CreateSeeded();
        var repo = new ClaimsRepository(db);

        Assert.Throws<ArgumentException>("sortBy", () => repo.Search(1, "City Pharmacy", sortBy));
    }

    [Theory]
    [InlineData("ascending")]
    [InlineData("")]
    public void Search_RejectsUnlistedSortDirections(string? sortDir)
    {
        using var db = Db.CreateSeeded();
        var repo = new ClaimsRepository(db);

        Assert.Throws<ArgumentException>("sortDir", () => repo.Search(1, "City Pharmacy", sortDir: sortDir));
    }

    [Theory]
    [InlineData("amount", "asc", 104, 105)]
    [InlineData("amount", "desc", 105, 104)]
    [InlineData("date", "asc", 104, 105)]
    [InlineData("date", "desc", 105, 104)]
    [InlineData("status", "asc", 105, 104)]
    [InlineData("status", "desc", 104, 105)]
    public void Search_OrdersByEachSupportedFieldAndDirection(string sortBy, string sortDir, long first, long second)
    {
        using var db = Db.CreateSeeded();
        var repo = new ClaimsRepository(db);

        Assert.Equal(new[] { first, second }, repo.Search(1, "City Pharmacy", sortBy, sortDir).Select(c => c.Id));
    }

    [Theory]
    [InlineData("AMOUNT", "ASC", 104, 105)]
    [InlineData("Amount", "Desc", 105, 104)]
    [InlineData("Date", "ASC", 104, 105)]
    [InlineData("STATUS", "asc", 105, 104)]
    [InlineData(null, "asc", 104, 105)]
    [InlineData("amount", null, 105, 104)]
    [InlineData(null, null, 105, 104)]
    public void Search_AcceptsAnyCaseAndDefaultsNullSortInputs(string? sortBy, string? sortDir, long first, long second)
    {
        using var db = Db.CreateSeeded();
        var repo = new ClaimsRepository(db);

        Assert.Equal(new[] { first, second }, repo.Search(1, "City Pharmacy", sortBy, sortDir).Select(c => c.Id));
    }

    [Theory]
    [InlineData(1, "dEnTaL", 103L, 101L)]
    [InlineData(2, "dEnTaL", 201L)]
    [InlineData(1, "cLeAn", 101L)]
    [InlineData(1, "sMiLeS", 103L, 101L)]
    [InlineData(1, "o'BRIEN", 102L)]
    [InlineData(1, "100%", 104L)]
    [InlineData(1, "crown")]
    public void Search_MatchesLiteralSubstringsForTheRequestedMember(int memberId, string text, params long[] expectedIds)
    {
        using var db = Db.CreateSeeded();
        var repo = new ClaimsRepository(db);

        Assert.Equal(expectedIds, repo.Search(memberId, text).Select(c => c.Id));
    }

    [Fact]
    public void Search_IgnoresNonAsciiCaseAndTreatsUnderscoreLiterally()
    {
        using var db = Db.CreateSeeded();
        using var cmd = db.CreateCommand();
        cmd.CommandText = "UPDATE claims SET description = @description WHERE id = 104";
        cmd.Parameters.AddWithValue("@description", "D\u00c9P\u00d4T_100");
        cmd.ExecuteNonQuery();
        var repo = new ClaimsRepository(db);

        Assert.Equal(104L, Assert.Single(repo.Search(1, "d\u00e9p\u00f4t_")).Id);
        Assert.Empty(repo.Search(1, "Copay_100"));
    }

    [Fact]
    public void Search_PaginatesTiedResultsWithoutMixingMembers()
    {
        using var db = Db.CreateSeeded();
        using var cmd = db.CreateCommand();
        cmd.CommandText = """
            WITH RECURSIVE ids(id) AS (VALUES (301) UNION ALL SELECT id + 1 FROM ids WHERE id < 321)
            INSERT INTO claims
            SELECT id, 1, 'Clinic', 'Visit', 100, 'paid', '2026-11-01' FROM ids
            """;
        cmd.ExecuteNonQuery();
        var repo = new ClaimsRepository(db);

        Assert.Equal(Enumerable.Range(301, 20).Select(id => (long)id),
            repo.Search(1, null).Select(c => c.Id));
        Assert.Equal(new long[] { 321, 105, 104, 103, 102, 101 },
            repo.Search(1, "", page: 1).Select(c => c.Id));
        Assert.Empty(repo.Search(1, "", page: int.MaxValue));
    }
}
