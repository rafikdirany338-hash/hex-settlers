namespace HexSettlers.Api.Services;

public static class CorsOriginHelper
{
    public static string NormalizeOrigin(string? raw)
    {
        var cleaned = (raw ?? "").Trim().Trim('[', ']', '"', '\'').Trim().TrimEnd('/');
        if (cleaned.Length == 0)
            return "";

        if (Uri.TryCreate(cleaned, UriKind.Absolute, out var uri) &&
            (uri.Scheme.Equals("http", StringComparison.OrdinalIgnoreCase) ||
             uri.Scheme.Equals("https", StringComparison.OrdinalIgnoreCase)))
        {
            return $"{uri.Scheme.ToLowerInvariant()}://{uri.Authority.ToLowerInvariant()}";
        }

        return cleaned;
    }

    public static string[] ResolveAllowedOrigins(IConfiguration config, bool isDevelopment)
    {
        var rawCandidates = new List<string?>();

        foreach (var child in config.GetSection("AllowedOrigins").GetChildren())
            rawCandidates.Add(child.Value);

        rawCandidates.Add(config["AllowedOrigins"]);
        rawCandidates.Add(config["ALLOWED_ORIGINS"]);
        rawCandidates.Add(Environment.GetEnvironmentVariable("ALLOWED_ORIGINS"));

        // Guard against common single-underscore Render env var typo (e.g. AllowedOrigins_0)
        foreach (var kv in config.AsEnumerable())
        {
            if (kv.Key.StartsWith("AllowedOrigins_", StringComparison.OrdinalIgnoreCase))
            {
                var suffix = kv.Key["AllowedOrigins_".Length..];
                if (suffix.Length > 0 && suffix.All(char.IsDigit))
                    rawCandidates.Add(kv.Value);
            }
        }

        var normalized = new List<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var candidate in rawCandidates)
        {
            if (string.IsNullOrWhiteSpace(candidate))
                continue;

            var parts = candidate.Split([',', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            foreach (var part in parts)
            {
                var unwrapped = part.Trim().Trim('[', ']', '"', '\'').Trim();
                if (unwrapped.Length == 0)
                    continue;

                if (unwrapped == "*" || unwrapped.Contains('*'))
                    throw new InvalidOperationException("AllowedOrigins must use exact origins without wildcards when AllowCredentials is enabled.");

                var origin = NormalizeOrigin(unwrapped);
                if (origin.Length > 0 && seen.Add(origin))
                    normalized.Add(origin);
            }
        }

        if (!isDevelopment)
        {
            if (normalized.Count == 0)
                throw new InvalidOperationException("AllowedOrigins (e.g. AllowedOrigins__0 or ALLOWED_ORIGINS) must be configured in production.");
            if (normalized.Any(o => o.Contains("localhost", StringComparison.OrdinalIgnoreCase) || o.Contains("127.0.0.1", StringComparison.OrdinalIgnoreCase)))
                throw new InvalidOperationException("AllowedOrigins must not include localhost/127.0.0.1 in production.");
        }
        else if (normalized.Count == 0)
        {
            normalized.Add("http://localhost:5173");
            normalized.Add("http://127.0.0.1:5173");
        }

        return normalized.ToArray();
    }

    public static bool IsOriginAllowed(string? origin, IReadOnlySet<string> allowedOrigins)
    {
        if (string.IsNullOrWhiteSpace(origin))
            return false;

        return allowedOrigins.Contains(NormalizeOrigin(origin));
    }
}
