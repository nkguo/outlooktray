using OutlookTray.Localization;
using System;
using System.IO;
using System.Net;
using System.Net.Http;

namespace OutlookTray.Common.Errors;

internal static class UpdateErrors
{
    internal const string Metadata = nameof(Metadata);
    internal const string Integrity = nameof(Integrity);
    internal const string Development = nameof(Development);

    internal static string Reason(Exception error) => error switch
    {
        OperationCanceledException => UiText.Get("Timeout"),
        HttpRequestException { StatusCode: HttpStatusCode.NotFound } => UiText.Get("NotFound"),
        HttpRequestException { StatusCode: HttpStatusCode.TooManyRequests } => UiText.Get("Limit"),
        HttpRequestException { StatusCode: HttpStatusCode.Forbidden } => UiText.Get("Denied"),
        HttpRequestException { StatusCode: { } code } => UiText.Format("Unavailable", (int)code),
        HttpRequestException => UiText.Get("Offline"),
        InvalidDataException { Message: Integrity } => UiText.Get(Integrity),
        InvalidDataException or System.Text.Json.JsonException or FormatException
            or System.Collections.Generic.KeyNotFoundException => UiText.Get(Metadata),
        InvalidOperationException { Message: Development } => UiText.Get(Development),
        _ => UserErrors.Reason(error)
    };
}
