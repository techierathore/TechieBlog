-- ============================================================================
-- Script: 034-BookingLink.sql
-- Purpose: Store an appointment-booking link with the profile (BlogUser) and with
--          the site settings, so Manage profile and Site Settings can each save
--          and re-show it (BRD-118, BRD-119).
-- Author: tf-builder (build phase, 2026-11-30)
-- Created: 2026-11-30
--
-- Requirements:
--   REQ-FN-064 - Booking link stored with the profile and the site settings.
--                A save on Manage profile / Site Settings is shown again when the
--                screen is reopened; a blank save stores blank.
--
-- Changes:
--   1. BlogUser.BookingUrl VARCHAR(255) NULL - nullable, no default: catalogue-only
--      change in PostgreSQL (no table rewrite). Existing rows read as NULL, which
--      the repository maps to "" (blank).
--   2. UpdateBlogUser / InsertBlogUser / SelectBlogUserById carry BookingUrl beside
--      LinkedInUrl. Their parameter lists / RETURNS TABLE change, so each is
--      dropped by exact signature first (42P13 forbids changing OUT columns with
--      CREATE OR REPLACE; a changed parameter list would otherwise leave a second
--      overload behind). The latest prior definitions were 002 (UpdateBlogUser),
--      030 (InsertBlogUser) and 022 (SelectBlogUserById).
--   3. Seeds the 'Social.BookingUrl' SiteSetting row, blank by default.
--
-- Dependencies:
--   001/012 (BlogUser), 002 (UpdateBlogUser), 016 (SiteSetting),
--   022 (SelectBlogUserById), 030 (InsertBlogUser).
--
-- Idempotency: yes - ADD COLUMN IF NOT EXISTS, DROP FUNCTION IF EXISTS,
--              CREATE OR REPLACE, ON CONFLICT (SettingKey) DO NOTHING.
--
-- Rollback:
--   DELETE FROM SiteSetting WHERE SettingKey = 'Social.BookingUrl';
--   -- re-run the UpdateBlogUser (002), InsertBlogUser (030) and
--   -- SelectBlogUserById (022) definitions after dropping the new overloads, then:
--   ALTER TABLE BlogUser DROP COLUMN IF EXISTS BookingUrl;
-- ============================================================================

ALTER TABLE BlogUser ADD COLUMN IF NOT EXISTS BookingUrl VARCHAR(255) NULL;

-- ----------------------------------------------------------------------------
-- UpdateBlogUser: gains pBookingUrl (last parameter)
-- ----------------------------------------------------------------------------
DROP FUNCTION IF EXISTS UpdateBlogUser(
    BIGINT, VARCHAR, VARCHAR, VARCHAR, VARCHAR, VARCHAR, VARCHAR, TEXT,
    VARCHAR, VARCHAR, VARCHAR, VARCHAR, VARCHAR);

CREATE OR REPLACE FUNCTION UpdateBlogUser(
    pUserId BIGINT,
    pFirstName VARCHAR(100),
    pLastName VARCHAR(100),
    pEmailId VARCHAR(255),
    pLoginPass VARCHAR(255),
    pUserRole VARCHAR(51),
    pProfileImagePath VARCHAR(255),
    pProfileDescription TEXT,
    pTwitterUrl VARCHAR(255),
    pLinkedInUrl VARCHAR(255),
    pGitHubUrl VARCHAR(255),
    pPodDescription VARCHAR(1050),
    pSpeakDescription VARCHAR(1050),
    pBookingUrl VARCHAR(255) DEFAULT ''
)
RETURNS VOID AS $$
BEGIN
    UPDATE BlogUser
    SET
        FirstName = pFirstName,
        LastName = pLastName,
        EmailId = pEmailId,
        LoginPass = pLoginPass,
        UpdatedOn = NOW(),
        UserRole = pUserRole,
        ProfileImagePath = pProfileImagePath,
        ProfileDescription = pProfileDescription,
        TwitterUrl = pTwitterUrl,
        LinkedInUrl = pLinkedInUrl,
        GitHubUrl = pGitHubUrl,
        PodDescription = pPodDescription,
        SpeakDescription = pSpeakDescription,
        BookingUrl = COALESCE(pBookingUrl, '')
    WHERE UserId = pUserId;
END;
$$ LANGUAGE plpgsql;

-- ----------------------------------------------------------------------------
-- InsertBlogUser: gains pBookingUrl (last parameter, defaulted). Body otherwise
-- identical to 030 (new accounts are created active).
-- ----------------------------------------------------------------------------
DROP FUNCTION IF EXISTS InsertBlogUser(
    VARCHAR, VARCHAR, VARCHAR, VARCHAR, VARCHAR, VARCHAR, TEXT,
    VARCHAR, VARCHAR, VARCHAR, VARCHAR, VARCHAR);

