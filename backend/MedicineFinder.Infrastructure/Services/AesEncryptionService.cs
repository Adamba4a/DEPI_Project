using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Configuration;
using MedicineFinder.Core.Interfaces;

namespace MedicineFinder.Infrastructure.Services;

/// <summary>
/// AES-256-GCM authenticated encryption for sensitive patient health fields at rest.
/// Payload layout (Base64): [12-byte nonce][16-byte auth tag][ciphertext bytes].
/// </summary>
public class AesEncryptionService : IEncryptionService
{
    private const int NonceSize = 12;
    private const int TagSize = 16;
    private readonly byte[] _key;

    public AesEncryptionService(IConfiguration config)
    {
        var rawKey = config["Encryption:Key"]
            ?? "dev-only-aes256-health-data-encryption-key-change-in-prod!!";

        // Derive a fixed 256-bit (32-byte) AES key using SHA-256 so any configured secret length works safely.
        _key = SHA256.HashData(Encoding.UTF8.GetBytes(rawKey));
    }

    public string Encrypt(string plainText)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(plainText);

        var plainBytes = Encoding.UTF8.GetBytes(plainText);
        var nonce = RandomNumberGenerator.GetBytes(NonceSize);
        var cipherBytes = new byte[plainBytes.Length];
        var tag = new byte[TagSize];

        using var aes = new AesGcm(_key, TagSize);
        aes.Encrypt(nonce, plainBytes, cipherBytes, tag);

        var payload = new byte[NonceSize + TagSize + cipherBytes.Length];
        Buffer.BlockCopy(nonce, 0, payload, 0, NonceSize);
        Buffer.BlockCopy(tag, 0, payload, NonceSize, TagSize);
        Buffer.BlockCopy(cipherBytes, 0, payload, NonceSize + TagSize, cipherBytes.Length);

        return Convert.ToBase64String(payload);
    }

    public string Decrypt(string cipherText)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(cipherText);

        var payload = Convert.FromBase64String(cipherText);
        if (payload.Length < NonceSize + TagSize)
            throw new CryptographicException("Encrypted payload is malformed.");

        var nonce = payload.AsSpan(0, NonceSize);
        var tag = payload.AsSpan(NonceSize, TagSize);
        var cipherBytes = payload.AsSpan(NonceSize + TagSize);
        var plainBytes = new byte[cipherBytes.Length];

        using var aes = new AesGcm(_key, TagSize);
        aes.Decrypt(nonce, cipherBytes, tag, plainBytes);

        return Encoding.UTF8.GetString(plainBytes);
    }
}
