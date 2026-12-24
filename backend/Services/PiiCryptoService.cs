using System.Security.Cryptography;
using System.Text;

namespace HexSettlers.Api.Services;

public interface IPiiCryptoService
{
    string Encrypt(string plaintext);
    string Decrypt(string stored);
    bool IsEncrypted(string? value);
    string ComputeEmailHash(string email);
    string ComputeUsernameHash(string username);
    string HashOtp(string code, string scope);
    string MaskEmail(string email);
}

public sealed class PiiCryptoService : IPiiCryptoService
{
    private const string CipherPrefix = "enc:v1:";
    private const int NonceSize = 12;
    private const int TagSize = 16;
    private static readonly byte[] DomainSalt = "HexSettlers.PiiCrypto.v1"u8.ToArray();

    private readonly byte[] _aesKey;
    private readonly byte[] _indexKey;
    private readonly byte[] _otpKey;

    public PiiCryptoService(
        IConfiguration config,
        IHostEnvironment env,
        ILogger<PiiCryptoService> logger)
    {
        var explicitKey = FirstNonEmpty(
            config["Security:EncryptionKey"],
            config["ENCRYPTION_KEY"],
            config["DATA_ENCRYPTION_KEY"]);

        string masterSecret;
        if (explicitKey != null)
        {
            if (!env.IsDevelopment())
            {
                if (explicitKey.Length < 32)
                    throw new InvalidOperationException("Security:EncryptionKey must be at least 32 characters long.");
                if (explicitKey.Contains("CHANGE_THIS", StringComparison.OrdinalIgnoreCase) ||
                    explicitKey.Contains("DEV_", StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("Security:EncryptionKey contains a development placeholder and must be replaced in production.");
            }
            masterSecret = explicitKey;
        }
        else
        {
            var jwtKey = FirstNonEmpty(config["Jwt:Key"]);
            if (jwtKey == null || jwtKey.Length < 32)
                throw new InvalidOperationException("Security:EncryptionKey (or Jwt:Key with 32+ chars) must be configured.");
            masterSecret = jwtKey;
            logger.LogWarning(
                "Security:EncryptionKey is not set separately; deriving PII encryption keys from Jwt:Key via HKDF. " +
                "For independent key separation in production, configure Security__EncryptionKey (32+ chars).");
        }

        var masterBytes = Encoding.UTF8.GetBytes(masterSecret);
        _aesKey = HKDF.DeriveKey(HashAlgorithmName.SHA256, masterBytes, 32, DomainSalt, "pii-aes-256-gcm"u8.ToArray());
        _indexKey = HKDF.DeriveKey(HashAlgorithmName.SHA256, masterBytes, 32, DomainSalt, "pii-blind-index"u8.ToArray());
        _otpKey = HKDF.DeriveKey(HashAlgorithmName.SHA256, masterBytes, 32, DomainSalt, "otp-hmac-sha256"u8.ToArray());
    }

    private static string? FirstNonEmpty(params string?[] values) =>
        values.FirstOrDefault(v => !string.IsNullOrWhiteSpace(v))?.Trim();

    public bool IsEncrypted(string? value) =>
        value != null && value.StartsWith(CipherPrefix, StringComparison.Ordinal);

    public string Encrypt(string plaintext)
    {
        if (string.IsNullOrEmpty(plaintext))
            return "";
        if (IsEncrypted(plaintext))
            return plaintext;

        var plainBytes = Encoding.UTF8.GetBytes(plaintext);
        var payload = new byte[NonceSize + TagSize + plainBytes.Length];
        var nonce = payload.AsSpan(0, NonceSize);
        var tag = payload.AsSpan(NonceSize, TagSize);
        var cipher = payload.AsSpan(NonceSize + TagSize, plainBytes.Length);

        RandomNumberGenerator.Fill(nonce);
        using var aes = new AesGcm(_aesKey, TagSize);
        aes.Encrypt(nonce, plainBytes, cipher, tag);

        return CipherPrefix + Convert.ToBase64String(payload);
    }

    public string Decrypt(string stored)
    {
        if (string.IsNullOrEmpty(stored))
            return "";
        if (!IsEncrypted(stored))
            return stored;

        var payload = Convert.FromBase64String(stored[CipherPrefix.Length..]);
        if (payload.Length < NonceSize + TagSize)
            throw new CryptographicException("Encrypted payload is truncated.");

        var nonce = payload.AsSpan(0, NonceSize);
        var tag = payload.AsSpan(NonceSize, TagSize);
        var cipher = payload.AsSpan(NonceSize + TagSize);
        var plainBytes = new byte[cipher.Length];

        using var aes = new AesGcm(_aesKey, TagSize);
        aes.Decrypt(nonce, cipher, tag, plainBytes);

        return Encoding.UTF8.GetString(plainBytes);
    }

    public string ComputeEmailHash(string email)
    {
        var normalized = "email:" + (email ?? "").Trim().ToLowerInvariant();
        return Convert.ToHexString(HMACSHA256.HashData(_indexKey, Encoding.UTF8.GetBytes(normalized))).ToLowerInvariant();
    }

    public string ComputeUsernameHash(string username)
    {
        var normalized = "username:" + (username ?? "").Trim().ToLowerInvariant();
        return Convert.ToHexString(HMACSHA256.HashData(_indexKey, Encoding.UTF8.GetBytes(normalized))).ToLowerInvariant();
    }

    public string HashOtp(string code, string scope)
    {
        var payload = $"{scope}:{(code ?? "").Trim()}";
        return Convert.ToHexString(HMACSHA256.HashData(_otpKey, Encoding.UTF8.GetBytes(payload))).ToLowerInvariant();
    }

    public string MaskEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
            return "***";
        var trimmed = email.Trim();
        var at = trimmed.IndexOf('@');
        if (at <= 0)
            return "***";
        var local = trimmed[..at];
        var domain = trimmed[at..];
        var prefix = local.Length <= 2 ? local[..1] : local[..2];
        return $"{prefix}***{domain}";
    }
}
