export type SubmissionType = "quote";

export type JobStatus =
  | "Uploaded"
  | "Classified"
  | "Extracted"
  | "Validated"
  | "NeedsReview"
  | "Synced"
  | "QuoteGenerated"
  | "Failed"
  | "Unsupported";

export type StageState = "pending" | "running" | "complete" | "failed" | "blocked";

export type ValidationSeverity = "blocking" | "warning";

export type FieldValue = string | number | boolean | null;

export interface IngestionJobSummary {
  id: string;
  fileName: string;
  submissionType: SubmissionType;
  status: JobStatus;
  classification?: string | null;
  confidence?: number | null;
  createdAt: string;
  updatedAt: string;
}

export interface StageStatus {
  name: string;
  status: StageState;
  startedAt?: string | null;
  completedAt?: string | null;
  message?: string | null;
}

export interface ValidationIssue {
  field: string;
  severity: ValidationSeverity;
  message: string;
  confidence?: number | null;
}

export interface SyncResult {
  clientRecordId?: string | null;
  clientRecordName?: string | null;
  attachedDocumentId?: string | null;
  activityId?: string | null;
  quoteSubmissionId?: string | null;
  status?: string | null;
  message?: string | null;
}

export interface QuoteSubmission {
  id?: string | null;
  status?: string | null;
  insuredName: string;
  brokerName: string;
  brokerEmail: string;
  effectiveDate: string;
  businessDescription: string;
  riskAddress: string;
  coverageType: string;
  requestedLimit: string;
  deductible: string;
  priorLossesDeclared: string;
}

export interface IngestionJobDetails extends IngestionJobSummary {
  stages: StageStatus[];
  extractedFields: Record<string, FieldValue>;
  validationIssues: ValidationIssue[];
  syncResult?: SyncResult | null;
  quoteSubmission?: QuoteSubmission | null;
  processingMessage?: string | null;
  sourceTextPreview?: string | null;
}
