using System;
using System.IO;
using System.Net;
using System.Net.Http;

namespace OutlookTray.Common.Errors;

internal static class UpdateErrors
{
    internal const string Metadata = "暂时无法获取版本信息，请稍后再试。";
    internal const string Integrity = "下载的文件未通过验证，请重新下载。";
    internal const string Development = "当前版本不支持自动更新，请手动下载新版本。";

    internal static string Reason(Exception error) => error switch
    {
        OperationCanceledException => "连接超时，请检查网络后重试。",
        HttpRequestException { StatusCode: HttpStatusCode.NotFound } => "资源不存在或无权访问（404），请稍后再试！",
        HttpRequestException { StatusCode: HttpStatusCode.TooManyRequests } => "请求过于频繁（429），请稍后再试。",
        HttpRequestException { StatusCode: HttpStatusCode.Forbidden } => "暂时无法访问（403），请稍后再试。",
        HttpRequestException { StatusCode: { } code } => $"服务暂时不可用（{(int)code}），请稍后再试。",
        HttpRequestException => "无法连接服务器，请检查网络后重试。",
        InvalidDataException { Message: Integrity } => Integrity,
        InvalidDataException or System.Text.Json.JsonException or FormatException
            or System.Collections.Generic.KeyNotFoundException => Metadata,
        InvalidOperationException { Message: Development } => Development,
        _ => UserErrors.Reason(error)
    };
}
