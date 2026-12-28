using System;
using System.Security.Cryptography;
using System.Text;

namespace Orgyntra.Common;

/// <summary>The secret part of a link sent by e-mail. Only its hash is stored: the database alone opens nothing.</summary>
public static class SecretToken
{
    public static string Create() => Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(32));

    public static string Hash(string token) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
