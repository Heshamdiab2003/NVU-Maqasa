import { useEffect, useState } from "react";
import {
  ClipboardText,
  CheckCircle,
  XCircle,
  Clock,
  ArrowRight,
  FloppyDisk,
  WarningCircle,
} from "@phosphor-icons/react";
import { equivalencyApi } from "../../infrastructure/repositories/equivalency-api";
import type {
  CatalogCourseDto,
  EquivalencyCaseDetailDto,
  SavedCaseDto,
  UserRole,
} from "../../domain/entities/equivalency";
import { ResultsView } from "../components/ResultsView";

interface RequestsPageProps {
  userRole: UserRole;
  catalogCourses: CatalogCourseDto[];
}

const statusMeta: Record<string, { label: string; badge: string }> = {
  PendingReview: { label: "قيد مراجعة الأدمن", badge: "bg-amber-100 text-amber-800 border-amber-200" },
  Approved: { label: "معتمد", badge: "bg-emerald-100 text-emerald-800 border-emerald-200" },
  Rejected: { label: "مرفوض", badge: "bg-rose-100 text-rose-800 border-rose-200" },
  NeedsRevision: { label: "يحتاج تعديل", badge: "bg-sky-100 text-sky-800 border-sky-200" },
};

export function RequestsPage({ userRole, catalogCourses }: RequestsPageProps) {
  const [filter, setFilter] = useState("All");
  const [cases, setCases] = useState<SavedCaseDto[]>([]);
  const [selected, setSelected] = useState<EquivalencyCaseDetailDto | null>(null);
  const [adminNotes, setAdminNotes] = useState("");
  const [decisions, setDecisions] = useState<Record<string, string>>({});
  const [overrides, setOverrides] = useState<Record<string, number>>({});
  const [loading, setLoading] = useState(true);
  const [savingReview, setSavingReview] = useState(false);
  const [message, setMessage] = useState("");

  const loadCases = async (statusFilter = filter) => {
    try {
      setLoading(true);
      const data = await equivalencyApi.getCases(statusFilter);
      setCases(data);
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    void loadCases(filter);
  }, [filter]);

  const openCase = async (id: number) => {
    setMessage("");
    const detail = await equivalencyApi.getCaseDetail(id);
    setSelected(detail);
    setAdminNotes(detail.adminNotes || "");
    setDecisions(detail.reviewDecisions || {});
    setOverrides(detail.manualCatalogOverrides || {});
  };

  const handleReviewSubmit = async (newStatus: string) => {
    if (!selected) return;
    try {
      setSavingReview(true);
      setMessage("");
      const updated = await equivalencyApi.reviewCase(selected.id, {
        status: newStatus,
        adminNotes,
        reviewDecisions: decisions,
        manualCatalogOverrides: overrides,
      });
      setSelected(updated);
      setMessage("تم حفظ مراجعة الطلب وتحديث حالته بنجاح.");
      await loadCases(filter);
    } finally {
      setSavingReview(false);
    }
  };

  const handleDecisionChange = async (studentRowId: string, decision: string) => {
    const next = { ...decisions, [studentRowId]: decision };
    setDecisions(next);
    if (selected) {
      const recomputed = await equivalencyApi.compareDocuments(
        selected.curriculumCourses,
        selected.transcriptCourses,
        next,
        overrides,
      );
      setSelected({ ...selected, comparison: recomputed, reviewDecisions: next });
    }
  };

  const handleOverrideCatalog = async (studentRowId: string, catalogCourseId: number | null) => {
    const next = { ...overrides };
    if (catalogCourseId === null) delete next[studentRowId];
    else next[studentRowId] = catalogCourseId;
    setOverrides(next);
    if (selected) {
      const recomputed = await equivalencyApi.compareDocuments(
        selected.curriculumCourses,
        selected.transcriptCourses,
        decisions,
        next,
      );
      setSelected({ ...selected, comparison: recomputed, manualCatalogOverrides: next });
    }
  };

  if (selected) {
    const meta = statusMeta[selected.status] ?? statusMeta.PendingReview;
    return (
      <div className="space-y-5">
        <div className="flex flex-wrap items-center justify-between gap-3">
          <button
            type="button"
            onClick={() => setSelected(null)}
            className="inline-flex items-center gap-2 rounded-xl border border-slate-300 bg-white px-4 py-2 text-sm font-bold text-[#0B3553] hover:bg-slate-50"
          >
            <ArrowRight size={18} />
            العودة لقائمة الطلبات
          </button>

          <span className={`rounded-full border px-3.5 py-1 text-xs font-bold ${meta.badge}`}>
            {meta.label}
          </span>
        </div>

        {/* Request Header Card */}
        <div className="rounded-2xl border border-slate-200 bg-white p-5 shadow-sm">
          <div className="grid grid-cols-1 gap-4 sm:grid-cols-4 text-sm">
            <div>
              <div className="text-xs text-slate-500">رقم الطلب / الطالب</div>
              <div className="font-bold text-[#0B3553]">#{selected.id} — {selected.studentName}</div>
            </div>
            <div>
              <div className="text-xs text-slate-500">الجامعة المحول منها</div>
              <div className="font-semibold text-slate-800">{selected.universityName}</div>
            </div>
            <div>
              <div className="text-xs text-slate-500">مقدم الطلب</div>
              <div className="font-semibold text-slate-800">{selected.submittedByName || "—"}</div>
            </div>
            <div>
              <div className="text-xs text-slate-500">آخر مراجعة</div>
              <div className="font-semibold text-slate-800">
                {selected.reviewedByName ? `${selected.reviewedByName}` : "لم يُراجع بعد"}
              </div>
            </div>
          </div>

          {selected.adminNotes && userRole !== "Admin" && (
            <div className="mt-4 rounded-xl border border-sky-200 bg-sky-50 px-4 py-3 text-xs text-sky-900">
              <strong>ملاحظات أدمن المقاصة:</strong> {selected.adminNotes}
            </div>
          )}
        </div>

        {/* Admin Review Controls */}
        {userRole === "Admin" && (
          <div className="rounded-2xl border-2 border-[#0B3553]/20 bg-white p-5 shadow-sm space-y-4">
            <h3 className="text-base font-extrabold text-[#0B3553]">لوحة قرار أدمن المقاصة</h3>
            <div>
              <label className="block text-xs font-bold text-slate-600 mb-1.5">ملاحظات الأدمن على الطلب</label>
              <textarea
                rows={2}
                value={adminNotes}
                onChange={(e) => setAdminNotes(e.target.value)}
                placeholder="أضف ملاحظات اللجنة أو سبب الاعتماد / الرفض..."
                className="w-full rounded-xl border border-slate-300 bg-slate-50 px-3.5 py-2 text-sm focus:border-[#0077C8] focus:bg-white focus:outline-none"
              />
            </div>

            <div className="flex flex-wrap gap-2.5">
              <button
                type="button"
                disabled={savingReview}
                onClick={() => void handleReviewSubmit("Approved")}
                className="inline-flex items-center gap-2 rounded-xl bg-emerald-600 px-4 py-2.5 text-sm font-bold text-white hover:bg-emerald-700 disabled:opacity-50"
              >
                <CheckCircle size={18} />
                اعتماد الطلب نهائياً
              </button>
              <button
                type="button"
                disabled={savingReview}
                onClick={() => void handleReviewSubmit("NeedsRevision")}
                className="inline-flex items-center gap-2 rounded-xl bg-[#0077C8] px-4 py-2.5 text-sm font-bold text-white hover:bg-[#005FA3] disabled:opacity-50"
              >
                <WarningCircle size={18} />
                إرجاع للتعديل
              </button>
              <button
                type="button"
                disabled={savingReview}
                onClick={() => void handleReviewSubmit("Rejected")}
                className="inline-flex items-center gap-2 rounded-xl bg-rose-600 px-4 py-2.5 text-sm font-bold text-white hover:bg-rose-700 disabled:opacity-50"
              >
                <XCircle size={18} />
                رفض الطلب
              </button>
              <button
                type="button"
                disabled={savingReview}
                onClick={() => void handleReviewSubmit(selected.status)}
                className="inline-flex items-center gap-2 rounded-xl border border-slate-300 bg-white px-4 py-2.5 text-sm font-bold text-[#0B3553] hover:bg-slate-50 disabled:opacity-50"
              >
                <FloppyDisk size={18} />
                حفظ التعديلات فقط
              </button>
            </div>

            {message && (
              <div className="rounded-xl border border-emerald-200 bg-emerald-50 px-4 py-2.5 text-xs font-bold text-emerald-800">
                {message}
              </div>
            )}
          </div>
        )}

        <ResultsView
          comparison={selected.comparison}
          catalogCourses={catalogCourses}
          reviewDecisions={decisions}
          manualOverrides={overrides}
          onDecisionChange={userRole === "Admin" ? handleDecisionChange : () => {}}
          onOverrideCatalog={userRole === "Admin" ? handleOverrideCatalog : () => {}}
          hideSaveBox
        />
      </div>
    );
  }

  return (
    <div className="space-y-5">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <div className="flex items-center gap-2.5">
          <div className="flex h-10 w-10 items-center justify-center rounded-xl bg-[#0B3553] text-white">
            <ClipboardText size={22} />
          </div>
          <div>
            <h2 className="text-xl font-extrabold text-[#0B3553]">
              {userRole === "Admin" ? "صندوق طلبات المقاصة (للمراجعة والاعتماد)" : "طلبات المقاصة المرسلة"}
            </h2>
            <p className="text-xs text-slate-500">
              {userRole === "Admin"
                ? "يمكنك فتح أي طلب في أي وقت لمراجعة المقررات الجزئية واعتماد أو رفض المعادلة."
                : "تابع حالة طلبات المقاصة وملاحظات أدمن المقاصة."}
            </p>
          </div>
        </div>

        <div className="flex flex-wrap gap-1.5 rounded-xl bg-white p-1 border border-slate-200">
          {[
            ["All", "الكل"],
            ["PendingReview", "قيد المراجعة"],
            ["Approved", "معتمد"],
            ["NeedsRevision", "يحتاج تعديل"],
            ["Rejected", "مرفوض"],
          ].map(([key, label]) => (
            <button
              key={key}
              type="button"
              onClick={() => setFilter(key)}
              className={`rounded-lg px-3 py-1.5 text-xs font-bold transition ${
                filter === key
                  ? "bg-[#0B3553] text-white"
                  : "text-slate-600 hover:bg-slate-100"
              }`}
            >
              {label}
            </button>
          ))}
        </div>
      </div>

      {loading ? (
        <div className="rounded-2xl border border-slate-200 bg-white p-10 text-center text-sm text-slate-500">
          جاري تحميل الطلبات...
        </div>
      ) : cases.length === 0 ? (
        <div className="rounded-2xl border border-slate-200 bg-white p-10 text-center text-sm text-slate-500">
          لا توجد طلبات مقاصة في هذا التصنيف حالياً.
        </div>
      ) : (
        <div className="overflow-x-auto rounded-2xl border border-slate-200 bg-white shadow-sm">
          <table className="w-full text-right text-sm">
            <thead className="bg-[#0B3553] text-xs font-bold text-white">
              <tr>
                <th className="px-4 py-3">#</th>
                <th className="px-4 py-3">الطالب</th>
                <th className="px-4 py-3">الجامعة</th>
                <th className="px-4 py-3">مقدم الطلب</th>
                <th className="px-4 py-3">الساعات (معادلة / مراجعة / متبقية)</th>
                <th className="px-4 py-3">الحالة</th>
                <th className="px-4 py-3">إجراء</th>
              </tr>
            </thead>
            <tbody>
              {cases.map((c) => {
                const meta = statusMeta[c.status] ?? statusMeta.PendingReview;
                return (
                  <tr key={c.id} className="border-t border-slate-100 hover:bg-slate-50">
                    <td className="px-4 py-3 font-bold text-[#0B3553]">#{c.id}</td>
                    <td className="px-4 py-3 font-semibold">{c.studentName}</td>
                    <td className="px-4 py-3 text-slate-600">{c.universityName}</td>
                    <td className="px-4 py-3 text-xs text-slate-500">{c.submittedByName || "—"}</td>
                    <td className="px-4 py-3 text-xs">
                      <span className="font-bold text-emerald-700">{c.matchedHours}</span> /{" "}
                      <span className="font-bold text-amber-700">{c.pendingReviewHours}</span> /{" "}
                      <span className="font-bold text-slate-700">{c.remainingHours}</span>
                    </td>
                    <td className="px-4 py-3">
                      <span className={`inline-flex items-center gap-1 rounded-full border px-2.5 py-0.5 text-xs font-bold ${meta.badge}`}>
                        <Clock size={12} />
                        {meta.label}
                      </span>
                    </td>
                    <td className="px-4 py-3">
                      <button
                        type="button"
                        onClick={() => void openCase(c.id)}
                        className="rounded-lg bg-[#F58220] px-3 py-1.5 text-xs font-bold text-white hover:bg-[#D96B0D] transition"
                      >
                        {userRole === "Admin" ? "مراجعة الطلب" : "عرض التفاصيل"}
                      </button>
                    </td>
                  </tr>
                );
              })}
            </tbody>
          </table>
        </div>
      )}
    </div>
  );
}
