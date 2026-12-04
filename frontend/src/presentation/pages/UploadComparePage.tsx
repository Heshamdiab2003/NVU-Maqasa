import { useState } from "react";
import {
  FilePdf,
  Plus,
  Trash,
  Warning,
  Sparkle,
  LinkSimple,
  Table,
} from "@phosphor-icons/react";
import type {
  CatalogCourseDto,
  ColumnMappingDto,
  ComparisonResultDto,
  DocumentExtractionResultDto,
  ExtractedCourseRowDto,
  MergeResultDto,
} from "../../domain/entities/equivalency";
import { ResultsView } from "../components/ResultsView";

interface UploadComparePageProps {
  curriculumFile: File | null;
  transcriptFile: File | null;
  curriculumExtraction: DocumentExtractionResultDto | null;
  transcriptExtraction: DocumentExtractionResultDto | null;
  curriculumCourses: ExtractedCourseRowDto[];
  transcriptCourses: ExtractedCourseRowDto[];
  mergeResult: MergeResultDto | null;
  comparison: ComparisonResultDto | null;
  catalogCourses: CatalogCourseDto[];
  reviewDecisions: Record<string, string>;
  manualOverrides: Record<string, number>;
  uploadError: string;
  busy: boolean;
  savingCase: boolean;
  saveSuccessMessage: string;
  onUploadFile: (file: File, kind: "curriculum" | "transcript", mapping?: ColumnMappingDto) => Promise<void>;
  onLoadSample: () => Promise<void>;
  onUpdateCourses: (kind: "curriculum" | "transcript", rows: ExtractedCourseRowDto[]) => void;
  onManualMap: (kind: "curriculum" | "transcript", mapping: ColumnMappingDto) => Promise<void>;
  onDecisionChange: (studentRowId: string, decision: string) => void;
  onOverrideCatalog: (studentRowId: string, catalogCourseId: number | null) => void;
  onSaveCase: (studentName: string, universityName: string) => Promise<void>;
}

