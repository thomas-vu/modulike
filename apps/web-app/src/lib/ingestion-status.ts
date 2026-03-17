import type { FieldValue, JobStatus, StageState } from "lib/api/types";

const terminalStatuses = new Set<JobStatus>([
  "NeedsReview",
  "Synced",
  "QuoteGenerated",
  "Failed",
  "Unsupported",
]);

export function isTerminalJobStatus(status?: string | null): status is JobStatus {
  return Boolean(status && terminalStatuses.has(status as JobStatus));
}

export function jobStatusTone(status?: string | null) {
  switch (status) {
    case "QuoteGenerated":
    case "Synced":
      return "border-emerald-500/30 bg-emerald-500/10 text-emerald-700 dark:text-emerald-300";
    case "NeedsReview":
      return "border-amber-500/30 bg-amber-500/10 text-amber-700 dark:text-amber-300";
    case "Failed":
      return "border-red-500/30 bg-red-500/10 text-red-700 dark:text-red-300";
    case "Unsupported":
      return "border-slate-500/30 bg-slate-500/10 text-slate-700 dark:text-slate-300";
    case "Uploaded":
    case "Classified":
    case "Extracted":
    case "Validated":
      return "border-blue-500/30 bg-blue-500/10 text-blue-700 dark:text-blue-300";
    default:
      return "border-border bg-secondary text-secondary-foreground";
  }
}

export function stageTone(status?: StageState | null) {
  switch (status) {
    case "complete":
      return "border-emerald-500/30 bg-emerald-500/10 text-emerald-700 dark:text-emerald-300";
    case "running":
      return "border-blue-500/30 bg-blue-500/10 text-blue-700 dark:text-blue-300";
    case "blocked":
      return "border-amber-500/30 bg-amber-500/10 text-amber-700 dark:text-amber-300";
    case "failed":
      return "border-red-500/30 bg-red-500/10 text-red-700 dark:text-red-300";
    default:
      return "border-border bg-secondary text-secondary-foreground";
  }
}

export function validationTone(severity?: string | null) {
  return severity === "blocking"
    ? "border-red-500/30 bg-red-500/10 text-red-700 dark:text-red-300"
    : "border-amber-500/30 bg-amber-500/10 text-amber-700 dark:text-amber-300";
}

export function formatTimestamp(value?: string | null) {
  if (!value) {
    return "Unavailable";
  }

  const date = new Date(value);
  if (Number.isNaN(date.getTime())) {
    return value;
  }

  return new Intl.DateTimeFormat("en-US", {
    dateStyle: "medium",
    timeStyle: "short",
  }).format(date);
}

export function formatConfidence(value?: number | null) {
  if (value === undefined || value === null || Number.isNaN(value)) {
    return "n/a";
  }

  return `${Math.round(value * 100)}%`;
}

export function formatFieldValue(value: FieldValue) {
  if (value === null) {
    return "Missing";
  }

  if (typeof value === "boolean") {
    return value ? "Yes" : "No";
  }

  return String(value);
}
