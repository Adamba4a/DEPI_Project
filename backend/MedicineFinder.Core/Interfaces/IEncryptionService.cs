namespace MedicineFinder.Core.Interfaces;

/// <summary>
/// Provides authenticated encryption at rest for sensitive patient health data.
/// </summary>
public interface IEncryptionService
{
    string Encrypt(string plainText);
    string Decrypt(string cipherText);
}
