using System.Text.RegularExpressions;
using Xunit;

namespace TechieBlog.Tests.Ops;

/// <summary>
/// Build gate for the owner rule of 2026-11-30: no test script, seed, helper or test setting names the
/// owner's database, and every database command in the browser tests goes through the throwaway-database
/// guard.
/// </summary>
/// <remarks>
/// <para><b>Purpose:</b> the verify specs and the seed scripts used to run <c>psql</c> against the
/// owner's database by name. They now take the name of a throwaway <c>tbtest_</c> database from
/// <c>TB_SMOKE_DB</c> through one of three guards (<c>tests/verify/_testdb.ts</c>,
/// <c>tests/verify/seed/_testdb.mjs</c>, <c>tests/verify/seed/_testdb.sh</c>), each of which refuses the
/// owner's name. This test keeps it that way: a file that names the owner's database, or a
/// <c>psql -d</c> that does not take its name from a guard, fails the build.</para>
/// <para><b>Code Flow:</b> walk <c>tests/</c> (skipping build output, <c>node_modules</c> and the
/// git-ignored <c>tests/.artifacts</c> run folder) plus <c>playwright.config.ts</c> → match every line
/// against the banned patterns → fail naming file and line. A second test checks the three guards carry
/// the same two rules; a third proves each pattern matches a hand-written violation, so a pattern that
/// can never match cannot read as a clean tree.</para>
/// <para><b>Dependencies:</b> xUnit and the repository layout; skipped when the root is not found.</para>
/// </remarks>
public class TestDatabaseIsolationTests
{
    /// <summary>The owner's database name, assembled so this file does not name it in one piece.</summary>
    private static readonly string OwnerName = "Techie" + "Blog";

