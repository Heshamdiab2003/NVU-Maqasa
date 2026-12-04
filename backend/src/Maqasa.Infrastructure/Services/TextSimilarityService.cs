using Maqasa.Application.Equivalency.Services;

namespace Maqasa.Infrastructure.Services;

/// <summary>
/// Computes course name similarity (fuzzy + token-sort) and course description similarity
/// (TF-weighted character n-grams + word tokens cosine similarity).
/// Returns scores on a 0..100 scale.
/// </summary>
public sealed class TextSimilarityService : ITextSimilarityService
{
    public double ComputeNameSimilarity(string normalizedA, string normalizedB)
    {
        if (string.IsNullOrWhiteSpace(normalizedA) || string.IsNullOrWhiteSpace(normalizedB))
            return 0.0;

        if (normalizedA == normalizedB)
            return 100.0;

        // Combine direct Levenshtein ratio and token-sorted Levenshtein ratio (mirrors RapidFuzz)
        double directRatio = LevenshteinRatio(normalizedA, normalizedB);

        var sortedA = string.Join(' ', normalizedA.Split(' ', StringSplitOptions.RemoveEmptyEntries).OrderBy(t => t, StringComparer.Ordinal));
        var sortedB = string.Join(' ', normalizedB.Split(' ', StringSplitOptions.RemoveEmptyEntries).OrderBy(t => t, StringComparer.Ordinal));
        double tokenSortRatio = LevenshteinRatio(sortedA, sortedB);

        return Math.Round(Math.Max(directRatio, tokenSortRatio) * 100.0, 2);
    }

    public double ComputeDescriptionSimilarity(string normalizedA, string normalizedB)
    {
        if (string.IsNullOrWhiteSpace(normalizedA) || string.IsNullOrWhiteSpace(normalizedB))
            return 0.0;

        if (normalizedA == normalizedB)
            return 100.0;

        // Build term-frequency vectors from word tokens (weight 2.0) + char 4-grams (weight 1.0)
        var vecA = BuildFeatureVector(normalizedA);
        var vecB = BuildFeatureVector(normalizedB);

        if (vecA.Count == 0 || vecB.Count == 0)
            return 0.0;

        double dot = 0.0;
        double normA = 0.0;
        double normB = 0.0;

        foreach (var kv in vecA)
        {
            normA += kv.Value * kv.Value;
            if (vecB.TryGetValue(kv.Key, out var bVal))
                dot += kv.Value * bVal;
        }

        foreach (var val in vecB.Values)
            normB += val * val;

        if (normA == 0.0 || normB == 0.0)
            return 0.0;

        double cosine = dot / (Math.Sqrt(normA) * Math.Sqrt(normB));
        return Math.Round(Math.Clamp(cosine * 100.0, 0.0, 100.0), 2);
    }

    private static Dictionary<string, double> BuildFeatureVector(string text)
    {
        var vec = new Dictionary<string, double>(StringComparer.Ordinal);

        // Word unigrams (higher weight for semantic keyword overlap)
        var words = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        foreach (var w in words)
        {
            if (w.Length <= 1) continue;
            var key = "w:" + w;
            vec[key] = vec.GetValueOrDefault(key) + 2.0;
        }

        // Character 4-grams (captures morphological variants & partial word stems in AR/EN)
        var compact = text.Replace(" ", "_");
        if (compact.Length >= 4)
        {
            for (int i = 0; i <= compact.Length - 4; i++)
            {
                var gram = "g:" + compact.Substring(i, 4);
                vec[gram] = vec.GetValueOrDefault(gram) + 1.0;
            }
        }

        return vec;
    }

    private static double LevenshteinRatio(string a, string b)
    {
        int n = a.Length;
        int m = b.Length;
        if (n == 0 && m == 0) return 1.0;
        if (n == 0 || m == 0) return 0.0;

        var prev = new int[m + 1];
        var curr = new int[m + 1];
        for (int j = 0; j <= m; j++) prev[j] = j;

        for (int i = 1; i <= n; i++)
        {
            curr[0] = i;
            for (int j = 1; j <= m; j++)
            {
                int cost = a[i - 1] == b[j - 1] ? 0 : 1;
                curr[j] = Math.Min(
                    Math.Min(curr[j - 1] + 1, prev[j] + 1),
                    prev[j - 1] + cost);
            }
            (prev, curr) = (curr, prev);
        }

        int maxLen = Math.Max(n, m);
        return 1.0 - (double)prev[m] / maxLen;
    }
}
