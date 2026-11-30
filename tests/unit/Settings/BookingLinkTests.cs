using BlogEngine.Common;
using BlogModels;
using BlogModels.Models;
using TechieBlog.Tests.DataAccess;

namespace TechieBlog.Tests.Settings;

/// <summary>
/// REQ-FN-064 (BRD-118 / BRD-119): the booking link is stored with the profile and the site
/// settings, and the public value is the owner's link first, the site value second.
/// </summary>
/// <remarks>
/// <para><b>Purpose:</b> Pins the mapper round trip for <c>Social.BookingUrl</c>, the
/// <see cref="BookingLink.Resolve"/> precedence, and the text of migration 034 (the column, the
/// setting seed and every stored function that carries <c>LinkedInUrl</c> now also carrying
/// <c>BookingUrl</c>).</para>
/// <para><b>Dependencies:</b> the migration script on disk; no database.</para>
/// </remarks>
public class BookingLinkTests
{
    private const string Link = "https://cal.com/ravirathore";

    /// <summary>A configured link is written under <c>Social.BookingUrl</c> in the Social group.</summary>
    [Fact]
    public void ToRowsEmitsBookingKeyInSocialGroup()
    {
        var rows = SiteSettingsMapper.ToRows(new SiteSettings { BookingUrl = Link });

        var row = rows.Single(candidate => candidate.SettingKey == SiteSettingKeys.BookingUrl);

        Assert.Equal("Social.BookingUrl", row.SettingKey);
        Assert.Equal(Link, row.SettingValue);
        Assert.Equal(SiteSettingKeys.Groups.Social, row.SettingGroup);
        Assert.False(row.IsSecret);
    }

    /// <summary>Write then read returns the same value (screen reopened shows what was saved).</summary>
    [Fact]
    public void MapperRoundTripKeepsBookingLink()
    {
        var rows = SiteSettingsMapper.ToRows(new SiteSettings { BookingUrl = Link });
        var values = rows.ToDictionary(row => row.SettingKey, row => row.SettingValue);

        var reloaded = SiteSettingsMapper.ToSettings(values, DateTime.UtcNow);

        Assert.Equal(Link, reloaded.BookingUrl);
    }

    /// <summary>A blank save stores a blank row and reads back blank.</summary>
    [Fact]
    public void BlankBookingLinkStoresBlankAndReadsBlank()
    {
        var rows = SiteSettingsMapper.ToRows(new SiteSettings { BookingUrl = string.Empty });
        var row = rows.Single(candidate => candidate.SettingKey == SiteSettingKeys.BookingUrl);
        Assert.Equal(string.Empty, row.SettingValue);

        var values = rows.ToDictionary(candidate => candidate.SettingKey, candidate => candidate.SettingValue);
        Assert.Equal(string.Empty, SiteSettingsMapper.ToSettings(values, DateTime.UtcNow).BookingUrl);
    }

    /// <summary>A database without the row (pre-034) projects to blank, not a failure.</summary>
    [Fact]
    public void MissingBookingRowProjectsToBlank()
    {
        var settings = SiteSettingsMapper.ToSettings(new Dictionary<string, string>(), DateTime.UtcNow);

        Assert.Equal(string.Empty, settings.BookingUrl);
    }

    /// <summary>The aggregate's clone carries the booking link.</summary>
    [Fact]
    public void CloneCopiesBookingLink()
    {
        var clone = new SiteSettings { BookingUrl = Link }.Clone();

        Assert.Equal(Link, clone.BookingUrl);
    }

    /// <summary>BRD-119: the owner's profile link wins over the site setting.</summary>
    [Fact]
    public void ResolvePrefersOwnerProfileValue()
    {
        Assert.Equal(Link, BookingLink.Resolve("  " + Link + " ", "https://site.example/book"));
    }

    /// <summary>BRD-119: the site setting is used when the profile's is blank or null.</summary>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ResolveFallsBackToSiteSetting(string? ownerValue)
    {
        Assert.Equal("https://site.example/book", BookingLink.Resolve(ownerValue, " https://site.example/book "));
    }

    /// <summary>Both blank resolves to null so the renderer shows nothing.</summary>
    [Theory]
    [InlineData(null, null)]
    [InlineData("", "")]
    [InlineData("  ", "\t")]
    public void ResolveReturnsNullWhenBothBlank(string? ownerValue, string? siteValue)
    {
        Assert.Null(BookingLink.Resolve(ownerValue, siteValue));
    }

    /// <summary>The user model defaults to blank, never null.</summary>
    [Fact]
    public void AppUserBookingUrlDefaultsToBlank()
    {
        Assert.Equal(string.Empty, new AppUser().BookingUrl);
    }

    /// <summary>Migration 034 adds the column and seeds the blank site setting.</summary>
    [Fact]
    public void MigrationAddsColumnAndSeedsSetting()
    {
        var script = ReadMigration();

        Assert.Contains("ALTER TABLE BlogUser ADD COLUMN IF NOT EXISTS BookingUrl VARCHAR(255)", script);
        Assert.Contains("('Social.BookingUrl', '', 'Social', FALSE)", script);
        Assert.Contains("ON CONFLICT (SettingKey) DO NOTHING", script);
    }

    /// <summary>Every function that takes or returns LinkedInUrl in 034 also carries BookingUrl.</summary>
    [Theory]
    [InlineData("UpdateBlogUser")]
    [InlineData("InsertBlogUser")]
    [InlineData("SelectBlogUserById")]
    public void MigrationFunctionCarriesBookingUrl(string functionName)
    {
        var script = ReadMigration();
        var start = script.IndexOf("CREATE OR REPLACE FUNCTION " + functionName + "(", StringComparison.Ordinal);
        Assert.True(start >= 0, functionName + " is not (re)defined by migration 034.");

        var end = script.IndexOf("$$ LANGUAGE plpgsql;", start, StringComparison.Ordinal);
        var body = script.Substring(start, end - start);

        Assert.Contains("BookingUrl", body, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("DROP FUNCTION IF EXISTS " + functionName + "(", script);
    }

    /// <summary>The effective SelectBlogUserById projection returns BookingUrl.</summary>
    [Fact]
    public void EffectiveProjectionReturnsBookingUrl()
    {
        var columns = StoredFunctionCatalog.ReturnedColumns("SelectBlogUserById");

        Assert.NotNull(columns);
        Assert.Contains(columns!, column => string.Equals(column, "BookingUrl", StringComparison.OrdinalIgnoreCase));
    }

    private static string ReadMigration()
    {
        var folder = StoredFunctionCatalog.ScriptFolder;
        Assert.NotNull(folder);
        return File.ReadAllText(Path.Combine(folder!, "034-BookingLink.sql"));
    }
}
