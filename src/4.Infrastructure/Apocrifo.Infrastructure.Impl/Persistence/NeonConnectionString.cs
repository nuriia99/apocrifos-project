using Npgsql;

namespace Apocrifo.Infrastructure.Impl.Persistence;

internal static class NeonConnectionString
{
    private const string PostgresScheme = "postgresql://";
    private const string ShortPostgresScheme = "postgres://";
    private const int DefaultPort = 5432;

    public static string Normalize(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);

        var raw = StripQuotes(value.Trim());
        if (raw.StartsWith(PostgresScheme, StringComparison.OrdinalIgnoreCase)
            || raw.StartsWith(ShortPostgresScheme, StringComparison.OrdinalIgnoreCase))
        {
            return FromUrl(raw);
        }

        if (!raw.Contains("://", StringComparison.Ordinal) && raw.Contains('=', StringComparison.Ordinal))
        {
            return raw;
        }

        var start = FindScheme(raw);
        if (start < 0)
        {
            throw new ArgumentException(
                "The connection string must be a postgresql:// URL or a key=value string.",
                nameof(value));
        }

        var candidate = raw[start..];
        var end = candidate.IndexOfAny([' ', '\'', '"', '`', '\r', '\n']);
        if (end >= 0)
        {
            candidate = candidate[..end];
        }

        return FromUrl(candidate);
    }

    private static string FromUrl(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri)
            || string.IsNullOrWhiteSpace(uri.Host)
            || string.IsNullOrWhiteSpace(uri.UserInfo))
        {
            throw new ArgumentException(
                "The Neon URL must include a host and username.",
                nameof(url));
        }

        var userInfo = uri.UserInfo.Split(':', 2);
        var query = ParseQuery(uri.Query);
        var database = Uri.UnescapeDataString(uri.AbsolutePath.TrimStart('/'));

        var builder = new NpgsqlConnectionStringBuilder
        {
            Host = uri.Host,
            Port = uri.Port > 0 ? uri.Port : DefaultPort,
            Database = database,
            Username = Uri.UnescapeDataString(userInfo[0]),
            Password = userInfo.Length > 1 ? Uri.UnescapeDataString(userInfo[1]) : string.Empty,
            SslMode = ParseSslMode(query.GetValueOrDefault("sslmode", "require"))
        };

        if (query.TryGetValue("channel_binding", out var channelBinding))
        {
            builder.ChannelBinding = ParseChannelBinding(channelBinding);
        }

        if (query.TryGetValue("options", out var options))
        {
            builder.Options = options;
        }

        return builder.ConnectionString;
    }

    private static string StripQuotes(string value)
    {
        while (value.Length >= 2
               && value[0] == value[^1]
               && value[0] is '\'' or '"' or '`')
        {
            value = value[1..^1].Trim();
        }

        return value;
    }

    private static int FindScheme(string value)
    {
        var longIndex = value.IndexOf(PostgresScheme, StringComparison.OrdinalIgnoreCase);
        var shortIndex = value.IndexOf(ShortPostgresScheme, StringComparison.OrdinalIgnoreCase);
        if (longIndex < 0)
        {
            return shortIndex;
        }

        return shortIndex < 0 ? longIndex : Math.Min(longIndex, shortIndex);
    }

    private static Dictionary<string, string> ParseQuery(string query)
    {
        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var pair in query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var separator = pair.IndexOf('=');
            var key = separator < 0 ? pair : pair[..separator];
            var value = separator < 0 ? string.Empty : pair[(separator + 1)..];
            values[Uri.UnescapeDataString(key).Replace('+', ' ')] =
                Uri.UnescapeDataString(value).Replace('+', ' ');
        }

        return values;
    }

    private static SslMode ParseSslMode(string value)
    {
        return Enum.TryParse<SslMode>(value.Replace("-", string.Empty), true, out var mode)
            ? mode
            : throw new ArgumentException($"Unsupported sslmode '{value}'.");
    }

    private static ChannelBinding ParseChannelBinding(string value)
    {
        return Enum.TryParse<ChannelBinding>(value, true, out var binding)
            ? binding
            : throw new ArgumentException($"Unsupported channel_binding '{value}'.");
    }
}
