using System.Globalization;
using System.Text;
using ClosedXML.Excel;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using Maqasa.Application.Common.Options;
using Maqasa.Application.Equivalency.Dtos;
using Maqasa.Application.Equivalency.Services;
using Microsoft.Extensions.Options;
using UglyToad.PdfPig;
using UglyToad.PdfPig.Content;

namespace Maqasa.Infrastructure.Services;

public sealed class DocumentExtractor(
    INormalizationService normalizer,
    IOptions<EquivalencyConfig> options) : IDocumentExtractor
{
    private static readonly string[] AllowedExtensions = [".pdf", ".docx", ".xlsx", ".csv"];

    private static readonly string[] CodeHeaders = ["code", "course code", "subject code", "كود", "الكود", "رمز الماده", "رمز المقرر", "كود الماده"];
    private static readonly string[] NameHeaders = ["course name", "name", "course title", "title", "subject", "اسم الماده", "اسم المقرر", "الماده", "المقرر"];
    private static readonly string[] HoursHeaders = ["credit hours", "credits", "hours", "cr", "ch", "الساعات", "الساعات المعتمده", "عدد الساعات", "ساعات"];
    private static readonly string[] DescHeaders = ["description", "syllabus", "course description", "الوصف", "وصف الماده", "توصيف المقرر", "التوصيف"];
    private static readonly string[] GradeHeaders = ["grade", "mark", "score", "result", "الدرجه", "التقدير", "النتيجه", "التقييم"];

    public async Task<DocumentExtractionResultDto> ExtractAsync(
        Stream fileStream,
        string fileName,
        long fileSizeBytes,
        string documentKind,
        ColumnMappingDto? manualMapping = null,
        CancellationToken ct = default)
    {
        var ext = Path.GetExtension(fileName ?? string.Empty).ToLowerInvariant();
        if (!AllowedExtensions.Contains(ext))
        {
            return Failure($"نوع الملف غير مدعوم ({ext}). الصيغ المسموحة: PDF, DOCX, XLSX, CSV.");
        }

        long maxBytes = options.Value.MaxFileSizeMb * 1024L * 1024L;
        if (fileSizeBytes <= 0)
        {
            return Failure("الملف المرفوع فارغ.");
        }

        if (fileSizeBytes > maxBytes)
        {
            return Failure($"حجم الملف يتجاوز الحد الأقصى المسموح ({options.Value.MaxFileSizeMb} ميجابايت).");
        }

        using var ms = new MemoryStream();
        await fileStream.CopyToAsync(ms, ct);
        ms.Position = 0;

        if (ms.Length == 0)
        {
            return Failure("الملف المرفوع فارغ.");
        }

        try
        {
            var warnings = new List<string>();
            bool isScannedPdf = false;
            bool hasReversedArabic = false;
            List<List<string>> tableRows;

            switch (ext)
            {
                case ".xlsx":
                    tableRows = ExtractFromXlsx(ms);
                    break;
                case ".csv":
                    tableRows = ExtractFromCsv(ms);
                    break;
                case ".docx":
                    tableRows = ExtractFromDocx(ms);
                    break;
                case ".pdf":
                    (tableRows, isScannedPdf, hasReversedArabic) = ExtractFromPdf(ms, warnings);
                    break;
                default:
                    return Failure("نوع الملف غير مدعوم.");
            }

            if (isScannedPdf)
            {
                warnings.Add("تم اكتشاف ملف PDF ممسوح ضوئياً (صورة). جودة القراءة منخفضة، يرجى مراجعة البيانات أو استخدام الإدخال اليدوي.");
            }

            if (hasReversedArabic)
            {
                warnings.Add("تم رصد نص عربي قد يكون معكوساً أو متقطعاً في الملف. يرجى مراجعة الأسماء المستخرجة.");
            }

            if (tableRows.Count == 0)
            {
                return new DocumentExtractionResultDto(
                    Success: true,
                    ErrorMessage: string.Empty,
                    IsScannedPdf: isScannedPdf,
                    HasReversedArabic: hasReversedArabic,
                    AutoColumnsDetected: false,
                    Warnings: warnings.Count > 0 ? warnings : ["لم يتم العثور على صفوف جدولية في الملف. يمكنك استخدام الإدخال اليدوي."],
                    RawHeaders: [],
                    RawRows: [],
                    DetectedMapping: null,
                    Courses: [],
                    NeedsManualFixRows: []);
            }

            // First row as headers if it looks like a header, otherwise synthesize Column 1..N
            var rawHeaders = tableRows[0];
            var dataRows = tableRows.Skip(1).ToList();

            var mapping = manualMapping ?? DetectColumns(rawHeaders);
            bool autoDetected = manualMapping is not null || (mapping.NameCol.HasValue || mapping.CodeCol.HasValue);

            if (!autoDetected)
            {
                warnings.Add("لم يتم التعرف تلقائياً على أسماء الأعمدة. يرجى تحديد الأعمدة يدوياً من القوائم.");
                return new DocumentExtractionResultDto(
                    Success: true,
                    ErrorMessage: string.Empty,
                    IsScannedPdf: isScannedPdf,
                    HasReversedArabic: hasReversedArabic,
                    AutoColumnsDetected: false,
                    Warnings: warnings,
                    RawHeaders: rawHeaders,
                    RawRows: dataRows.Select(r => (IReadOnlyList<string>)r).ToList(),
                    DetectedMapping: mapping,
                    Courses: [],
                    NeedsManualFixRows: []);
            }

            var courses = new List<ExtractedCourseRowDto>();
            var needsManualFix = new List<string>();

            for (int i = 0; i < dataRows.Count; i++)
            {
                var row = dataRows[i];
                var joined = string.Join(" | ", row.Where(c => !string.IsNullOrWhiteSpace(c)));
                if (string.IsNullOrWhiteSpace(joined)) continue;

                // Skip repeated header rows that may have survived merging
                if (IsRepeatedHeader(row, rawHeaders)) continue;

                string code = GetCell(row, mapping.CodeCol);
                string name = GetCell(row, mapping.NameCol);
                string hoursStr = GetCell(row, mapping.CreditHoursCol);
                string desc = GetCell(row, mapping.DescriptionCol);
                string grade = GetCell(row, mapping.GradeCol);

                if (string.IsNullOrWhiteSpace(name) && string.IsNullOrWhiteSpace(code))
                {
                    needsManualFix.Add(joined);
                    continue;
                }

                double? hours = ParseHours(hoursStr);
                bool rowNeedsFix = string.IsNullOrWhiteSpace(name) || (!string.IsNullOrWhiteSpace(hoursStr) && !hours.HasValue);

                var eval = documentKind == "transcript"
                    ? normalizer.EvaluateGrade(grade, options.Value.PassingMinPercent)
                    : new GradeEvaluationResult("Unknown", string.Empty);

                courses.Add(new ExtractedCourseRowDto(
                    RowId: $"{documentKind}_{i + 1}_{Guid.NewGuid():N}"[..16],
                    Code: code.Trim(),
                    Name: name.Trim(),
                    CreditHours: hours,
                    Description: desc.Trim(),
                    Grade: grade.Trim(),
                    RawRowText: joined,
                    PassStatus: eval.Status,
                    ExcludeReason: eval.Reason,
                    NeedsManualFix: rowNeedsFix));
            }

            return new DocumentExtractionResultDto(
                Success: true,
                ErrorMessage: string.Empty,
                IsScannedPdf: isScannedPdf,
                HasReversedArabic: hasReversedArabic,
                AutoColumnsDetected: autoDetected,
                Warnings: warnings,
                RawHeaders: rawHeaders,
                RawRows: dataRows.Select(r => (IReadOnlyList<string>)r).ToList(),
                DetectedMapping: mapping,
                Courses: courses,
                NeedsManualFixRows: needsManualFix);
        }
        catch (Exception)
        {
            return Failure("تعذر قراءة الملف. قد يكون الملف تالفاً أو محمياً بكلمة مرور.");
        }
    }

    public ColumnMappingDto DetectColumns(IReadOnlyList<string> headers)
    {
        int? codeCol = null, nameCol = null, hoursCol = null, descCol = null, gradeCol = null;

        for (int i = 0; i < headers.Count; i++)
        {
            var h = normalizer.NormalizeText(headers[i]);
            if (string.IsNullOrWhiteSpace(h)) continue;

            if (!codeCol.HasValue && MatchesAny(h, CodeHeaders)) codeCol = i;
            else if (!nameCol.HasValue && MatchesAny(h, NameHeaders)) nameCol = i;
            else if (!hoursCol.HasValue && MatchesAny(h, HoursHeaders)) hoursCol = i;
            else if (!descCol.HasValue && MatchesAny(h, DescHeaders)) descCol = i;
            else if (!gradeCol.HasValue && MatchesAny(h, GradeHeaders)) gradeCol = i;
        }

        return new ColumnMappingDto(codeCol, nameCol, hoursCol, descCol, gradeCol);
    }

    private static bool MatchesAny(string normalizedHeader, string[] candidates) =>
        candidates.Any(c => normalizedHeader == c || normalizedHeader.Contains(c, StringComparison.Ordinal));

    private static List<List<string>> ExtractFromXlsx(MemoryStream ms)
    {
        using var wb = new XLWorkbook(ms);
        var ws = wb.Worksheets.FirstOrDefault();
        if (ws is null) return [];

        var used = ws.RangeUsed();
        if (used is null) return [];

        var result = new List<List<string>>();
        foreach (var row in used.RowsUsed())
        {
            var cells = row.Cells(1, used.ColumnCount()).Select(c => c.GetString().Trim()).ToList();
            if (cells.Any(c => !string.IsNullOrWhiteSpace(c)))
                result.Add(cells);
        }
        return result;
    }

    private static List<List<string>> ExtractFromCsv(MemoryStream ms)
    {
        using var reader = new StreamReader(ms, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
        var result = new List<List<string>>();
        while (!reader.EndOfStream)
        {
            var line = reader.ReadLine();
            if (string.IsNullOrWhiteSpace(line)) continue;
            result.Add(ParseCsvLine(line));
        }
        return result;
    }

    private static List<string> ParseCsvLine(string line)
    {
        var cells = new List<string>();
        var current = new StringBuilder();
        bool inQuotes = false;

        for (int i = 0; i < line.Length; i++)
        {
            char ch = line[i];
            if (ch == '"')
            {
                if (inQuotes && i + 1 < line.Length && line[i + 1] == '"')
                {
                    current.Append('"');
                    i++;
                }
                else
                {
                    inQuotes = !inQuotes;
                }
            }
            else if (ch == ',' && !inQuotes)
            {
                cells.Add(current.ToString().Trim());
                current.Clear();
            }
            else
            {
                current.Append(ch);
            }
        }
        cells.Add(current.ToString().Trim());
        return cells;
    }

    private static List<List<string>> ExtractFromDocx(MemoryStream ms)
    {
        using var doc = WordprocessingDocument.Open(ms, false);
        var body = doc.MainDocumentPart?.Document?.Body;
        if (body is null) return [];

        var allRows = new List<List<string>>();
        foreach (var table in body.Elements<Table>())
        {
            foreach (var tr in table.Elements<TableRow>())
            {
                var rowCells = tr.Elements<TableCell>()
                    .Select(tc => string.Join(" ", tc.Elements<Paragraph>().Select(p => p.InnerText)).Trim())
                    .ToList();

                if (rowCells.Any(c => !string.IsNullOrWhiteSpace(c)))
                    allRows.Add(rowCells);
            }
        }

        if (allRows.Count > 0) return allRows;

        // Fallback to paragraphs if no tables exist
        var lines = body.Elements<Paragraph>()
            .Select(p => p.InnerText.Trim())
            .Where(t => !string.IsNullOrWhiteSpace(t))
            .Select(t => t.Split(['|', '\t'], StringSplitOptions.TrimEntries).ToList())
            .Where(r => r.Count > 1)
            .ToList();

        return lines;
    }

    private (List<List<string>> Rows, bool IsScanned, bool HasReversedArabic) ExtractFromPdf(
        MemoryStream ms,
        List<string> warnings)
    {
        using var pdf = PdfDocument.Open(ms);
        int totalChars = 0;
        int totalImages = 0;
        bool hasReversed = false;

        var allPageRows = new List<List<string>>();
        double[]? columnAnchors = null;

        foreach (var page in pdf.GetPages())
        {
            var words = page.GetWords().ToList();
            totalChars += words.Sum(w => w.Text.Length);
            totalImages += page.GetImages().Count();

            foreach (var w in words)
            {
                if (normalizer.ContainsSuspiciousReversedArabic(w.Text))
                {
                    hasReversed = true;
                    break;
                }
            }

            if (words.Count == 0) continue;

            // Group words into horizontal lines by Bottom Y coordinate (within 3.5pt tolerance)
            var lines = new List<List<Word>>();
            foreach (var word in words.OrderByDescending(w => w.BoundingBox.Bottom).ThenBy(w => w.BoundingBox.Left))
            {
                var targetLine = lines.LastOrDefault(l => Math.Abs(l[0].BoundingBox.Bottom - word.BoundingBox.Bottom) <= 3.5);
                if (targetLine is null)
                    lines.Add([word]);
                else
                    targetLine.Add(word);
            }

            foreach (var line in lines)
                line.Sort((a, b) => a.BoundingBox.Left.CompareTo(b.BoundingBox.Left));

            // Detect column anchors from the header line if not yet established
            if (columnAnchors is null)
            {
                foreach (var line in lines)
                {
                    var clusters = ClusterWordsIntoCells(line, gapThreshold: 14.0);
                    if (clusters.Count >= 3)
                    {
                        var headerTexts = clusters.Select(c => c.Text).ToList();
                        var probe = DetectColumns(headerTexts);
                        if (probe.NameCol.HasValue || probe.CodeCol.HasValue)
                        {
                            columnAnchors = clusters.Select(c => c.Left).ToArray();
                            break;
                        }
                    }
                }
            }

            foreach (var line in lines)
            {
                List<string> rowCells;
                if (columnAnchors is not null && columnAnchors.Length >= 2)
                {
                    rowCells = AssignLineToAnchors(line, columnAnchors);
                }
                else
                {
                    rowCells = ClusterWordsIntoCells(line, gapThreshold: 14.0).Select(c => c.Text).ToList();
                }

                if (rowCells.Any(c => !string.IsNullOrWhiteSpace(c)))
                {
                    // Merge multi-line wrapped cells into previous row when Code & Hours & Grade are empty
                    if (allPageRows.Count > 1 &&
                        columnAnchors is not null &&
                        string.IsNullOrWhiteSpace(rowCells[0]) &&
                        rowCells.Count(c => !string.IsNullOrWhiteSpace(c)) == 1)
                    {
                        var prev = allPageRows[^1];
                        for (int c = 0; c < Math.Min(prev.Count, rowCells.Count); c++)
                        {
                            if (!string.IsNullOrWhiteSpace(rowCells[c]))
                                prev[c] = (prev[c] + " " + rowCells[c]).Trim();
                        }
                    }
                    else
                    {
                        allPageRows.Add(rowCells);
                    }
                }
            }
        }

        // Skip title/banner lines before the detected header row
        if (allPageRows.Count > 1)
        {
            int headerIdx = allPageRows.FindIndex(r =>
            {
                var probe = DetectColumns(r);
                return probe.NameCol.HasValue || probe.CodeCol.HasValue;
            });
            if (headerIdx > 0)
                allPageRows = allPageRows.Skip(headerIdx).ToList();
        }

        bool isScanned = totalChars < 30 && totalImages > 0;
        if (totalChars >= 30 && allPageRows.Count == 0)
            warnings.Add("تم استخراج نص من ملف PDF ولكن لم يتم التعرف على بنية جدولية واضحة.");

        return (allPageRows, isScanned, hasReversed);
    }

    private static List<(double Left, string Text)> ClusterWordsIntoCells(List<Word> line, double gapThreshold)
    {
        var cells = new List<(double Left, string Text)>();
        if (line.Count == 0) return cells;

        double currentLeft = line[0].BoundingBox.Left;
        double prevRight = line[0].BoundingBox.Right;
        var sb = new StringBuilder(line[0].Text);

        for (int i = 1; i < line.Count; i++)
        {
            var w = line[i];
            double gap = w.BoundingBox.Left - prevRight;
            if (gap > gapThreshold)
            {
                cells.Add((currentLeft, sb.ToString().Trim()));
                sb.Clear();
                currentLeft = w.BoundingBox.Left;
            }
            else
            {
                sb.Append(' ');
            }
            sb.Append(w.Text);
            prevRight = Math.Max(prevRight, w.BoundingBox.Right);
        }

        cells.Add((currentLeft, sb.ToString().Trim()));
        return cells;
    }

    private static List<string> AssignLineToAnchors(List<Word> line, double[] anchors)
    {
        var buckets = new StringBuilder[anchors.Length];
        for (int i = 0; i < anchors.Length; i++) buckets[i] = new StringBuilder();

        foreach (var word in line)
        {
            double x = word.BoundingBox.Left;
            int bestIdx = 0;
            for (int i = 1; i < anchors.Length; i++)
            {
                if (x >= anchors[i] - 12.0)
                    bestIdx = i;
            }
            if (buckets[bestIdx].Length > 0) buckets[bestIdx].Append(' ');
            buckets[bestIdx].Append(word.Text);
        }

        return buckets.Select(b => b.ToString().Trim()).ToList();
    }

    private static bool IsRepeatedHeader(IReadOnlyList<string> row, IReadOnlyList<string> header)
    {
        if (row.Count == 0 || header.Count == 0) return false;
        int matches = 0;
        int compared = Math.Min(row.Count, header.Count);
        for (int i = 0; i < compared; i++)
        {
            if (!string.IsNullOrWhiteSpace(row[i]) &&
                string.Equals(row[i].Trim(), header[i].Trim(), StringComparison.OrdinalIgnoreCase))
            {
                matches++;
            }
        }
        return matches >= Math.Max(2, compared / 2);
    }

    private static string GetCell(IReadOnlyList<string> row, int? col) =>
        col.HasValue && col.Value >= 0 && col.Value < row.Count ? row[col.Value] : string.Empty;

    private static double? ParseHours(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        var cleaned = raw.Trim();
        return double.TryParse(cleaned, NumberStyles.Float, CultureInfo.InvariantCulture, out var val) ? val : null;
    }

    private static DocumentExtractionResultDto Failure(string error) =>
        new(false, error, false, false, false, [], [], [], null, [], []);
}
