using System;
using System.Security.Cryptography;

public enum MatchKind
{
    Quick,
    CreatePrivate,
    JoinPrivate
}

public readonly struct FriendMatch
{
    public MatchKind Kind { get; }
    public string Region { get; }
    public string Code { get; }

    private FriendMatch(MatchKind kind, string region = null, string code = null)
    {
        Kind = kind;
        Region = region;
        Code = code;
    }

    public static FriendMatch CreatePrivate() => new FriendMatch(MatchKind.CreatePrivate);

    private const string Alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
    private const int CodeLength = 8;

    public static bool TryJoin(string input, out FriendMatch match)
    {
        match = default;
        string[] parts = input?.Trim().ToUpperInvariant().Split('-');
        if (parts == null || parts.Length != 2 ||
            !IsRegion(parts[0]) || parts[1].Length != CodeLength)
        {
            return false;
        }

        foreach (char letter in parts[1])
        {
            if (Alphabet.IndexOf(letter) < 0)
            {
                return false;
            }
        }

        match = new FriendMatch(MatchKind.JoinPrivate, parts[0].ToLowerInvariant(), parts[1]);
        return true;
    }

    public static string GenerateRoomCode()
    {
        byte[] bytes = new byte[CodeLength];
        using var random = RandomNumberGenerator.Create();
        random.GetBytes(bytes);
        char[] code = new char[CodeLength];
        for (int i = 0; i < code.Length; i++)
        {
            code[i] = Alphabet[bytes[i] % Alphabet.Length];
        }
        return new string(code);
    }

    public static string FormatInvite(string region, string code)
    {
        string regionCode = region?.Split('/')[0];
        if (!TryJoin($"{regionCode}-{code}", out FriendMatch invite))
        {
            throw new InvalidOperationException("Photon did not report a valid region for the private room.");
        }
        return $"{invite.Region.ToUpperInvariant()}-{invite.Code}";
    }

    private static bool IsRegion(string region)
    {
        if (region.Length < 2 || region.Length > 7 || region[0] < 'A' || region[0] > 'Z')
        {
            return false;
        }
        foreach (char letter in region)
        {
            if ((letter < 'A' || letter > 'Z') && (letter < '0' || letter > '9'))
            {
                return false;
            }
        }
        return true;
    }
}
