// MIT License - Copyright (c) 2026 Brad
// See LICENSE file for details

using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace SecretVault.Services;

public class CryptoService
{
    private const int SaltSize = 16;
    private const int KeySize = 32; // 256 bits
    private const int IvSize = 12;  // 96 bits for GCM
    private const int TagSize = 16; // 128 bits
    private const int Iterations = 100000;

    /// <summary>
    /// Encrypts plaintext using AES-256-GCM with a password-derived key.
    /// Format: [salt:16][iv:12][tag:16][ciphertext:*]
    /// </summary>
    public byte[] Encrypt(string plaintext, string password)
    {
        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var iv = RandomNumberGenerator.GetBytes(IvSize);
        var key = DeriveKey(password, salt);

        var plaintextBytes = Encoding.UTF8.GetBytes(plaintext);
        var ciphertext = new byte[plaintextBytes.Length];
        var tag = new byte[TagSize];

        using var aes = new AesGcm(key, TagSize);
        aes.Encrypt(iv, plaintextBytes, ciphertext, tag);

        // Combine: salt + iv + tag + ciphertext
        var result = new byte[SaltSize + IvSize + TagSize + ciphertext.Length];
        Buffer.BlockCopy(salt, 0, result, 0, SaltSize);
        Buffer.BlockCopy(iv, 0, result, SaltSize, IvSize);
        Buffer.BlockCopy(tag, 0, result, SaltSize + IvSize, TagSize);
        Buffer.BlockCopy(ciphertext, 0, result, SaltSize + IvSize + TagSize, ciphertext.Length);

        return result;
    }

    /// <summary>
    /// Decrypts ciphertext that was encrypted with Encrypt().
    /// </summary>
    public string Decrypt(byte[] encrypted, string password)
    {
        if (encrypted.Length < SaltSize + IvSize + TagSize)
            throw new CryptographicException("Invalid encrypted data");

        var salt = new byte[SaltSize];
        var iv = new byte[IvSize];
        var tag = new byte[TagSize];
        var ciphertext = new byte[encrypted.Length - SaltSize - IvSize - TagSize];

        Buffer.BlockCopy(encrypted, 0, salt, 0, SaltSize);
        Buffer.BlockCopy(encrypted, SaltSize, iv, 0, IvSize);
        Buffer.BlockCopy(encrypted, SaltSize + IvSize, tag, 0, TagSize);
        Buffer.BlockCopy(encrypted, SaltSize + IvSize + TagSize, ciphertext, 0, ciphertext.Length);

        var key = DeriveKey(password, salt);
        var plaintext = new byte[ciphertext.Length];

        using var aes = new AesGcm(key, TagSize);
        aes.Decrypt(iv, ciphertext, tag, plaintext);

        return Encoding.UTF8.GetString(plaintext);
    }

    private byte[] DeriveKey(string password, byte[] salt)
    {
        using var pbkdf2 = new Rfc2898DeriveBytes(
            password,
            salt,
            Iterations,
            HashAlgorithmName.SHA256);
        return pbkdf2.GetBytes(KeySize);
    }
}
