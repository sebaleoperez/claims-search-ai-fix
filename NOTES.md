# MYT-3108 notes

## What the agent proposed

The agent bound member ID, search text, and offset as SQL parameters. Binding was
the right fix for those values, but stripping punctuation from the sort field
still let caller-controlled SQL reach `ORDER BY`. The direction was already
restricted to fixed SQL keywords, but invalid values silently became `DESC`.
Removing apostrophes and using a bare `LIKE` pattern also broke ordinary
substring searches while still letting `%` and `_` act as wildcards.

## What I changed and why

Both sort inputs now map to fixed SQL fragments or throw `ArgumentException`.
They accept any casing, and null means the default (`date`, `desc`), so callers
that relied on this before keep working. Empty strings and unknown values are
rejected.
The query still binds search text and scopes both searchable fields to the
requested member. A SQLite function performs ordinal case-insensitive literal
substring matching, including apostrophes and wildcard characters. Empty or
null text matches all claims for that member. Claim IDs break sort ties so
20-result pages are stable for unchanged data.

## Evidence

The original tests checked a working sort, a full description, and one
injection-shaped search string. They did not check the sort allowlist or
member isolation, and the exact-match assertion contradicted the requirements.
All 30 tests pass with `dotnet test tests/Claims.Tests`. The new tests check both search fields,
member isolation with overlapping results, literal punctuation, case folding,
sort validation and ordering, sort casing and null defaults, and pagination. The unmodified
`dotnet run --project check` passes all sorting and search checks and confirms
that 14 of the 27 new cases fail on the agent's version.

The tests use SQLite, not the production SQL Server. The website and support
tool callers are not in this repository, so the sort values they send were not
checked. Production caller
authorization and the required follow-up security scan are not verified here.
Separately, NuGet reports
[GHSA-2m69-gcr7-jv3q](https://github.com/advisories/GHSA-2m69-gcr7-jv3q)
for the fixture's transitive `SQLitePCLRaw.lib.e_sqlite3` dependency. This is a
pre-existing dependency issue, not a result of the search changes; the advisory
lists no patched version of that package.