export function UploadComparePage({
  curriculumFile,
  transcriptFile,
  curriculumExtraction,
  transcriptExtraction,
  curriculumCourses,
  transcriptCourses,
  mergeResult,
  comparison,
  catalogCourses,
  reviewDecisions,
  manualOverrides,
  uploadError,
  busy,
  savingCase,
  saveSuccessMessage,
  onUploadFile,
  onLoadSample,
  onUpdateCourses,
  onManualMap,
  onDecisionChange,
  onOverrideCatalog,
  onSaveCase,
}: UploadComparePageProps) {
  const [manualMapA, setManualMapA] = useState<ColumnMappingDto>({
    codeCol: 0,
    nameCol: 1,
    creditHoursCol: 2,
    descriptionCol: 3,
    gradeCol: null,
  });
  const [manualMapB, setManualMapB] = useState<ColumnMappingDto>({
    codeCol: 0,
    nameCol: 1,
    creditHoursCol: 2,
    descriptionCol: null,
    gradeCol: 3,
  });

  const addEmptyRow = (kind: "curriculum" | "transcript") => {
    const newRow: ExtractedCourseRowDto = {
      rowId: `${kind}_manual_${Date.now()}`,
      code: "",
      name: "",
      creditHours: 3,
      description: "",
      grade: kind === "transcript" ? "C" : "",
      rawRowText: "",
      passStatus: kind === "transcript" ? "Passed" : "Unknown",
      excludeReason: "",
      includeDespiteExcluded: false,
      needsManualFix: false,
      linkedCurriculumRowId: "",
    };
    if (kind === "curriculum") onUpdateCourses("curriculum", [...curriculumCourses, newRow]);
    else onUpdateCourses("transcript", [...transcriptCourses, newRow]);
  };

  const updateRowField = (
    kind: "curriculum" | "transcript",
    idx: number,
    patch: Partial<ExtractedCourseRowDto>,
  ) => {
    const source = kind === "curriculum" ? curriculumCourses : transcriptCourses;
    const next = source.map((r, i) => (i === idx ? { ...r, ...patch } : r));
    onUpdateCourses(kind, next);
  };

  const deleteRow = (kind: "curriculum" | "transcript", idx: number) => {
    const source = kind === "curriculum" ? curriculumCourses : transcriptCourses;
    onUpdateCourses(
      kind,
      source.filter((_, i) => i !== idx),
    );
  };

  const renderColumnMapper = (
    kind: "curriculum" | "transcript",
    ext: DocumentExtractionResultDto | null,
    mapState: ColumnMappingDto,
    setMapState: (m: ColumnMappingDto) => void,
  ) => {
    if (!ext || ext.autoColumnsDetected || ext.rawHeaders.length === 0) return null;

    return (
      <div className="mt-3 rounded-xl border border-amber-300 bg-amber-50 p-3 space-y-2 text-xs">
        <div className="font-bold text-amber-900">تحديد الأعمدة يدوياً:</div>
        <div className="grid grid-cols-2 gap-2 sm:grid-cols-5">
          {(
            [
              ["codeCol", "الكود"],
              ["nameCol", "اسم المادة"],
              ["creditHoursCol", "الساعات"],
              ["descriptionCol", "الوصف"],
              ["gradeCol", "الدرجة"],
            ] as const
          ).map(([key, label]) => (
            <div key={key}>
              <label className="block mb-1 text-amber-950">{label}</label>
              <select
                className="w-full rounded-lg border border-amber-300 bg-white px-2 py-1"
                value={mapState[key] ?? ""}
                onChange={(e) =>
                  setMapState({
                    ...mapState,
                    [key]: e.target.value === "" ? null : Number(e.target.value),
                  })
                }
              >
                <option value="">— غير موجود —</option>
                {ext.rawHeaders.map((h, i) => (
                  <option key={i} value={i}>
                    {h || `عمود ${i + 1}`}
                  </option>
                ))}
              </select>
            </div>
          ))}
        </div>
        <button
          type="button"
          onClick={() => onManualMap(kind, mapState)}
          className="rounded-lg bg-copper px-3 py-1.5 font-semibold text-white"
        >
          تطبيق تعيين الأعمدة
        </button>
      </div>
    );
  };

  const renderEditableTable = (
    kind: "curriculum" | "transcript",
    rows: ExtractedCourseRowDto[],
    extraction: DocumentExtractionResultDto | null,
  ) => (
    <div className="mt-4 space-y-2">
      {extraction?.warnings.map((w, i) => (
        <div key={i} className="flex items-center gap-2 rounded-xl border border-amber-300 bg-amber-50 px-3 py-2 text-xs text-amber-900">
          <Warning size={16} className="shrink-0" />
          <span>{w}</span>
        </div>
      ))}

      {extraction && extraction.needsManualFixRows.length > 0 && (
        <div className="rounded-xl border border-rose-200 bg-rose-50 p-3 text-xs text-rose-900">
          <div className="font-bold mb-1">صفوف تعذر تحليلها تلقائياً (تحتاج مراجعة يدوية):</div>
          {extraction.needsManualFixRows.map((raw, i) => (
            <div key={i} className="truncate">• {raw}</div>
          ))}
        </div>
      )}

      {rows.length > 0 && (
        <div className="overflow-x-auto rounded-xl border border-ink/15 bg-white">
          <table className="w-full text-right text-xs">
            <thead className="bg-paper-deep/60 font-bold text-ink">
              <tr>
                <th className="px-2 py-2">الكود</th>
                <th className="px-2 py-2">اسم المادة</th>
                <th className="px-2 py-2 w-20">الساعات</th>
                {kind === "curriculum" ? (
                  <th className="px-2 py-2">الوصف</th>
                ) : (
                  <th className="px-2 py-2 w-28">الدرجة / الحالة</th>
                )}
                <th className="px-2 py-2 w-10">حذف</th>
              </tr>
            </thead>
            <tbody>
              {rows.map((r, idx) => (
                <tr key={r.rowId} className="border-t border-ink/10">
                  <td className="p-1.5">
                    <input
                      value={r.code}
                      onChange={(e) => updateRowField(kind, idx, { code: e.target.value })}
                      className="w-24 rounded border border-ink/15 px-2 py-1"
                    />
                  </td>
                  <td className="p-1.5">
                    <input
                      value={r.name}
                      onChange={(e) => updateRowField(kind, idx, { name: e.target.value })}
                      className="w-full min-w-[150px] rounded border border-ink/15 px-2 py-1"
                    />
                  </td>
                  <td className="p-1.5">
                    <input
                      type="number"
                      step="0.5"
                      value={r.creditHours ?? ""}
                      onChange={(e) =>
                        updateRowField(kind, idx, {
                          creditHours: e.target.value === "" ? null : Number(e.target.value),
                        })
                      }
                      className="w-16 rounded border border-ink/15 px-2 py-1"
                    />
                  </td>
                  {kind === "curriculum" ? (
                    <td className="p-1.5">
                      <input
                        value={r.description}
                        onChange={(e) => updateRowField(kind, idx, { description: e.target.value })}
                        className="w-full min-w-[220px] rounded border border-ink/15 px-2 py-1"
                      />
                    </td>
                  ) : (
                    <td className="p-1.5">
                      <input
                        value={r.grade}
                        onChange={(e) => updateRowField(kind, idx, { grade: e.target.value })}
                        className="w-20 rounded border border-ink/15 px-2 py-1"
                      />
                    </td>
                  )}
                  <td className="p-1.5 text-center">
                    <button
                      type="button"
                      onClick={() => deleteRow(kind, idx)}
                      className="rounded p-1 text-rose-600 hover:bg-rose-50"
                    >
                      <Trash size={15} />
                    </button>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </div>
  );

  return (
    <div className="space-y-6">
      {/* Header + Quick Sample Action */}
      <div className="flex flex-wrap items-center justify-between gap-3">
        <div>
          <h2 className="text-xl font-bold text-ink">رفع مستندات الطالب والمقارنة التلقائية</h2>
          <p className="text-sm text-ink-soft">
            ارفع لائحة الطالب و/أو بيان الدرجات (PDF, DOCX, XLSX) بحد أقصى 10 ميجابايت — تتم المقارنة فورياً مع أي تعديل.
          </p>
        </div>

        <button
          type="button"
          disabled={busy}
          onClick={onLoadSample}
          className="inline-flex items-center gap-2 rounded-xl bg-copper px-4 py-2.5 text-sm font-semibold text-white shadow-sm hover:bg-copper-deep transition disabled:opacity-50"
        >
          <Sparkle size={18} />
          {busy ? "جاري التحميل..." : "تحميل ملفات عينة تجريبية"}
        </button>
      </div>

      {uploadError && (
        <div className="rounded-xl border border-rose-300 bg-rose-50 px-4 py-3 text-sm text-rose-900">
          {uploadError}
        </div>
      )}

      {/* Two Upload Boxes */}
      <div className="grid grid-cols-1 gap-5 lg:grid-cols-2">
        {/* Box A: Curriculum */}
        <div className="rounded-2xl border border-ink/15 bg-white/80 p-5">
          <div className="flex items-center justify-between gap-2">
            <div>
              <h3 className="text-base font-bold text-ink">(أ) لائحة الطالب (توصيف المقررات)</h3>
              <p className="text-xs text-ink-soft">تُستخدم لاستخراج أسماء المقررات، الأكواد، الساعات، والأوصاف.</p>
            </div>
            <button
              type="button"
              onClick={() => addEmptyRow("curriculum")}
              className="inline-flex items-center gap-1 rounded-lg border border-ink/20 bg-white px-2.5 py-1.5 text-xs font-semibold hover:bg-paper-deep"
            >
              <Plus size={14} />
              إدخال يدوي
            </button>
          </div>

          <label className="mt-3 flex cursor-pointer flex-col items-center justify-center rounded-xl border-2 border-dashed border-ink/20 bg-paper/40 p-5 text-center hover:border-copper transition">
            <FilePdf size={28} className="text-copper" />
            <span className="mt-2 text-sm font-semibold text-ink">
              {curriculumFile ? curriculumFile.name : "اختر ملف لائحة الطالب (PDF / DOCX / XLSX)"}
            </span>
            <input
              type="file"
              accept=".pdf,.docx,.xlsx,.csv"
              className="hidden"
              onChange={(e) => {
                const file = e.target.files?.[0];
                if (file) void onUploadFile(file, "curriculum");
              }}
            />
          </label>

          {renderColumnMapper("curriculum", curriculumExtraction, manualMapA, setManualMapA)}
          {renderEditableTable("curriculum", curriculumCourses, curriculumExtraction)}
        </div>

        {/* Box B: Transcript */}
        <div className="rounded-2xl border border-ink/15 bg-white/80 p-5">
          <div className="flex items-center justify-between gap-2">
            <div>
              <h3 className="text-base font-bold text-ink">(ب) بيان درجات الطالب</h3>
              <p className="text-xs text-ink-soft">يُستخدم لتحديد المواد الناجح بها الطالب (D أو 60% فأعلى).</p>
            </div>
            <button
              type="button"
              onClick={() => addEmptyRow("transcript")}
              className="inline-flex items-center gap-1 rounded-lg border border-ink/20 bg-white px-2.5 py-1.5 text-xs font-semibold hover:bg-paper-deep"
            >
              <Plus size={14} />
              إدخال يدوي
            </button>
          </div>

          <label className="mt-3 flex cursor-pointer flex-col items-center justify-center rounded-xl border-2 border-dashed border-ink/20 bg-paper/40 p-5 text-center hover:border-copper transition">
            <Table size={28} className="text-sage" />
            <span className="mt-2 text-sm font-semibold text-ink">
              {transcriptFile ? transcriptFile.name : "اختر ملف بيان الدرجات (PDF / DOCX / XLSX)"}
            </span>
            <input
              type="file"
              accept=".pdf,.docx,.xlsx,.csv"
              className="hidden"
              onChange={(e) => {
                const file = e.target.files?.[0];
                if (file) void onUploadFile(file, "transcript");
              }}
            />
          </label>

          {renderColumnMapper("transcript", transcriptExtraction, manualMapB, setManualMapB)}
          {renderEditableTable("transcript", transcriptCourses, transcriptExtraction)}
        </div>
      </div>

      {/* Merge & Excluded Courses Section */}
      {mergeResult && (mergeResult.needsManualLinking.length > 0 || mergeResult.excludedCourses.length > 0) && (
        <div className="grid grid-cols-1 gap-5 lg:grid-cols-2">
          {mergeResult.needsManualLinking.length > 0 && (
            <div className="rounded-2xl border border-amber-300 bg-amber-50/70 p-4 space-y-3">
              <h3 className="flex items-center gap-2 text-sm font-bold text-amber-900">
                <LinkSimple size={18} />
                مقررات في بيان الدرجات تحتاج ربط يدوي باللائحة ({mergeResult.needsManualLinking.length})
              </h3>
              <div className="space-y-2">
                {mergeResult.needsManualLinking.map((t) => (
                  <div key={t.rowId} className="flex flex-wrap items-center justify-between gap-2 rounded-xl bg-white p-2.5 text-xs border border-amber-200">
                    <div>
                      <strong>{t.code}</strong> — {t.name}
                    </div>
                    <select
                      className="rounded-lg border border-ink/20 px-2 py-1"
                      value={t.linkedCurriculumRowId}
                      onChange={(e) => {
                        const idx = transcriptCourses.findIndex((x) => x.rowId === t.rowId);
                        if (idx >= 0) updateRowField("transcript", idx, { linkedCurriculumRowId: e.target.value });
                      }}
                    >
                      <option value="">— اختر مقرر من اللائحة —</option>
                      {curriculumCourses.map((c) => (
                        <option key={c.rowId} value={c.rowId}>
                          {c.code} — {c.name}
                        </option>
                      ))}
                    </select>
                  </div>
                ))}
              </div>
            </div>
          )}

          {mergeResult.excludedCourses.length > 0 && (
            <div className="rounded-2xl border border-ink/15 bg-white/80 p-4 space-y-3">
              <h3 className="text-sm font-bold text-ink">
                المقررات المستبعدة من المقارنة ({mergeResult.excludedCourses.length})
              </h3>
              <div className="space-y-2">
                {mergeResult.excludedCourses.map((ex) => {
                  const idx = transcriptCourses.findIndex((x) => x.rowId === ex.rowId);
                  return (
                    <div key={ex.rowId} className="flex flex-wrap items-center justify-between gap-2 rounded-xl border border-ink/10 bg-paper/40 p-2.5 text-xs">
                      <div>
                        <strong>{ex.code}</strong> — {ex.name}{" "}
                        <span className="text-rose-700 font-semibold">({ex.excludeReason || ex.grade})</span>
                      </div>
                      {idx >= 0 && (
                        <label className="inline-flex items-center gap-1.5 cursor-pointer">
                          <input
                            type="checkbox"
                            checked={ex.includeDespiteExcluded}
                            onChange={(e) =>
                              updateRowField("transcript", idx, { includeDespiteExcluded: e.target.checked })
                            }
                          />
                          <span>تضمين في المقارنة</span>
                        </label>
                      )}
                    </div>
                  );
                })}
              </div>
            </div>
          )}
        </div>
      )}

      {/* Results right under upload boxes */}
      <div className="pt-2">
        <h2 className="text-lg font-bold text-ink mb-3">نتائج المقارنة الفورية</h2>
        <ResultsView
          comparison={comparison}
          catalogCourses={catalogCourses}
          reviewDecisions={reviewDecisions}
          manualOverrides={manualOverrides}
          onDecisionChange={onDecisionChange}
          onOverrideCatalog={onOverrideCatalog}
          onSaveCase={onSaveCase}
          savingCase={savingCase}
          saveSuccessMessage={saveSuccessMessage}
        />
      </div>
    </div>
  );
}
