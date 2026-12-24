internal static class UpdateErrors
{
    internal const string Metadata = "发布信息缺少匹配的 x64 更新包或有效的 SHA-256 校验值。请稍后重试。";
    internal const string Integrity = "下载文件与 GitHub 发布信息不符，已停止更新。";
    internal const string Development = "源码构建版不支持原位更新，请使用发布的绿色版或安装版。";
}
