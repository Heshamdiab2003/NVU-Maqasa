import { HttpClient } from "../http/http-client";
import type {
  AuthResponseDto,
  CatalogCourseDto,
  CatalogOverviewDto,
  ColumnMappingDto,
  ComparisonResultDto,
  DocumentExtractionResultDto,
  EquivalencyCaseDetailDto,
  ExtractedCourseRowDto,
  MergeResultDto,
  SavedCaseDto,
  UserDto,
  UserRole,
} from "../../domain/entities/equivalency";

const apiBaseUrl = import.meta.env.VITE_API_URL ?? "http://localhost:5198";
const http = new HttpClient(apiBaseUrl);

export const equivalencyApi = {
  // Auth
  login: (username: string, password: string) =>
    http.post<AuthResponseDto>("/api/auth/login", { username, password }),

  register: (fullName: string, username: string, password: string) =>
    http.post<AuthResponseDto>("/api/auth/register", { fullName, username, password }),

  me: () => http.get<UserDto>("/api/auth/me"),

  // Users & Roles (Admin)
  getUsers: () => http.get<UserDto[]>("/api/users"),

  createUser: (payload: { fullName: string; username: string; password: string; role: UserRole }) =>
    http.post<UserDto>("/api/users", payload),

  updateUserRole: (id: number, role: UserRole, isActive: boolean) =>
    http.put<UserDto>(`/api/users/${id}/role`, { role, isActive }),

  // Catalog
  getCatalogOverview: () => http.get<CatalogOverviewDto>("/api/catalog"),

  createCatalogCourse: (course: Omit<CatalogCourseDto, "id" | "needsAdminDecision">) =>
    http.post<CatalogCourseDto>("/api/catalog/courses", course),

  updateCatalogCourse: (id: number, course: Omit<CatalogCourseDto, "id" | "needsAdminDecision">) =>
    http.put<CatalogCourseDto>(`/api/catalog/courses/${id}`, course),

  deleteCatalogCourse: (id: number) => http.delete(`/api/catalog/courses/${id}`),

  importCatalog: (file: File) => {
    const fd = new FormData();
    fd.append("file", file);
    return http.postForm<CatalogOverviewDto>("/api/catalog/import", fd);
  },

  exportCatalogUrl: `${apiBaseUrl}/api/catalog/export`,

  // Extraction & Matching
  extractDocument: (file: File, documentKind: "curriculum" | "transcript", manualMapping?: ColumnMappingDto) => {
    const fd = new FormData();
    fd.append("file", file);
    fd.append("documentKind", documentKind);
    if (manualMapping) {
      fd.append("manualMappingJson", JSON.stringify(manualMapping));
    }
    return http.postForm<DocumentExtractionResultDto>("/api/equivalency/extract", fd);
  },

  loadSampleDocuments: () =>
    http.post<{ curriculum: DocumentExtractionResultDto; transcript: DocumentExtractionResultDto }>(
      "/api/equivalency/load-sample",
      {},
    ),

  mergeDocuments: (curriculumCourses: ExtractedCourseRowDto[], transcriptCourses: ExtractedCourseRowDto[]) =>
    http.post<MergeResultDto>("/api/equivalency/merge", { curriculumCourses, transcriptCourses }),

  compareDocuments: (
    curriculumCourses: ExtractedCourseRowDto[],
    transcriptCourses: ExtractedCourseRowDto[],
    reviewDecisions: Record<string, string>,
    manualCatalogOverrides: Record<string, number>,
  ) =>
    http.post<ComparisonResultDto>("/api/equivalency/compare", {
      curriculumCourses,
      transcriptCourses,
      reviewDecisions,
      manualCatalogOverrides,
    }),

  // Cases / Requests Workflow
  getCases: (status?: string) =>
    http.get<SavedCaseDto[]>(`/api/equivalency/cases${status && status !== "All" ? `?status=${status}` : ""}`),

  getCaseDetail: (id: number) =>
    http.get<EquivalencyCaseDetailDto>(`/api/equivalency/cases/${id}`),

  saveCase: (payload: {
    studentName: string;
    universityName: string;
    confirmedCourses: ExtractedCourseRowDto[];
    curriculumCourses: ExtractedCourseRowDto[];
    transcriptCourses: ExtractedCourseRowDto[];
    reviewDecisions: Record<string, string>;
    manualCatalogOverrides: Record<string, number>;
  }) => http.post<SavedCaseDto>("/api/equivalency/cases", payload),

  reviewCase: (
    id: number,
    payload: {
      status: string;
      adminNotes: string;
      reviewDecisions: Record<string, string>;
      manualCatalogOverrides: Record<string, number>;
    },
  ) => http.put<EquivalencyCaseDetailDto>(`/api/equivalency/cases/${id}/review`, payload),
};
