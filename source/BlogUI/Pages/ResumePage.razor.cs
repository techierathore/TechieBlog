using BlogModels;
using BlogModels.Interfaces;
using BlogModels.Models;
using Microsoft.AspNetCore.Components;

namespace BlogUI.Pages;

/// <summary>
/// Code-behind for ResumePage.razor.
/// Handles loading the site owner's data for the public resume display.
/// </summary>
public partial class ResumePage
{
    /// <summary>
    /// Repository for accessing user data.
    /// </summary>
    [Inject]
    public IBlogUserRepo UserRepo { get; set; } = default!;

    /// <summary>
    /// Site settings cache; supplies the fallback booking link.
    /// </summary>
    [Inject]
    public ISiteSettingsService SiteSettingsService { get; set; } = default!;

    /// <summary>
    /// The resolved booking link (owner profile value, else Site Settings value); null hides the button.
    /// </summary>
    private string? bookingUrl;

    /// <summary>
    /// The site owner's user data.
    /// </summary>
    private AppUser? siteOwner;

    /// <summary>
    /// Indicates whether data is currently being loaded.
    /// </summary>
    private bool isLoading = true;

    /// <summary>
    /// Loads the site owner data on component initialization.
    /// </summary>
    protected override async Task OnInitializedAsync()
    {
        await LoadSiteOwner();
    }

    /// <summary>
    /// Loads the site owner from the database.
    /// </summary>
    private async Task LoadSiteOwner()
    {
        isLoading = true;

        try
        {
            // Get the user where IsSiteOwner = true
            siteOwner = await UserRepo.GetSiteOwnerAsync();
            var settings = await SiteSettingsService.GetSettingsAsync();
            bookingUrl = BookingLink.Resolve(siteOwner?.BookingUrl, settings.BookingUrl);
        }
        catch
        {
            siteOwner = null;
            bookingUrl = null;
        }

        isLoading = false;
        StateHasChanged();
    }
}
