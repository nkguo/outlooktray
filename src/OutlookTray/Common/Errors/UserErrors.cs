using OutlookTray.Localization;
using System;
using System.IO;

namespace OutlookTray.Common.Errors;

internal static class UserErrors
{
    internal static string Browser => UiText.Get("Browser");

    internal static string Reason(Exception error) => error switch
    {
        UnauthorizedAccessException or System.Security.SecurityException => UiText.Get("Permission"),
        IOException => UiText.Get("FileError"),
        _ => UiText.Get("Unknown")
    };
}
