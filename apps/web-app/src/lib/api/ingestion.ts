import type {
  IngestionJobDetails,
  IngestionJobSummary,
  SubmissionType,
} from "lib/api/types";

import { requestJson } from "lib/api/http";

export async function getIngestionJobs() {
  return requestJson<IngestionJobSummary[]>("/api/ingestion/jobs");
}

export async function getIngestionJob(jobId: string) {
  return requestJson<IngestionJobDetails>(`/api/ingestion/jobs/${jobId}`);
}

export async function createIngestionJob(
  file: File,
  submissionType: SubmissionType = "quote",
) {
  const formData = new FormData();
  formData.append("file", file);
  formData.append("submissionType", submissionType);

  return requestJson<IngestionJobSummary>("/api/ingestion/jobs", {
    method: "POST",
    body: formData,
  });
}

export async function retryIngestionJob(jobId: string) {
  return requestJson<IngestionJobSummary>(
    `/api/ingestion/jobs/${jobId}/retry`,
    { method: "POST" },
  );
}
