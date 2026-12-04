import { useEffect, useState } from "react";
import { ChartBar, ClockCounterClockwise } from "@phosphor-icons/react";
import type {
  CatalogCourseDto,
  ComparisonResultDto,
  SavedCaseDto,
} from "../../domain/entities/equivalency";
import { equivalencyApi } from "../../infrastructure/repositories/equivalency-api";
import { ResultsView } from "../components/ResultsView";

interface ResultsPageProps {
  comparison: ComparisonResultDto | null;
  catalogCourses: CatalogCourseDto[];
  reviewDecisions: Record<string, string>;
  manualOverrides: Record<string, number>;
  onDecisionChange: (studentRowId: string, decision: string) => void;
  onOverrideCatalog: (studentRowId: string, catalogCourseId: number | null) => void;
  onSaveCase: (studentName: string, universityName: string) => Promise<void>;
  savingCase: boolean;
  saveSuccessMessage: string;
}

export function ResultsPage(props: ResultsPageProps) {
  const [savedCases, setSavedCases] = useState<SavedCaseDto[]>([]);

  useEffect(() => {
    void equivalencyApi.getCases().then(setSavedCases).catch(() => {});
  }, [props.saveSuccessMessage]);

  return (
    <div className="space-y-6">
      <div className="flex items-center gap-2">
        <ChartBar size={24} className="text-copper" />
        <div>
          <h2 className="text-xl font-bold text-ink">نتائج المقاصة الأكاديمية</h2>
          <p className="text-sm text-ink-soft">مراجعة التطابقات، اعتماد المقررات الجزئية، ومتابعة الساعات المتبقية.</p>
        </div>
      </div>

      <ResultsView {...props} />

      {savedCases.length > 0 && (
        <div className="rounded-2xl border border-ink/15 bg-white/80 p-4 space-y-3">
          <h3 className="flex items-center gap-2 text-sm font-bold text-ink">
            <ClockCounterClockwise size={18} />
            الحالات المحفوظة ({savedCases.length})
          </h3>
          <div className="overflow-x-auto">
            <table className="w-full text-right text-xs">
              <thead className="bg-paper-deep/60 font-bold">
                <tr>
                  <th className="px-3 py-2">الطالب</th>
                  <th className="px-3 py-2">الجامعة</th>
                  <th className="px-3 py-2">ساعات معادلة</th>
                  <th className="px-3 py-2">قيد المراجعة</th>
                  <th className="px-3 py-2">متبقية</th>
                </tr>
              </thead>
              <tbody>
                {savedCases.map((c) => (
                  <tr key={c.id} className="border-t border-ink/10">
                    <td className="px-3 py-2 font-semibold">{c.studentName}</td>
                    <td className="px-3 py-2">{c.universityName}</td>
                    <td className="px-3 py-2 text-emerald-700 font-bold">{c.matchedHours}</td>
                    <td className="px-3 py-2 text-amber-700">{c.pendingReviewHours}</td>
                    <td className="px-3 py-2">{c.remainingHours}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </div>
      )}
    </div>
  );
}
