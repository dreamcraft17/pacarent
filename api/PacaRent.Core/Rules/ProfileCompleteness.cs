namespace PacaRent.Core.Rules;

/// <summary>Skor kelengkapan profil talent (0-100) + daftar yang masih kurang. Murni, bisa dites.</summary>
public static class ProfileCompleteness
{
    public record Result(int Score, IReadOnlyList<string> Missing);

    public static Result Compute(bool hasPhoto, bool hasBio, int bioLength, bool hasCategory, bool hasServices, bool hasCity, int galleryCount, bool verified)
    {
        var missing = new List<string>();
        var score = 0;
        void Add(bool ok, int pts, string key) { if (ok) score += pts; else missing.Add(key); }

        Add(hasPhoto, 20, "photo");
        Add(hasBio && bioLength >= 50, 20, "bio");
        Add(hasCategory, 15, "category");
        Add(hasServices, 10, "services");
        Add(hasCity, 10, "city");
        Add(galleryCount >= 3, 10, "gallery");
        Add(verified, 15, "verification");
        return new Result(score, missing);
    }
}
