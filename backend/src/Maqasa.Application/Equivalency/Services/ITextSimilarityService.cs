namespace Maqasa.Application.Equivalency.Services;

/// <summary>
/// Swappable text similarity abstraction.
/// Default implementation uses TF-IDF with character n-grams + word tokens,
/// and can be swapped for an embedding service later without changing the matcher.
/// </summary>
public interface ITextSimilarityService
{
    double ComputeNameSimilarity(string normalizedA, string normalizedB);
    double ComputeDescriptionSimilarity(string normalizedA, string normalizedB);
}
