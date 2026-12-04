import { useEffect, useState } from "react";
import {
  Plus,
  Trash,
  DownloadSimple,
  UploadSimple,
  Warning,
  CheckCircle,
  PencilSimple,
} from "@phosphor-icons/react";
import { equivalencyApi } from "../../infrastructure/repositories/equivalency-api";
import type { CatalogCourseDto, CatalogOverviewDto } from "../../domain/entities/equivalency";

const emptyCourseForm = {
  code: "",
  nameEn: "",
  lectureHours: 2,
  practicalHours: 2,
  creditHours: 3,
  prerequisites: "",
  semester: "L1S1",
  description: "",
  notes: "",
  sourcePages: "",
};

interface CatalogPageProps {
  canEdit?: boolean;
}

export function CatalogPage({ canEdit = true }: CatalogPageProps) {
  const [overview, setOverview] = useState<CatalogOverviewDto | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");
  const [editingId, setEditingId] = useState<number | null>(null);
  const [formOpen, setFormOpen] = useState(false);
  const [form, setForm] = useState(emptyCourseForm);

  const loadCatalog = async () => {
    try {
      setLoading(true);
      setError("");
      const data = await equivalencyApi.getCatalogOverview();
      setOverview(data);
    } catch (e) {
      setError(e instanceof Error ? e.message : "تعذر تحميل لائحة الكلية.");
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    void loadCatalog();
  }, []);

  const handleSaveCourse = async (e: React.FormEvent) => {
    e.preventDefault();
    try {
      if (editingId) {
        await equivalencyApi.updateCatalogCourse(editingId, form);
      } else {
        await equivalencyApi.createCatalogCourse(form);
      }
      setFormOpen(false);
      setEditingId(null);
      setForm(emptyCourseForm);
      await loadCatalog();
    } catch (err) {
      setError(err instanceof Error ? err.message : "تعذر حفظ المقرر.");
    }
  };

  const handleEdit = (c: CatalogCourseDto) => {
    setEditingId(c.id);
    setForm({
      code: c.code,
      nameEn: c.nameEn,
      lectureHours: c.lectureHours,
      practicalHours: c.practicalHours,
      creditHours: c.creditHours,
      prerequisites: c.prerequisites,
      semester: c.semester,
      description: c.description,
      notes: c.notes,
      sourcePages: c.sourcePages,
    });
    setFormOpen(true);
  };

  const handleDelete = async (id: number) => {
    await equivalencyApi.deleteCatalogCourse(id);
    await loadCatalog();
  };

  const handleImport = async (e: React.ChangeEvent<HTMLInputElement>) => {
    const file = e.target.files?.[0];
    if (!file) return;
    try {
      setError("");
      const data = await equivalencyApi.importCatalog(file);
      setOverview(data);
    } catch (err) {
      setError(err instanceof Error ? err.message : "فشل استيراد الملف.");
    }
  };

  if (loading) {
    return <div className="p-8 text-center text-ink-soft">جاري تحميل لائحة الكلية...</div>;
  }

  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <div>
          <h2 className="text-xl font-bold text-ink">لائحة الكلية — المستوى الأول (L1S1 + L1S2)</h2>
          <p className="text-sm text-ink-soft">إدارة المقررات الرسمية المعتمدة للمقاصة والتحقق من الساعات والتعارضات.</p>
        </div>

        <div className="flex flex-wrap gap-2">
          {canEdit && (
            <label className="inline-flex cursor-pointer items-center gap-2 rounded-xl border border-slate-300 bg-white px-3.5 py-2 text-sm font-semibold text-[#0B3553] hover:bg-slate-50">
              <UploadSimple size={18} />
              استيراد Excel / CSV
              <input type="file" accept=".xlsx,.csv" className="hidden" onChange={handleImport} />
            </label>
          )}
          <a
            href={equivalencyApi.exportCatalogUrl}
            className="inline-flex items-center gap-2 rounded-xl border border-slate-300 bg-white px-3.5 py-2 text-sm font-semibold text-[#0B3553] hover:bg-slate-50"
          >
            <DownloadSimple size={18} />
            تصدير Excel
          </a>
          {canEdit && (
            <button
              type="button"
              onClick={() => {
                setEditingId(null);
                setForm(emptyCourseForm);
                setFormOpen(true);
              }}
              className="inline-flex items-center gap-2 rounded-xl bg-[#F58220] px-4 py-2 text-sm font-bold text-white hover:bg-[#D96B0D]"
            >
              <Plus size={18} />
              إضافة مقرر
            </button>
          )}
        </div>
      </div>

      {error && (
        <div className="rounded-xl border border-rose-300 bg-rose-50 px-4 py-3 text-sm text-rose-900">
          {error}
        </div>
      )}

      {/* Hour Totals Check */}
      {overview && (
        <div className="grid grid-cols-1 gap-3 sm:grid-cols-4">
          <div className="rounded-xl border border-ink/15 bg-white/80 p-3.5">
            <div className="text-xs text-ink-soft">الفصل الأول (L1S1)</div>
            <div className="mt-1 text-lg font-bold">
              {overview.hoursCheck.semester1Calculated} / {overview.hoursCheck.semester1Expected} ساعة
            </div>
          </div>
          <div className="rounded-xl border border-ink/15 bg-white/80 p-3.5">
            <div className="text-xs text-ink-soft">الفصل الثاني (L1S2)</div>
            <div className="mt-1 text-lg font-bold">
              {overview.hoursCheck.semester2Calculated} / {overview.hoursCheck.semester2Expected} ساعة
            </div>
          </div>
          <div className="rounded-xl border border-ink/15 bg-white/80 p-3.5">
            <div className="text-xs text-ink-soft">إجمالي المستوى الأول</div>
            <div className="mt-1 text-lg font-bold">
              {overview.hoursCheck.totalCalculated} / {overview.hoursCheck.totalExpected} ساعة
            </div>
          </div>
          <div
            className={`rounded-xl border p-3.5 flex items-center gap-2 ${
              overview.hoursCheck.isValid
                ? "border-emerald-200 bg-emerald-50 text-emerald-900"
                : "border-amber-300 bg-amber-50 text-amber-900"
            }`}
          >
            {overview.hoursCheck.isValid ? <CheckCircle size={22} /> : <Warning size={22} />}
            <div>
              <div className="text-xs font-bold">حالة التدقيق ({overview.hoursCheck.courseCount} مقرر)</div>
              <div className="text-xs">{overview.hoursCheck.isValid ? "مطابق للخطة (17/18/35)" : "يوجد اختلاف في الساعات"}</div>
            </div>
          </div>
        </div>
      )}

      {/* Warnings */}
      {overview && overview.warnings.length > 0 && (
        <div className="rounded-xl border border-amber-300 bg-amber-50 p-4 space-y-1">
          <div className="font-bold text-sm text-amber-900">تنبيهات جودة البيانات:</div>
          {overview.warnings.map((w, idx) => (
            <div key={idx} className="text-xs text-amber-800">• {w}</div>
          ))}
        </div>
      )}

      {/* Needs Admin Decision (CONFLICT rows + Conflicts reference) */}
      {overview && (
        <div className="rounded-2xl border border-amber-300 bg-amber-50/60 p-4 space-y-3">
          <h3 className="flex items-center gap-2 text-sm font-bold text-amber-900">
            <Warning size={18} />
            مقررات وتعارضات تحتاج قرار إداري (للمراجعة المرجعية فقط)
          </h3>

          {overview.courses
            .filter((c) => c.needsAdminDecision)
            .map((c) => (
              <div key={c.id} className="rounded-lg bg-white/90 border border-amber-200 px-3 py-2 text-xs">
                <span className="font-bold">{c.code} — {c.nameEn}:</span> {c.notes}
              </div>
            ))}

          <div className="overflow-x-auto rounded-xl border border-amber-200 bg-white">
            <table className="w-full text-right text-xs">
              <thead className="bg-amber-100/70 font-bold text-amber-950">
                <tr>
                  <th className="px-3 py-2">المقرر</th>
                  <th className="px-3 py-2">التعارض</th>
                  <th className="px-3 py-2">النسخ المرصودة</th>
                  <th className="px-3 py-2">الافتراضي المستخدم</th>
                </tr>
              </thead>
              <tbody>
                {overview.conflicts.map((cf) => (
                  <tr key={cf.id} className="border-t border-amber-100">
                    <td className="px-3 py-2 font-semibold">{cf.course}</td>
                    <td className="px-3 py-2">{cf.issue}</td>
                    <td className="px-3 py-2 text-ink-soft">{cf.versionsFound}</td>
                    <td className="px-3 py-2 text-ink-soft">{cf.defaultUsedInCatalog}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </div>
      )}

      {/* Add/Edit Modal Form */}
      {formOpen && (
        <form onSubmit={handleSaveCourse} className="rounded-2xl border border-ink/20 bg-white p-5 space-y-4 shadow-sm">
          <h3 className="font-bold text-base">{editingId ? "تعديل مقرر" : "إضافة مقرر جديد"}</h3>
          <div className="grid grid-cols-1 gap-3 sm:grid-cols-3">
            <input required placeholder="الكود (مثال: CSC115)" value={form.code} onChange={(e) => setForm({ ...form, code: e.target.value })} className="rounded-xl border border-ink/20 px-3 py-2 text-sm" />
            <input required placeholder="اسم المقرر بالإنجليزية" value={form.nameEn} onChange={(e) => setForm({ ...form, nameEn: e.target.value })} className="rounded-xl border border-ink/20 px-3 py-2 text-sm" />
            <select value={form.semester} onChange={(e) => setForm({ ...form, semester: e.target.value })} className="rounded-xl border border-ink/20 px-3 py-2 text-sm">
              <option value="L1S1">L1S1</option>
              <option value="L1S2">L1S2</option>
            </select>
            <input type="number" placeholder="ساعات المحاضرة" value={form.lectureHours} onChange={(e) => setForm({ ...form, lectureHours: Number(e.target.value) })} className="rounded-xl border border-ink/20 px-3 py-2 text-sm" />
            <input type="number" placeholder="ساعات العملي" value={form.practicalHours} onChange={(e) => setForm({ ...form, practicalHours: Number(e.target.value) })} className="rounded-xl border border-ink/20 px-3 py-2 text-sm" />
            <input type="number" required placeholder="الساعات المعتمدة" value={form.creditHours} onChange={(e) => setForm({ ...form, creditHours: Number(e.target.value) })} className="rounded-xl border border-ink/20 px-3 py-2 text-sm" />
          </div>
          <input placeholder="المتطلبات السابقة" value={form.prerequisites} onChange={(e) => setForm({ ...form, prerequisites: e.target.value })} className="w-full rounded-xl border border-ink/20 px-3 py-2 text-sm" />
          <textarea rows={3} placeholder="توصيف المقرر" value={form.description} onChange={(e) => setForm({ ...form, description: e.target.value })} className="w-full rounded-xl border border-ink/20 px-3 py-2 text-sm" />
          <div className="flex gap-2">
            <button type="submit" className="rounded-xl bg-ink px-4 py-2 text-sm font-semibold text-paper">حفظ</button>
            <button type="button" onClick={() => setFormOpen(false)} className="rounded-xl border border-ink/20 px-4 py-2 text-sm">إلغاء</button>
          </div>
        </form>
      )}

      {/* Catalog Table */}
      {overview && (
        <div className="overflow-x-auto rounded-2xl border border-ink/15 bg-white/85">
          <table className="w-full text-right text-sm">
            <thead className="bg-paper-deep/70 text-xs font-bold text-ink">
              <tr>
                <th className="px-3 py-3">الكود</th>
                <th className="px-3 py-3">اسم المقرر</th>
                <th className="px-3 py-3">الفصل</th>
                <th className="px-3 py-3">الساعات (م/ع/معتمدة)</th>
                <th className="px-3 py-3">المتطلب</th>
                <th className="px-3 py-3">الوصف</th>
                <th className="px-3 py-3">إجراءات</th>
              </tr>
            </thead>
            <tbody>
              {overview.courses.map((c) => (
                <tr key={c.id} className="border-t border-ink/10 align-top">
                  <td className="px-3 py-3 font-bold">{c.code}</td>
                  <td className="px-3 py-3 font-medium">{c.nameEn}</td>
                  <td className="px-3 py-3">{c.semester}</td>
                  <td className="px-3 py-3 text-xs">{c.lectureHours} / {c.practicalHours} / <strong>{c.creditHours}</strong></td>
                  <td className="px-3 py-3 text-xs text-ink-soft">{c.prerequisites || "—"}</td>
                  <td className="px-3 py-3 text-xs text-ink-soft max-w-md">{c.description || <span className="text-rose-600">بدون وصف</span>}</td>
                  <td className="px-3 py-3">
                    {canEdit ? (
                      <div className="flex gap-1.5">
                        <button type="button" onClick={() => handleEdit(c)} className="rounded-lg p-1.5 text-[#0077C8] hover:bg-sky-50" title="تعديل">
                          <PencilSimple size={16} />
                        </button>
                        <button type="button" onClick={() => handleDelete(c.id)} className="rounded-lg p-1.5 text-rose-700 hover:bg-rose-50" title="حذف">
                          <Trash size={16} />
                        </button>
                      </div>
                    ) : (
                      <span className="text-xs text-slate-400">للقراءة فقط</span>
                    )}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </div>
  );
}
