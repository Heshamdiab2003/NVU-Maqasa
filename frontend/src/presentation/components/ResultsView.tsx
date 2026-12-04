import { useState } from "react";
import {
  CheckCircle,
  WarningCircle,
  XCircle,
  FloppyDisk,
  Info,
} from "@phosphor-icons/react";
import type {
  CatalogCourseDto,
  ComparisonResultDto,
  MatchResultRowDto,
} from "../../domain/entities/equivalency";

interface ResultsViewProps {
  comparison: ComparisonResultDto | null;
  catalogCourses: CatalogCourseDto[];
  reviewDecisions: Record<string, string>;
  manualOverrides: Record<string, number>;
  onDecisionChange: (studentRowId: string, decision: string) => void;
  onOverrideCatalog: (studentRowId: string, catalogCourseId: number | null) => void;
  onSaveCase?: (studentName: string, universityName: string) => Promise<void>;
  savingCase?: boolean;
  saveSuccessMessage?: string;
  hideSaveBox?: boolean;
}

export function ResultsView({
  comparison,
  catalogCourses,
  reviewDecisions,
  manualOverrides,
  onDecisionChange,
  onOverrideCatalog,
  onSaveCase,
  savingCase = false,
  saveSuccessMessage = "",
  hideSaveBox = false,
}: ResultsViewProps) {
  const [activeTab, setActiveTab] = useState<"matched" | "review" | "remaining">("matched");
  const [studentName, setStudentName] = useState("");
  const [universityName, setUniversityName] = useState("");

  if (!comparison) {
    return (
      <div className="rounded-2xl border border-ink/15 bg-white/70 p-8 text-center">
        <p className="text-base font-medium text-ink-soft">
          لا توجد نتائج مقارنة بعد. ارفع لائحة الطالب أو بيان الدرجات (أو حمّل ملفات العينة) لتظهر النتائج هنا تلقائياً.
        </p>
      </div>
    );
  }

  const { summary, matched, needsReview, notMatched, remainingCatalogCourses } = comparison;

  const renderRow = (row: MatchResultRowDto, showReviewDecision: boolean) => (
    <tr key={row.studentRowId} className="border-t border-ink/10 align-top hover:bg-paper/40">
      <td className="px-3 py-3">
        <div className="font-semibold text-ink">{row.studentCode || "—"}</div>
        <div className="text-sm text-ink-soft">{row.studentName}</div>
        <div className="mt-1 text-xs text-ink-soft/80">
          الساعات: {row.studentCreditHours ?? "غير محدد"} | التقدير: {row.studentGrade || "—"}
        </div>
      </td>
      <td className="px-3 py-3">
        {row.catalogCourseId ? (
          <div>
            <div className="font-semibold text-ink">
              {row.catalogCode} — {row.catalogNameEn}
            </div>
            <div className="text-xs text-ink-soft">
              {row.catalogSemester} | {row.catalogCreditHours} ساعات
              {row.catalogPrerequisites ? ` | المتطلب السابق: ${row.catalogPrerequisites}` : ""}
            </div>
          </div>
        ) : (
          <span className="text-sm text-ink-soft">لا يوجد مقابل في المستوى الأول</span>
        )}
        <div className="mt-2">
          <label className="block text-[11px] text-ink-soft mb-1">تعديل المقرر المقابل يدوياً:</label>
          <select
            className="w-full max-w-xs rounded-lg border border-ink/20 bg-white px-2 py-1 text-xs text-ink"
            value={manualOverrides[row.studentRowId] ?? row.catalogCourseId ?? ""}
            onChange={(e) => {
              const val = e.target.value;
              onOverrideCatalog(row.studentRowId, val ? Number(val) : null);
            }}
          >
            <option value="">— اختيار تلقائي —</option>
            {catalogCourses.map((c) => (
              <option key={c.id} value={c.id}>
                {c.code} — {c.nameEn} ({c.creditHours} س)
              </option>
            ))}
          </select>
        </div>
      </td>
      <td className="px-3 py-3 text-center">
        <span
          className={`inline-block rounded-full px-2.5 py-1 text-xs font-bold ${
            row.totalScore >= 80
              ? "bg-emerald-100 text-emerald-800"
              : row.totalScore >= 50
                ? "bg-amber-100 text-amber-800"
                : "bg-rose-100 text-rose-800"
          }`}
        >
          {row.totalScore.toFixed(1)}%
        </span>
        {row.note && (
          <div className="mt-1.5 text-xs text-amber-800 bg-amber-50 rounded px-2 py-1">
            {row.note}
          </div>
        )}
      </td>
      <td className="px-3 py-3 text-xs text-ink-soft">
        <div className="grid grid-cols-2 gap-x-3 gap-y-1">
          <span>الكود: {row.breakdown.codeScore}%</span>
          <span>الاسم: {row.breakdown.nameScore}%</span>
          <span>الوصف: {row.breakdown.descriptionScore}%</span>
          <span>
            الساعات: {row.breakdown.creditHoursScore}%
            {row.breakdown.hoursGapFlag && (
              <span className="mr-1 text-amber-700 font-semibold">(فارق ≥2)</span>
            )}
          </span>
        </div>
      </td>
      {showReviewDecision && (
        <td className="px-3 py-3">
          <select
            className="rounded-lg border border-ink/20 bg-white px-2.5 py-1.5 text-xs font-semibold text-ink"
            value={reviewDecisions[row.studentRowId] ?? row.reviewDecision}
            onChange={(e) => onDecisionChange(row.studentRowId, e.target.value)}
          >
            <option value="Pending">قيد المراجعة</option>
            <option value="Approved">موافقة على المعادلة</option>
            <option value="Rejected">رفض المعادلة</option>
          </select>
        </td>
      )}
    </tr>
  );

  return (
    <section className="space-y-5">
      {/* Notices */}
      {summary.preliminaryNoDescription && (
        <div className="flex items-center gap-2 rounded-xl border border-amber-300 bg-amber-50 px-4 py-3 text-sm text-amber-900">
          <Info size={20} className="shrink-0" />
          <span>المقارنة مبدئية لعدم توفر الوصف — تم إعادة توزيع الأوزان على الكود والاسم والساعات فقط.</span>
        </div>
      )}

      {summary.passFailUnknownNotice && (
        <div className="flex items-center gap-2 rounded-xl border border-sky-300 bg-sky-50 px-4 py-3 text-sm text-sky-900">
          <Info size={20} className="shrink-0" />
          <span>تم رفع لائحة الطالب فقط بدون بيان الدرجات؛ حالة النجاح أو الرسوب غير معروفة وتمت مقارنة جميع المقررات المدرجة.</span>
        </div>
      )}

      {/* Summary Hours Cards */}
      <div className="grid grid-cols-1 gap-4 sm:grid-cols-3">
        <div className="rounded-2xl border border-emerald-200 bg-emerald-50/70 p-4">
          <div className="flex items-center justify-between">
            <span className="text-sm font-medium text-emerald-900">الساعات المعادلة</span>
            <CheckCircle size={22} className="text-emerald-700" />
          </div>
          <div className="mt-2 text-2xl font-bold text-emerald-900">
            {summary.matchedHours} <span className="text-sm font-normal">من {summary.totalCatalogHours} ساعة</span>
          </div>
        </div>

        <div className="rounded-2xl border border-amber-200 bg-amber-50/70 p-4">
          <div className="flex items-center justify-between">
            <span className="text-sm font-medium text-amber-900">قيد مراجعة اللجنة</span>
            <WarningCircle size={22} className="text-amber-700" />
          </div>
          <div className="mt-2 text-2xl font-bold text-amber-900">
            {summary.pendingReviewHours} <span className="text-sm font-normal">ساعة</span>
          </div>
        </div>

        <div className="rounded-2xl border border-ink/15 bg-white/80 p-4">
          <div className="flex items-center justify-between">
            <span className="text-sm font-medium text-ink-soft">الساعات المتبقية للدراسة</span>
            <XCircle size={22} className="text-copper" />
          </div>
          <div className="mt-2 text-2xl font-bold text-ink">
            {summary.remainingHours} <span className="text-sm font-normal">ساعة</span>
          </div>
        </div>
      </div>

      {/* Tabs */}
      <div className="flex flex-wrap gap-2 border-b border-ink/15 pb-2">
        <button
          type="button"
          onClick={() => setActiveTab("matched")}
          className={`rounded-xl px-4 py-2 text-sm font-semibold transition ${
            activeTab === "matched"
              ? "bg-ink text-paper"
              : "bg-white/70 text-ink hover:bg-paper-deep"
          }`}
        >
          المطابقة ({matched.length})
        </button>
        <button
          type="button"
          onClick={() => setActiveTab("review")}
          className={`rounded-xl px-4 py-2 text-sm font-semibold transition ${
            activeTab === "review"
              ? "bg-copper text-white"
              : "bg-white/70 text-ink hover:bg-paper-deep"
          }`}
        >
          تحتاج مراجعة ({needsReview.length})
        </button>
        <button
          type="button"
          onClick={() => setActiveTab("remaining")}
          className={`rounded-xl px-4 py-2 text-sm font-semibold transition ${
            activeTab === "remaining"
              ? "bg-ink text-paper"
              : "bg-white/70 text-ink hover:bg-paper-deep"
          }`}
        >
          غير مطابقة ({notMatched.length}) والمتبقية ({remainingCatalogCourses.length})
        </button>
      </div>

      {/* Tab Content */}
      {activeTab === "matched" && (
        <div className="overflow-x-auto rounded-2xl border border-ink/15 bg-white/85">
          <table className="w-full text-right text-sm">
            <thead className="bg-paper-deep/70 text-xs font-bold text-ink">
              <tr>
                <th className="px-3 py-3">مقرر الطالب</th>
                <th className="px-3 py-3">مقرر الكلية المقابل</th>
                <th className="px-3 py-3 text-center">النسبة الكلية</th>
                <th className="px-3 py-3">تفصيل التقييم</th>
              </tr>
            </thead>
            <tbody>
              {matched.length === 0 ? (
                <tr>
                  <td colSpan={4} className="px-4 py-6 text-center text-ink-soft">
                    لا توجد مقررات مطابقة بنسبة ≥ 80%.
                  </td>
                </tr>
              ) : (
                matched.map((r) => renderRow(r, false))
              )}
            </tbody>
          </table>
        </div>
      )}

      {activeTab === "review" && (
        <div className="overflow-x-auto rounded-2xl border border-ink/15 bg-white/85">
          <table className="w-full text-right text-sm">
            <thead className="bg-paper-deep/70 text-xs font-bold text-ink">
              <tr>
                <th className="px-3 py-3">مقرر الطالب</th>
                <th className="px-3 py-3">أقرب مقرر في الكلية</th>
                <th className="px-3 py-3 text-center">النسبة الكلية</th>
                <th className="px-3 py-3">تفصيل التقييم</th>
                <th className="px-3 py-3">قرار اللجنة</th>
              </tr>
            </thead>
            <tbody>
              {needsReview.length === 0 ? (
                <tr>
                  <td colSpan={5} className="px-4 py-6 text-center text-ink-soft">
                    لا توجد مقررات في نطاق المراجعة (50% - 80%).
                  </td>
                </tr>
              ) : (
                needsReview.map((r) => renderRow(r, true))
              )}
            </tbody>
          </table>
        </div>
      )}

      {activeTab === "remaining" && (
        <div className="space-y-6">
          <div className="overflow-x-auto rounded-2xl border border-ink/15 bg-white/85">
            <div className="border-b border-ink/10 bg-paper-deep/50 px-4 py-2.5 text-sm font-bold text-ink">
              مقررات الطالب غير المطابقة في المستوى الأول ({notMatched.length})
            </div>
            <table className="w-full text-right text-sm">
              <thead className="bg-paper-deep/40 text-xs font-bold text-ink">
                <tr>
                  <th className="px-3 py-2.5">مقرر الطالب</th>
                  <th className="px-3 py-2.5">أقرب مرشح / تعديل يدوي</th>
                  <th className="px-3 py-2.5 text-center">النسبة</th>
                  <th className="px-3 py-2.5">التفصيل</th>
                </tr>
              </thead>
              <tbody>
                {notMatched.length === 0 ? (
                  <tr>
                    <td colSpan={4} className="px-4 py-6 text-center text-ink-soft">
                      لا توجد مقررات غير مطابقة.
                    </td>
                  </tr>
                ) : (
                  notMatched.map((r) => renderRow(r, false))
                )}
              </tbody>
            </table>
          </div>

          <div className="overflow-x-auto rounded-2xl border border-ink/15 bg-white/85">
            <div className="border-b border-ink/10 bg-paper-deep/50 px-4 py-2.5 text-sm font-bold text-ink">
              مقررات الكلية المتبقية على الطالب دراستها ({remainingCatalogCourses.length})
            </div>
            <table className="w-full text-right text-sm">
              <thead className="bg-paper-deep/40 text-xs font-bold text-ink">
                <tr>
                  <th className="px-3 py-2.5">الكود</th>
                  <th className="px-3 py-2.5">اسم المقرر</th>
                  <th className="px-3 py-2.5">الفصل</th>
                  <th className="px-3 py-2.5">الساعات المعتمدة</th>
                  <th className="px-3 py-2.5">المتطلب السابق</th>
                </tr>
              </thead>
              <tbody>
                {remainingCatalogCourses.map((c) => (
                  <tr key={c.id} className="border-t border-ink/10">
                    <td className="px-3 py-2.5 font-semibold">{c.code}</td>
                    <td className="px-3 py-2.5">{c.nameEn}</td>
                    <td className="px-3 py-2.5">{c.semester}</td>
                    <td className="px-3 py-2.5">{c.creditHours}</td>
                    <td className="px-3 py-2.5 text-ink-soft">{c.prerequisites || "—"}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </div>
      )}

      {/* Save / Submit Case Box */}
      {!hideSaveBox && onSaveCase && (
        <div className="rounded-2xl border-2 border-[#0B3553]/15 bg-white p-5 shadow-sm">
          <h3 className="text-sm font-extrabold text-[#0B3553] mb-3">
            إرسال طلب المقاصة إلى أدمن المقاصة للمراجعة والاعتماد
          </h3>
          <div className="flex flex-wrap items-end gap-3">
            <div className="flex-1 min-w-[180px]">
              <label className="block text-xs font-semibold text-slate-600 mb-1">اسم الطالب</label>
              <input
                type="text"
                value={studentName}
                onChange={(e) => setStudentName(e.target.value)}
                placeholder="مثال: أحمد محمد علي"
                className="w-full rounded-xl border border-slate-300 bg-slate-50 px-3 py-2 text-sm focus:border-[#0077C8] focus:bg-white focus:outline-none"
              />
            </div>
            <div className="flex-1 min-w-[180px]">
              <label className="block text-xs font-semibold text-slate-600 mb-1">الجامعة المحول منها</label>
              <input
                type="text"
                value={universityName}
                onChange={(e) => setUniversityName(e.target.value)}
                placeholder="مثال: جامعة القاهرة"
                className="w-full rounded-xl border border-slate-300 bg-slate-50 px-3 py-2 text-sm focus:border-[#0077C8] focus:bg-white focus:outline-none"
              />
            </div>
            <button
              type="button"
              disabled={savingCase}
              onClick={() => onSaveCase(studentName || "طالب بدون اسم", universityName || "غير محدد")}
              className="inline-flex items-center gap-2 rounded-xl bg-[#F58220] px-5 py-2.5 text-sm font-bold text-white shadow-sm hover:bg-[#D96B0D] transition disabled:opacity-50"
            >
              <FloppyDisk size={18} />
              {savingCase ? "جاري الإرسال..." : "إرسال الطلب للأدمن"}
            </button>
          </div>
          {saveSuccessMessage && (
            <p className="mt-2.5 text-xs font-bold text-emerald-700">{saveSuccessMessage}</p>
          )}
        </div>
      )}
    </section>
  );
}
