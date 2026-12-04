using Maqasa.Application.Equivalency.Dtos;

namespace Maqasa.Application.Equivalency.Services;

public interface IDocumentExtractor
{
    Task<DocumentExtractionResultDto> ExtractAsync(
        Stream fileStream,
        string fileName,
        long fileSizeBytes,
        string documentKind, // "curriculum" | "transcript"
        ColumnMappingDto? manualMapping = null,
        CancellationToken ct = default);
}
