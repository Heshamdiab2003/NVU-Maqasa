export interface CatalogCourseDto {
  id: number;
  code: string;
  nameEn: string;
  lectureHours: number;
  practicalHours: number;
  creditHours: number;
  prerequisites: string;
  semester: string;
  description: string;
  notes: string;
  sourcePages: string;
  needsAdminDecision: boolean;
}

export interface CatalogConflictDto {
  id: number;
  course: string;
  issue: string;
  versionsFound: string;
  defaultUsedInCatalog: string;
  adminDecision: string;
}

export interface CatalogHoursCheckDto {
  semester1Calculated: number;
  semester1Expected: number;
  semester2Calculated: number;
  semester2Expected: number;
  totalCalculated: number;
  totalExpected: number;
  courseCount: number;
  isValid: boolean;
}

export interface CatalogOverviewDto {
  courses: CatalogCourseDto[];
  conflicts: CatalogConflictDto[];
  hoursCheck: CatalogHoursCheckDto;
  warnings: string[];
}

export interface ExtractedCourseRowDto {
  rowId: string;
  code: string;
  name: string;
  creditHours: number | null;
  description: string;
  grade: string;
  rawRowText: string;
  passStatus: string;
  excludeReason: string;
  includeDespiteExcluded: boolean;
  needsManualFix: boolean;
  linkedCurriculumRowId: string;
}

export interface ColumnMappingDto {
  codeCol: number | null;
  nameCol: number | null;
  creditHoursCol: number | null;
  descriptionCol: number | null;
  gradeCol: number | null;
}

export interface DocumentExtractionResultDto {
  success: boolean;
  errorMessage: string;
  isScannedPdf: boolean;
  hasReversedArabic: boolean;
  autoColumnsDetected: boolean;
  warnings: string[];
  rawHeaders: string[];
  rawRows: string[][];
  detectedMapping: ColumnMappingDto | null;
  courses: ExtractedCourseRowDto[];
  needsManualFixRows: string[];
}

export interface MergeResultDto {
  mergedCourses: ExtractedCourseRowDto[];
  needsManualLinking: ExtractedCourseRowDto[];
  excludedCourses: ExtractedCourseRowDto[];
  passFailUnknownNotice: boolean;
}

export interface ScoreBreakdownDto {
  codeScore: number;
  nameScore: number;
  descriptionScore: number;
  creditHoursScore: number;
  hoursGapFlag: boolean;
}

export interface MatchResultRowDto {
  studentRowId: string;
  studentCode: string;
  studentName: string;
  studentCreditHours: number | null;
  studentGrade: string;
  catalogCourseId: number | null;
  catalogCode: string;
  catalogNameEn: string;
  catalogCreditHours: number;
  catalogSemester: string;
  catalogPrerequisites: string;
  totalScore: number;
  breakdown: ScoreBreakdownDto;
  classification: "Matched" | "Partial" | "NotMatched";
  reviewDecision: "Pending" | "Approved" | "Rejected";
  note: string;
}

export interface ComparisonSummaryDto {
  matchedHours: number;
  pendingReviewHours: number;
  remainingHours: number;
  totalCatalogHours: number;
  preliminaryNoDescription: boolean;
  passFailUnknownNotice: boolean;
}

export interface ComparisonResultDto {
  matched: MatchResultRowDto[];
  needsReview: MatchResultRowDto[];
  notMatched: MatchResultRowDto[];
  remainingCatalogCourses: CatalogCourseDto[];
  excludedCourses: ExtractedCourseRowDto[];
  summary: ComparisonSummaryDto;
}

export interface SavedCaseDto {
  id: number;
  studentName: string;
  universityName: string;
  status: "PendingReview" | "Approved" | "Rejected" | "NeedsRevision";
  submittedByName: string;
  adminNotes: string;
  reviewedByName: string;
  reviewedAtUtc: string | null;
  createdAtUtc: string;
  matchedHours: number;
  pendingReviewHours: number;
  remainingHours: number;
}

export interface EquivalencyCaseDetailDto extends SavedCaseDto {
  curriculumCourses: ExtractedCourseRowDto[];
  transcriptCourses: ExtractedCourseRowDto[];
  reviewDecisions: Record<string, string>;
  manualCatalogOverrides: Record<string, number>;
  comparison: ComparisonResultDto;
}

export type UserRole = "Admin" | "Staff" | "Student";

export interface UserDto {
  id: number;
  fullName: string;
  username: string;
  role: UserRole;
  isActive: boolean;
  createdAtUtc: string;
}

export interface AuthResponseDto {
  token: string;
  user: UserDto;
}