CREATE OR REPLACE FUNCTION InsertBlogUser(
    pFirstName VARCHAR(100),
    pLastName VARCHAR(100),
    pEmailId VARCHAR(255),
    pLoginPass VARCHAR(255),
    pUserRole VARCHAR(51),
    pProfileImagePath VARCHAR(255) DEFAULT NULL,
    pProfileDescription TEXT DEFAULT NULL,
    pTwitterUrl VARCHAR(255) DEFAULT NULL,
    pLinkedInUrl VARCHAR(255) DEFAULT NULL,
    pGitHubUrl VARCHAR(255) DEFAULT NULL,
    pPodDescription VARCHAR(1050) DEFAULT NULL,
    pSpeakDescription VARCHAR(1050) DEFAULT NULL,
    pBookingUrl VARCHAR(255) DEFAULT NULL
)
RETURNS BIGINT AS $$
DECLARE
    vUserId BIGINT;
BEGIN
    INSERT INTO BlogUser (
        FirstName, LastName, EmailId, LoginPass, CreatedOn, UpdatedOn,
        UserRole, IsConfirmed, IsDeleted, ProfileImagePath, ProfileDescription,
        TwitterUrl, LinkedInUrl, GitHubUrl, PodDescription, SpeakDescription,
        BookingUrl
    )
    VALUES (
        pFirstName, pLastName, pEmailId, pLoginPass, NOW(), NOW(),
        pUserRole, TRUE, FALSE, pProfileImagePath, pProfileDescription,
        pTwitterUrl, pLinkedInUrl, pGitHubUrl, pPodDescription, pSpeakDescription,
        pBookingUrl
    )
    RETURNING UserId INTO vUserId;

    RETURN vUserId;
END;
$$ LANGUAGE plpgsql;

-- ----------------------------------------------------------------------------
-- SelectBlogUserById: projects BookingUrl too (every BlogUser column, REQ-FN-053).
-- Without it Manage profile would load a blank and the next Save would erase the
-- stored link.
-- ----------------------------------------------------------------------------
DROP FUNCTION IF EXISTS SelectBlogUserById(BIGINT);

CREATE OR REPLACE FUNCTION SelectBlogUserById(pUserId BIGINT)
RETURNS TABLE (
    UserId BIGINT,
    FirstName VARCHAR(100),
    LastName VARCHAR(100),
    EmailId VARCHAR(255),
    LoginPass VARCHAR(255),
    CreatedOn TIMESTAMP,
    UpdatedOn TIMESTAMP,
    UserRole VARCHAR(51),
    IsConfirmed BOOLEAN,
    ProfileImagePath VARCHAR(255),
    ProfileDescription TEXT,
    TwitterUrl VARCHAR(255),
    LinkedInUrl VARCHAR(255),
    GitHubUrl VARCHAR(255),
    PodDescription VARCHAR(1050),
    SpeakDescription VARCHAR(1050),
    MustChangePassword BOOLEAN,
    Username VARCHAR(50),
    IsSiteOwner BOOLEAN,
    Title VARCHAR(150),
    Tagline VARCHAR(500),
    InstagramUrl VARCHAR(255),
    PhoneNumber VARCHAR(50),
    Location VARCHAR(150),
    CVFilePath VARCHAR(550),
    ResumeEnabled BOOLEAN,
    BookingUrl VARCHAR(255)
) AS $$
BEGIN
    RETURN QUERY
    SELECT
        u.UserId, u.FirstName, u.LastName, u.EmailId, u.LoginPass,
        u.CreatedOn, u.UpdatedOn, u.UserRole, u.IsConfirmed,
        u.ProfileImagePath, u.ProfileDescription,
        u.TwitterUrl, u.LinkedInUrl, u.GitHubUrl,
        u.PodDescription, u.SpeakDescription,
        u.MustChangePassword,
        u.Username, u.IsSiteOwner,
        u.Title, u.Tagline, u.InstagramUrl,
        u.PhoneNumber, u.Location, u.CVFilePath, u.ResumeEnabled,
        u.BookingUrl
    FROM BlogUser u
    WHERE u.UserId = pUserId;
END;
$$ LANGUAGE plpgsql;

-- ----------------------------------------------------------------------------
-- Site-wide booking link: blank by default, same group as the other social links.
-- ----------------------------------------------------------------------------
INSERT INTO SiteSetting (SettingKey, SettingValue, SettingGroup, IsSecret) VALUES
    ('Social.BookingUrl', '', 'Social', FALSE)
ON CONFLICT (SettingKey) DO NOTHING;
