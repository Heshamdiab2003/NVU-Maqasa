import { useCallback, useEffect, useState } from "react";
import {
  UploadSimple,
  ClipboardText,
  Books,
  UsersThree,
  SignOut,
  UserCircle,
} from "@phosphor-icons/react";
import { equivalencyApi } from "../../infrastructure/repositories/equivalency-api";
import { getAuthToken, setAuthToken } from "../../infrastructure/http/http-client";
import type {
  AuthResponseDto,
  CatalogCourseDto,
  ColumnMappingDto,
  ComparisonResultDto,
  DocumentExtractionResultDto,
  ExtractedCourseRowDto,
  MergeResultDto,
  UserDto,
} from "../../domain/entities/equivalency";
import { UploadComparePage } from "../pages/UploadComparePage";
import { RequestsPage } from "../pages/RequestsPage";
import { CatalogPage } from "../pages/CatalogPage";
import { UsersPage } from "../pages/UsersPage";
import { LoginPage } from "../pages/LoginPage";

type NavPage = "upload" | "requests" | "catalog" | "users";

const roleStyles: Record<string, { label: string; pill: string }> = {
  Admin: { label: "أدمن المقاصة", pill: "bg-[#FFF3E6] text-[#D96B0D] border-[#F58220]/30" },
  Staff: { label: "شؤون الطلاب", pill: "bg-[#E6F2FA] text-[#0077C8] border-[#0077C8]/30" },
  Student: { label: "طالب محول", pill: "bg-emerald-50 text-emerald-700 border-emerald-200" },
};

