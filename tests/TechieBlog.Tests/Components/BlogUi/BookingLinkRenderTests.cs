using Bunit;
using BlogModels.Models;
using BlogUI.Components.Resume;
using TrBlazeUI.Components.Card;

namespace TechieBlog.Tests.Components.BlogUi;

/// <summary>
/// bUnit tests for the "Book a call" link (REQ-UI-077) and the TrBlazeUI 2.2.8 card padding rule (REQ-UI-078).
/// </summary>
/// <remarks>
/// <para><b>Purpose:</b> pins that the link appears in the Résumé hero and the contact block only when a
/// resolved booking link is passed, opens in a new tab safely and carries the calendar icon, and that the
/// library's class merger now lets a caller's <c>p-N</c> replace <c>CardContent</c>'s default <c>pt-0</c>
/// (TR-078 fixed upstream in 2.2.8).</para>
/// </remarks>
public class BookingLinkRenderTests : BunitContext
{
    private const string Link = "https://cal.com/yourname";

    private static AppUser Owner() => new() { FirstName = "Ravi", LastName = "Rathore", LinkedInUrl = "https://www.linkedin.com/in/x", Location = "Pune" };

    /// <summary>
    /// Scenario: a booking link is passed, so the hero shows "Book a call" with a calendar icon opening it in a new tab.
    /// </summary>
    [Fact]
    public void HeroShowsBookingLinkWhenSet()
    {
        var cut = Render<ResumeHero>(p => p.Add(c => c.User, Owner()).Add(c => c.BookingUrl, Link));

        var link = cut.Find("[data-testid='social-booking']");
        Assert.Equal(Link, link.GetAttribute("href"));
        Assert.Equal("_blank", link.GetAttribute("target"));
        Assert.Contains("noopener", link.GetAttribute("rel"));
        Assert.Contains("Book a call", link.TextContent);
        Assert.NotEmpty(link.QuerySelectorAll("svg"));
    }

    /// <summary>
    /// Scenario: no booking link is passed, so neither the hero nor the contact block renders the element.
    /// </summary>
    [Fact]
    public void BookingLinkAbsentWhenBlank()
    {
        var hero = Render<ResumeHero>(p => p.Add(c => c.User, Owner()).Add(c => c.BookingUrl, "  "));
        var contact = Render<ResumeContact>(p => p.Add(c => c.User, Owner()));

        Assert.Empty(hero.FindAll("[data-testid='social-booking']"));
        Assert.Empty(contact.FindAll("[data-testid='contact-booking']"));
    }

    /// <summary>
    /// Scenario: the contact block shows "Book a call" even when the owner has no LinkedIn or location of their own.
    /// </summary>
    [Fact]
    public void ContactShowsBookingLinkWhenSet()
    {
        var cut = Render<ResumeContact>(p => p.Add(c => c.User, new AppUser()).Add(c => c.BookingUrl, Link));

        var link = cut.Find("[data-testid='contact-booking']");
        Assert.Equal(Link, link.GetAttribute("href"));
        Assert.Contains("Book a call", link.TextContent);
    }

    /// <summary>
    /// Scenario: TR-078 re-check on 2.2.8 — a <c>CardContent</c> naming <c>p-6</c> no longer keeps the default <c>pt-0</c>.
    /// </summary>
    [Fact]
    public void CardContentOwnPaddingReplacesDefaultTopPadding()
    {
        var cut = Render<CardContent>(p => p.Add(c => c.Class, "p-6").AddChildContent("x"));

        var classes = cut.Find("div").GetAttribute("class")!.Split(' ');
        Assert.Contains("p-6", classes);
        Assert.DoesNotContain("pt-0", classes);
    }
}
