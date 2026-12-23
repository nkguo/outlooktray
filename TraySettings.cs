using System;
using System.Diagnostics;
using System.IO;
using System.Text.Json;

internal static class TraySettings
{
    internal static void Enable(string path, Func<bool> running)
    {
        try
        {
            if (!File.Exists(path) || running()) return;
            var attributes = File.GetAttributes(path);
            if ((attributes & (FileAttributes.ReadOnly | FileAttributes.ReparsePoint)) != 0) return;
            // Deny concurrent writes while permitting atomic replacement.
            using var input = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);
            if (input.Length is 0 or > 4194304) return;
            byte[] original = new byte[input.Length];
            input.ReadExactly(original);
            var updated = Patch(original);
            if (updated == null) return;

            var temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            var output = File.Open(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            try
            {
                using (output)
                {
                    output.Write(updated);
                    output.Flush(true);
                }
                if (File.ReadAllBytes(path).AsSpan().SequenceEqual(original) && !running())
                    File.Replace(temp, path, null);
            }
            finally { File.Delete(temp); }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException
            or System.Text.DecoderFallbackException)
        {
            Trace.WriteLine(ex.Message);
        }
    }

    // Validate the entire document, then splice just the target token into the original bytes.
    private static byte[]? Patch(ReadOnlySpan<byte> bytes)
    {
        _ = new System.Text.UTF8Encoding(false, true).GetCharCount(bytes);
        int bom = bytes.StartsWith("\uFEFF"u8) ? 3 : 0;
        var reader = new Utf8JsonReader(bytes[bom..]);
        if (!reader.Read() || reader.TokenType != JsonTokenType.StartObject) return null;
        int start = -1, end = -1, last = -1;
        bool boolean = false;
        while (reader.Read() && reader.TokenType == JsonTokenType.PropertyName)
        {
            bool target = reader.ValueTextEquals("HideOnMinimize"u8);
            reader.Read();
            if (target)
            {
                if (start >= 0) return null;
                boolean = reader.TokenType == JsonTokenType.False;
                if (!boolean && (reader.TokenType != JsonTokenType.String || !reader.ValueTextEquals("false"u8)))
                    return null;
                start = bom + (int)reader.TokenStartIndex;
                end = bom + (int)reader.BytesConsumed;
            }
            reader.Skip();
            last = bom + (int)reader.BytesConsumed;
        }
        if (reader.TokenType != JsonTokenType.EndObject || reader.Read() || last < 0) return null;
        ReadOnlySpan<byte> value = boolean ? "true"u8 : "\"true\""u8;
        if (start < 0)
        {
            start = end = last;
            value = ",\"HideOnMinimize\": \"true\""u8;
        }
        return [.. bytes[..start], .. value, .. bytes[end..]];
    }
}