    /// <summary>A connection-string or settings value naming the owner's database.</summary>
    private static readonly Regex NamedInSettings = new(
        @"(Database|dbname)\s*=\s*""?" + OwnerName + @"\b|\bdb\s*:\s*['""]" + OwnerName + @"['""]",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    /// <summary>A <c>psql -d</c> whose database is written literally instead of coming from a guard.</summary>
    private static readonly Regex LiteralPsqlDatabase = new(
        @"psql\b.*?(?<=[\s'""])-d(?:\s+|['""],\s*)['""]?(?<name>[A-Za-z_][A-Za-z0-9_]*)",
        RegexOptions.Compiled);

    /// <summary>The guard rules every one of the three guard files must carry, character for character.</summary>
    private static readonly string[] GuardRules = { "^techieblog$", "^tbtest_[a-z0-9_]{1,56}$" };

    private static readonly string[] GuardFiles =
    {
        "tests/verify/_testdb.ts",
        "tests/verify/seed/_testdb.mjs",
        "tests/verify/seed/_testdb.sh",
    };

    private static readonly string[] ScannedExtensions =
        { ".ts", ".mjs", ".js", ".sh", ".ps1", ".json", ".cs", ".runsettings", ".config", ".yaml", ".yml" };

    /// <summary>
    /// No file under <c>tests/</c> names the owner's database or runs <c>psql</c> on a literal database.
    /// </summary>
    /// <remarks>
    /// Scenario: every scanned line is free of a settings value naming the owner's database, and every
    /// <c>psql … -d</c> takes the database from <c>testDbName()</c> or the shell guard's variable.
    /// </remarks>
    [Fact(DisplayName = "No test file names the owner's database")]
    public void NoTestFileNamesTheOwnerDatabase()
    {
        var root = RepositoryLocator.FindRoot();
        Assert.SkipWhen(root == null, "repository root not found next to the test assembly");

        var offenders = new List<string>();
        foreach (var file in ScannedFiles(root!))
        {
            var lines = File.ReadAllLines(file);
            for (var index = 0; index < lines.Length; index++)
            {
                if (IsViolation(lines[index]))
                    offenders.Add($"{Path.GetRelativePath(root!, file)}:{index + 1}: {lines[index].Trim()}");
            }
        }

        Assert.True(offenders.Count == 0,
            "These lines reach the owner's database (use testDbName() / test_psql from the _testdb guards):"
            + Environment.NewLine + string.Join(Environment.NewLine, offenders));
    }

    /// <summary>
    /// The three guards refuse the owner's name and accept only throwaway names, with the same rules.
    /// </summary>
    /// <remarks>
    /// Scenario: each guard file exists and contains both rule strings exactly.
    /// </remarks>
    [Fact(DisplayName = "The three test-database guards carry the same refusal")]
    public void GuardsCarryTheSameRules()
    {
        var root = RepositoryLocator.FindRoot();
        Assert.SkipWhen(root == null, "repository root not found next to the test assembly");

        foreach (var relative in GuardFiles)
        {
            var path = Path.Combine(root!, relative);
            Assert.True(File.Exists(path), $"{relative} is missing");
            var text = File.ReadAllText(path);
            foreach (var rule in GuardRules)
                Assert.True(text.Contains(rule, StringComparison.Ordinal), $"{relative} lacks the rule {rule}");
        }
    }

    /// <summary>
    /// Each pattern matches a hand-written violation and passes the guarded forms.
    /// </summary>
    /// <remarks>
    /// Scenario: literal psql calls and settings values naming the owner's database are caught; the
    /// guarded forms used across tests/verify are not.
    /// </remarks>
    [Fact(DisplayName = "The owner-database scan matches synthetic violations")]
    public void ScanMatchesPositiveControls()
    {
        Assert.True(IsViolation("docker exec WinPostgre psql -U PgVectorAdmin -d " + OwnerName + " -tAc \"x\""));
        Assert.True(IsViolation("['exec', 'WinPostgre', 'psql', '-U', 'PgVectorAdmin', '-d', '" + OwnerName + "', '-tAc', sql]"));
        Assert.True(IsViolation("Host=localhost;Port=5550;Database=" + OwnerName.ToLowerInvariant() + ";Username=x"));
        Assert.True(IsViolation("export const LOCAL_DB = { host: 'localhost', db: '" + OwnerName + "' };"));

        Assert.False(IsViolation("['exec', 'WinPostgre', 'psql', '-U', 'PgVectorAdmin', '-d', testDbName(), '-tAc', sql]"));
        Assert.False(IsViolation("`docker exec WinPostgre psql -U PgVectorAdmin -d ${testDbName()} -tA -c \"x\"`"));
        Assert.False(IsViolation("docker exec WinPostgre psql -U PgVectorAdmin -d \"$name\" -tA -c \"$1\""));
        Assert.False(IsViolation("SiteTitle = \"" + OwnerName + "\","));
        Assert.False(IsViolation("const t = psql(\"select title from blogpost where slug='fxa-draft'\");"));
        Assert.False(IsViolation(" * Read-only: psql SELECT, file reads, a script `--dry-run`."));
    }

    private static bool IsViolation(string line)
    {
        if (NamedInSettings.IsMatch(line))
            return true;

        var psql = LiteralPsqlDatabase.Match(line);
        return psql.Success && psql.Groups["name"].Value != "testDbName";
    }

    private static IEnumerable<string> ScannedFiles(string root)
    {
        var config = Path.Combine(root, "playwright.config.ts");
        if (File.Exists(config))
            yield return config;

        foreach (var file in Directory.EnumerateFiles(Path.Combine(root, "tests"), "*", SearchOption.AllDirectories))
        {
            var parts = Path.GetRelativePath(root, file).Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            if (parts.Any(p => p is "bin" or "obj" or "node_modules" or ".artifacts"))
                continue;
            if (Path.GetFileName(file) == "TestDatabaseIsolationTests.cs")
                continue;
            if (ScannedExtensions.Contains(Path.GetExtension(file), StringComparer.OrdinalIgnoreCase))
                yield return file;
        }
    }
}
