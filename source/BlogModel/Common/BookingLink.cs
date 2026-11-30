namespace BlogModels;

/// <summary>
/// Chooses which appointment-booking link the public site shows.
/// </summary>
/// <remarks>
/// <para><b>Purpose:</b> REQ-FN-064 / BRD-119. The booking link is stored twice - on the site
/// owner's profile and in Site Settings. The owner's own link wins; the Site Settings value is the
/// fallback when the profile's is blank.</para>
///
/// <para><b>Code Flow:</b> pure and stateless: trim the profile value, return it when it has text;
/// otherwise trim the site value and return it when it has text; otherwise <c>null</c>.</para>
///
/// <para><b>Dependencies:</b> None.</para>
///
/// <para><b>Usage:</b> <c>var link = BookingLink.Resolve(owner.BookingUrl, settings.BookingUrl);</c>
/// then render nothing when the result is <c>null</c>. Scheme validation is the renderer's job.</para>
/// </remarks>
public static class BookingLink
{
    /// <summary>
    /// Resolves the booking link to show.
    /// </summary>
    /// <param name="ownerProfileValue">The site owner's profile booking link; may be null or blank.</param>
    /// <param name="siteSettingValue">The Site Settings booking link; may be null or blank.</param>
    /// <returns>The trimmed owner value if it has text, else the trimmed site value if it has
    /// text, else <c>null</c>.</returns>
    public static string? Resolve(string? ownerProfileValue, string? siteSettingValue)
    {
        if (!string.IsNullOrWhiteSpace(ownerProfileValue))
            return ownerProfileValue.Trim();

        if (!string.IsNullOrWhiteSpace(siteSettingValue))
            return siteSettingValue.Trim();

        return null;
    }
}
