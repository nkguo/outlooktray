using System;
using System.IO;

namespace OutlookTray.Common.Errors;

internal static class UserErrors
{
    internal const string Browser = "请检查默认浏览器设置后重试。";

    internal static string Reason(Exception error) => error switch
    {
        UnauthorizedAccessException or System.Security.SecurityException => "访问权限不足，请检查权限后重试。",
        IOException => "无法读写文件，请检查磁盘空间或文件是否被占用。",
        _ => "操作未完成，请稍后再试。"
    };
}