export function App() {
  const [user, setUser] = useState<UserDto | null>(null);
  const [authChecked, setAuthChecked] = useState(false);
  const [page, setPage] = useState<NavPage>("upload");
  const [pendingCount, setPendingCount] = useState(0);

  const [catalogCourses, setCatalogCourses] = useState<CatalogCourseDto[]>([]);
  const [curriculumFile, setCurriculumFile] = useState<File | null>(null);
  const [transcriptFile, setTranscriptFile] = useState<File | null>(null);
  const [curriculumExtraction, setCurriculumExtraction] = useState<DocumentExtractionResultDto | null>(null);
  const [transcriptExtraction, setTranscriptExtraction] = useState<DocumentExtractionResultDto | null>(null);
  const [curriculumCourses, setCurriculumCourses] = useState<ExtractedCourseRowDto[]>([]);
  const [transcriptCourses, setTranscriptCourses] = useState<ExtractedCourseRowDto[]>([]);
  const [mergeResult, setMergeResult] = useState<MergeResultDto | null>(null);
  const [comparison, setComparison] = useState<ComparisonResultDto | null>(null);
  const [reviewDecisions, setReviewDecisions] = useState<Record<string, string>>({});
  const [manualOverrides, setManualOverrides] = useState<Record<string, number>>({});
  const [uploadError, setUploadError] = useState("");
  const [busy, setBusy] = useState(false);
  const [savingCase, setSavingCase] = useState(false);
  const [saveSuccessMessage, setSaveSuccessMessage] = useState("");

  useEffect(() => {
    const token = getAuthToken();
    if (!token) {
      setAuthChecked(true);
      return;
    }
    equivalencyApi
      .me()
      .then((u) => {
        setUser(u);
        if (u.role === "Admin") setPage("requests");
      })
      .catch(() => setAuthToken(null))
      .finally(() => setAuthChecked(true));
  }, []);

  const refreshMetadata = useCallback(() => {
    if (!user) return;
    void equivalencyApi
      .getCatalogOverview()
      .then((res) => setCatalogCourses(res.courses))
      .catch(() => {});
    void equivalencyApi
      .getCases("PendingReview")
      .then((list) => setPendingCount(list.length))
      .catch(() => {});
  }, [user]);

  useEffect(() => {
    refreshMetadata();
  }, [refreshMetadata, page]);

  const handleAuthenticated = (auth: AuthResponseDto) => {
    setAuthToken(auth.token);
    setUser(auth.user);
    setPage(auth.user.role === "Admin" ? "requests" : "upload");
  };

  const handleLogout = () => {
    setAuthToken(null);
    setUser(null);
  };

  const runComparison = useCallback(
    async (
      currRows: ExtractedCourseRowDto[],
      transRows: ExtractedCourseRowDto[],
      decisions: Record<string, string>,
      overrides: Record<string, number>,
    ) => {
      if (currRows.length === 0 && transRows.length === 0) {
        setMergeResult(null);
        setComparison(null);
        return;
      }
      const [merged, compared] = await Promise.all([
        equivalencyApi.mergeDocuments(currRows, transRows),
        equivalencyApi.compareDocuments(currRows, transRows, decisions, overrides),
      ]);
      setMergeResult(merged);
      setComparison(compared);
    },
    [],
  );

  const handleUploadFile = async (
    file: File,
    kind: "curriculum" | "transcript",
    mapping?: ColumnMappingDto,
  ) => {
    try {
      setBusy(true);
      setUploadError("");
      setSaveSuccessMessage("");

      const extracted = await equivalencyApi.extractDocument(file, kind, mapping);
      if (kind === "curriculum") {
        setCurriculumFile(file);
        setCurriculumExtraction(extracted);
        setCurriculumCourses(extracted.courses);
        await runComparison(extracted.courses, transcriptCourses, reviewDecisions, manualOverrides);
      } else {
        setTranscriptFile(file);
        setTranscriptExtraction(extracted);
        setTranscriptCourses(extracted.courses);
        await runComparison(curriculumCourses, extracted.courses, reviewDecisions, manualOverrides);
      }
    } catch (err) {
      setUploadError(err instanceof Error ? err.message : "حدث خطأ أثناء قراءة الملف.");
    } finally {
      setBusy(false);
    }
  };

  const handleManualMap = async (kind: "curriculum" | "transcript", mapping: ColumnMappingDto) => {
    const file = kind === "curriculum" ? curriculumFile : transcriptFile;
    if (!file) return;
    await handleUploadFile(file, kind, mapping);
  };

  const handleLoadSample = async () => {
    try {
      setBusy(true);
      setUploadError("");
      setSaveSuccessMessage("");
      const res = await equivalencyApi.loadSampleDocuments();
      setCurriculumFile(new File([], "student_curriculum_sample.pdf"));
      setTranscriptFile(new File([], "student_transcript_sample.pdf"));
      setCurriculumExtraction(res.curriculum);
      setTranscriptExtraction(res.transcript);
      setCurriculumCourses(res.curriculum.courses);
      setTranscriptCourses(res.transcript.courses);
      setReviewDecisions({});
      setManualOverrides({});
      await runComparison(res.curriculum.courses, res.transcript.courses, {}, {});
    } catch (err) {
      setUploadError(err instanceof Error ? err.message : "تعذر تحميل ملفات العينة.");
    } finally {
      setBusy(false);
    }
  };

  const handleUpdateCourses = (kind: "curriculum" | "transcript", rows: ExtractedCourseRowDto[]) => {
    setSaveSuccessMessage("");
    if (kind === "curriculum") {
      setCurriculumCourses(rows);
      void runComparison(rows, transcriptCourses, reviewDecisions, manualOverrides);
    } else {
      setTranscriptCourses(rows);
      void runComparison(curriculumCourses, rows, reviewDecisions, manualOverrides);
    }
  };

  const handleDecisionChange = (studentRowId: string, decision: string) => {
    const next = { ...reviewDecisions, [studentRowId]: decision };
    setReviewDecisions(next);
    void runComparison(curriculumCourses, transcriptCourses, next, manualOverrides);
  };

  const handleOverrideCatalog = (studentRowId: string, catalogCourseId: number | null) => {
    const next = { ...manualOverrides };
    if (catalogCourseId === null) delete next[studentRowId];
    else next[studentRowId] = catalogCourseId;
    setManualOverrides(next);
    void runComparison(curriculumCourses, transcriptCourses, reviewDecisions, next);
  };

  const handleSaveCase = async (studentName: string, universityName: string) => {
    if (!comparison) return;
    try {
      setSavingCase(true);
      const confirmed = transcriptCourses.length > 0 ? transcriptCourses : curriculumCourses;
      await equivalencyApi.saveCase({
        studentName,
        universityName,
        confirmedCourses: confirmed,
        curriculumCourses,
        transcriptCourses,
        reviewDecisions,
        manualCatalogOverrides: manualOverrides,
      });
      setSaveSuccessMessage("تم إرسال طلب المقاصة بنجاح إلى أدمن المقاصة للمراجعة!");
      refreshMetadata();
    } finally {
      setSavingCase(false);
    }
  };

  if (!authChecked) {
    return (
      <div className="min-h-screen bg-[#0B3553] flex items-center justify-center text-white text-sm font-bold">
        جاري التحقق من الجلسة...
      </div>
    );
  }

  if (!user) {
    return <LoginPage onAuthenticated={handleAuthenticated} />;
  }

  const userRoleStyle = roleStyles[user.role] ?? { label: user.role, pill: "bg-slate-100 text-slate-700 border-slate-200" };

  return (
    <div className="min-h-screen bg-[#F4F7FA] text-[#0F172A]">
      {/* Clean White NVU Header with Brand Accent Bar */}
      <header className="bg-white border-b border-slate-200 shadow-sm sticky top-0 z-30">
        <div className="h-1.5 w-full bg-gradient-to-l from-[#0B3553] via-[#0077C8] to-[#F58220]" />

        <div className="mx-auto flex max-w-7xl flex-wrap items-center justify-between gap-4 px-4 py-3 sm:px-6">
          <div className="flex items-center gap-3.5">
            <img
              src="/nvu-logo.png"
              alt="شعار جامعة وادي النيل"
              className="h-12 w-12 object-contain"
            />
            <div>
              <h1 className="text-lg font-extrabold tracking-tight text-[#0B3553]">
                جامعة وادي النيل
              </h1>
              <p className="text-xs font-semibold text-[#0077C8]">
                نظام المقاصة الأكاديمية
              </p>
            </div>
          </div>

          {/* Polished User Profile Pill + Logout */}
          <div className="flex items-center gap-2.5">
            <div className="flex items-center gap-3 rounded-2xl border border-slate-200 bg-slate-50/80 px-3.5 py-1.5 shadow-2xs">
              <div className="flex h-9 w-9 items-center justify-center rounded-full bg-[#0B3553] text-white">
                <UserCircle size={22} weight="fill" />
              </div>
              <div className="text-right">
                <div className="text-xs font-extrabold text-[#0F172A] leading-tight">
                  {user.fullName}
                </div>
                <span className={`mt-0.5 inline-block rounded-full border px-2 py-0.5 text-[10px] font-bold ${userRoleStyle.pill}`}>
                  {userRoleStyle.label}
                </span>
              </div>
            </div>

            <button
              type="button"
              onClick={handleLogout}
              className="inline-flex items-center gap-1.5 rounded-xl border border-slate-200 bg-white px-3 py-2.5 text-xs font-bold text-slate-600 hover:border-rose-200 hover:bg-rose-50 hover:text-rose-700 transition"
              title="تسجيل الخروج"
            >
              <SignOut size={16} />
              <span className="hidden sm:inline">خروج</span>
            </button>
          </div>
        </div>

        {/* Clean Light Navigation Bar */}
        <div className="border-t border-slate-100 bg-slate-50/70">
          <div className="mx-auto flex max-w-7xl flex-wrap gap-1.5 px-4 py-2 sm:px-6">
            <button
              type="button"
              onClick={() => setPage("upload")}
              className={`inline-flex items-center gap-2 rounded-xl px-4 py-2 text-xs font-bold transition ${
                page === "upload"
                  ? "bg-[#0B3553] text-white shadow-sm"
                  : "text-slate-600 hover:bg-white hover:text-[#0B3553]"
              }`}
            >
              <UploadSimple size={16} />
              تقديم طلب / رفع المستندات
            </button>

            <button
              type="button"
              onClick={() => setPage("requests")}
              className={`inline-flex items-center gap-2 rounded-xl px-4 py-2 text-xs font-bold transition ${
                page === "requests"
                  ? "bg-[#0B3553] text-white shadow-sm"
                  : "text-slate-600 hover:bg-white hover:text-[#0B3553]"
              }`}
            >
              <ClipboardText size={16} />
              طلبات المقاصة
              {pendingCount > 0 && (
                <span className={`rounded-full px-2 py-0.5 text-[10px] font-extrabold ${
                  page === "requests" ? "bg-[#F58220] text-white" : "bg-[#F58220]/15 text-[#D96B0D]"
                }`}>
                  {pendingCount}
                </span>
              )}
            </button>

            <button
              type="button"
              onClick={() => setPage("catalog")}
              className={`inline-flex items-center gap-2 rounded-xl px-4 py-2 text-xs font-bold transition ${
                page === "catalog"
                  ? "bg-[#0B3553] text-white shadow-sm"
                  : "text-slate-600 hover:bg-white hover:text-[#0B3553]"
              }`}
            >
              <Books size={16} />
              لائحة الكلية
            </button>

            {user.role === "Admin" && (
              <button
                type="button"
                onClick={() => setPage("users")}
                className={`inline-flex items-center gap-2 rounded-xl px-4 py-2 text-xs font-bold transition ${
                  page === "users"
                    ? "bg-[#0B3553] text-white shadow-sm"
                    : "text-slate-600 hover:bg-white hover:text-[#0B3553]"
                }`}
              >
                <UsersThree size={16} />
                المستخدمين والصلاحيات
              </button>
            )}
          </div>
        </div>
      </header>

      <main className="mx-auto max-w-7xl px-4 py-6 sm:px-6">
        {page === "upload" && (
          <UploadComparePage
            curriculumFile={curriculumFile}
            transcriptFile={transcriptFile}
            curriculumExtraction={curriculumExtraction}
            transcriptExtraction={transcriptExtraction}
            curriculumCourses={curriculumCourses}
            transcriptCourses={transcriptCourses}
            mergeResult={mergeResult}
            comparison={comparison}
            catalogCourses={catalogCourses}
            reviewDecisions={reviewDecisions}
            manualOverrides={manualOverrides}
            uploadError={uploadError}
            busy={busy}
            savingCase={savingCase}
            saveSuccessMessage={saveSuccessMessage}
            onUploadFile={handleUploadFile}
            onLoadSample={handleLoadSample}
            onUpdateCourses={handleUpdateCourses}
            onManualMap={handleManualMap}
            onDecisionChange={handleDecisionChange}
            onOverrideCatalog={handleOverrideCatalog}
            onSaveCase={handleSaveCase}
          />
        )}

        {page === "requests" && (
          <RequestsPage userRole={user.role} catalogCourses={catalogCourses} />
        )}

        {page === "catalog" && <CatalogPage canEdit={user.role === "Admin"} />}

        {page === "users" && user.role === "Admin" && <UsersPage />}
      </main>
    </div>
  );
}
