using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Serialization;
using Microsoft.IdentityModel.Tokens;

namespace c___Api_Example.Services;

public sealed class JwkPublicKeyDto
{
    [JsonPropertyName("kty")]
    public required string Kty { get; init; }

    [JsonPropertyName("crv")]
    public required string Crv { get; init; }

    [JsonPropertyName("alg")]
    public required string Alg { get; init; }

    [JsonPropertyName("use")]
    public required string Use { get; init; }

    [JsonPropertyName("kid")]
    public required string Kid { get; init; }

    [JsonPropertyName("x")]
    public required string X { get; init; }

    [JsonPropertyName("y")]
    public required string Y { get; init; }
}

public sealed class JwtKeyProvider
{
    private readonly ECDsa _ecdsa;

    public ECDsaSecurityKey SecurityKey { get; }
    public JwkPublicKeyDto PublicJwk { get; }
    public string Issuer { get; }
    public string Audience { get; }
    public string ResetAudience => $"{Issuer}:password-reset";

    public JwtKeyProvider(IConfiguration configuration)
    {
        var rawKey = configuration["AmbienteVar:jwtPrivateKey"];
        if (string.IsNullOrWhiteSpace(rawKey))
        {
            throw new InvalidOperationException("AmbienteVar:jwtPrivateKey is not configured.");
        }

        Issuer = string.IsNullOrWhiteSpace(configuration["AmbienteVar:jwtIssuer"])
            ? "ibpv-api"
            : configuration["AmbienteVar:jwtIssuer"]!.Trim();

        Audience = string.IsNullOrWhiteSpace(configuration["AmbienteVar:jwtAudience"])
            ? "ibpv-apps"
            : configuration["AmbienteVar:jwtAudience"]!.Trim();

        var pem = NormalizePem(rawKey);
        _ecdsa = ECDsa.Create();
        _ecdsa.ImportFromPem(pem);

        if (_ecdsa.KeySize != 256)
        {
            _ecdsa.Dispose();
            throw new InvalidOperationException("AmbienteVar:jwtPrivateKey must be an ECDSA P-256 key.");
        }

        var parameters = _ecdsa.ExportParameters(includePrivateParameters: false);
        var x = Base64UrlEncoder.Encode(PadCoordinate(parameters.Q.X!));
        var y = Base64UrlEncoder.Encode(PadCoordinate(parameters.Q.Y!));

        // RFC 7638 canonical JWK thumbprint (members sorted lexicographically: crv, kty, x, y)
        var canonicalThumbprint = $"{{\"crv\":\"P-256\",\"kty\":\"EC\",\"x\":\"{x}\",\"y\":\"{y}\"}}";
        var kidBytes = SHA256.HashData(Encoding.UTF8.GetBytes(canonicalThumbprint));
        var kid = Base64UrlEncoder.Encode(kidBytes);

        SecurityKey = new ECDsaSecurityKey(_ecdsa) { KeyId = kid };
        PublicJwk = new JwkPublicKeyDto
        {
            Kty = "EC",
            Crv = "P-256",
            Alg = SecurityAlgorithms.EcdsaSha256,
            Use = "sig",
            Kid = kid,
            X = x,
            Y = y,
        };
    }

    private static string NormalizePem(string raw)
    {
        var trimmed = raw.Trim();
        if (trimmed.Contains("-----BEGIN", StringComparison.Ordinal))
        {
            return trimmed.Replace("\\n", "\n", StringComparison.Ordinal);
        }

        var decodedBytes = Convert.FromBase64String(trimmed);
        var decodedPem = Encoding.UTF8.GetString(decodedBytes).Trim();
        return decodedPem.Replace("\\n", "\n", StringComparison.Ordinal);
    }

    private static byte[] PadCoordinate(byte[] coord)
    {
        if (coord.Length == 32)
        {
            return coord;
        }

        if (coord.Length > 32)
        {
            return coord[^32..];
        }

        var padded = new byte[32];
        Buffer.BlockCopy(coord, 0, padded, 32 - coord.Length, coord.Length);
        return padded;
    }
}
