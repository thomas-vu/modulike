"use client";

import { useEffect, useState, useTransition } from "react";
import { AlertCircle, BarChart3, DatabaseZap, FileCheck2, Upload } from "lucide-react";

import { BACKEND_API_URL } from "config";
import { Card, CardContent } from "components/ui/card";
import { Badge } from "components/ui/badge";
import { useToast } from "hooks/use-toast";
import {
  createIngestionJob,
  getIngestionJob,
  getIngestionJobs,
  retryIngestionJob,
} from "lib/api/ingestion";
import type { IngestionJobDetails, IngestionJobSummary } from "lib/api/types";
import { formatConfidence, isTerminalJobStatus } from "lib/ingestion-status";

import { JobDetails } from "components/ingestion/job-details";
import { JobsList } from "components/ingestion/jobs-list";
import { UploadDropzone } from "components/ingestion/upload-dropzone";

function summaryFromDetail(detail: IngestionJobDetails): IngestionJobSummary {
  return {
    id: detail.id,
    fileName: detail.fileName,
    submissionType: detail.submissionType,
    status: detail.status,
    classification: detail.classification,
    confidence: detail.confidence,
    createdAt: detail.createdAt,
    updatedAt: detail.updatedAt,
  };
}

function getErrorMessage(error: unknown) {
  if (error instanceof Error) {
    return error.message;
  }

  return "Something went wrong while talking to the ingestion API.";
}

export function IngestionDashboard() {
  const { toast } = useToast();
  const [jobs, setJobs] = useState<IngestionJobSummary[]>([]);
  const [selectedJobId, setSelectedJobId] = useState<string | null>(null);
  const [selectedJob, setSelectedJob] = useState<IngestionJobDetails | null>(null);
  const [selectedFile, setSelectedFile] = useState<File | null>(null);
  const [uploadError, setUploadError] = useState<string | null>(null);
  const [jobsLoading, setJobsLoading] = useState(true);
  const [isUploading, setIsUploading] = useState(false);
  const [isRetrying, setIsRetrying] = useState(false);
  const [pollVersion, setPollVersion] = useState(0);
  const [, startTransition] = useTransition();

  useEffect(() => {
    let mounted = true;

    const loadJobs = async () => {
      setJobsLoading(true);

      try {
        const nextJobs = await getIngestionJobs();
        if (!mounted) {
          return;
        }

        startTransition(() => {
          setJobs(nextJobs);
          setSelectedJobId((current) => {
            if (current && nextJobs.some((job) => job.id === current)) {
              return current;
            }

            return nextJobs[0]?.id ?? null;
          });
        });
      } catch (error) {
        if (!mounted) {
          return;
        }

        const message = getErrorMessage(error);
        setUploadError(message);
        toast({
          title: "Unable to load jobs",
          description: message,
          variant: "destructive",
        });
      } finally {
        if (mounted) {
          setJobsLoading(false);
        }
      }
    };

    void loadJobs();

    return () => {
      mounted = false;
    };
  }, [startTransition, toast]);

  useEffect(() => {
    if (!selectedJobId) {
      setSelectedJob(null);
      return undefined;
    }

    let active = true;
    let timeoutId: number | undefined;

    const poll = async () => {
      try {
        const nextJob = await getIngestionJob(selectedJobId);
        if (!active) {
          return;
        }

        setSelectedJob(nextJob);
        setJobs((current) =>
          current.map((job) => (job.id === nextJob.id ? summaryFromDetail(nextJob) : job)),
        );

        if (!isTerminalJobStatus(nextJob.status)) {
          timeoutId = window.setTimeout(poll, 1800);
        }
      } catch (error) {
        if (!active) {
          return;
        }

        const message = getErrorMessage(error);
        toast({
          title: "Failed to refresh job",
          description: message,
          variant: "destructive",
        });
      }
    };

    void poll();

    return () => {
      active = false;
      if (timeoutId) {
        window.clearTimeout(timeoutId);
      }
    };
  }, [pollVersion, selectedJobId, toast]);

  const handleUpload = async () => {
    if (!selectedFile) {
      setUploadError("Choose a PDF before starting ingestion.");
      return;
    }

    setUploadError(null);
    setIsUploading(true);

    try {
      const summary = await createIngestionJob(selectedFile);
      startTransition(() => {
        setJobs((current) => [summary, ...current.filter((job) => job.id !== summary.id)]);
        setSelectedJobId(summary.id);
      });
      setSelectedFile(null);
      toast({
        title: "Upload received",
        description: `${summary.fileName} is now moving through the pipeline.`,
      });
    } catch (error) {
      const message = getErrorMessage(error);
      setUploadError(message);
      toast({
        title: "Upload failed",
        description: message,
        variant: "destructive",
      });
    } finally {
      setIsUploading(false);
    }
  };

  const handleRetry = async () => {
    if (!selectedJob) {
      return;
    }

    setIsRetrying(true);

    try {
      const summary = await retryIngestionJob(selectedJob.id);
      startTransition(() => {
        setJobs((current) => [summary, ...current.filter((job) => job.id !== summary.id)]);
        setSelectedJobId(summary.id);
        setPollVersion((current) => current + 1);
      });
      toast({
        title: "Retry queued",
        description: `${summary.fileName} has been sent back through the pipeline.`,
      });
    } catch (error) {
      const message = getErrorMessage(error);
      toast({
        title: "Retry failed",
        description: message,
        variant: "destructive",
      });
    } finally {
      setIsRetrying(false);
    }
  };

  const selectedConfidence = selectedJob?.confidence ?? null;
  const metrics = [
    {
      label: "Recent jobs",
      value: String(jobs.length),
      hint: "Stored in Postgres and synced to the client record",
    },
    {
      label: "In review",
      value: String(jobs.filter((job) => job.status === "NeedsReview").length),
      hint: "Needs attention before quote creation",
    },
    {
      label: "Quotes generated",
      value: String(jobs.filter((job) => job.status === "QuoteGenerated").length),
      hint: "Automatic drafts created successfully",
    },
    {
      label: "Selected confidence",
      value: formatConfidence(selectedConfidence),
      hint: selectedJob ? selectedJob.classification ?? "Waiting on classification" : "No job selected",
    },
  ];

  return (
    <main className="relative min-h-screen overflow-hidden">
      <div className="bg-grid pointer-events-none absolute inset-0 opacity-40" />
      <div className="absolute inset-x-0 top-0 h-[32rem] bg-gradient-to-b from-primary/10 via-transparent to-transparent" />
      <div className="relative mx-auto max-w-7xl px-4 py-8 sm:px-6 lg:px-8">
        <section className="mb-8 overflow-hidden rounded-[2rem] border border-white/60 bg-white/70 p-6 shadow-[0_40px_120px_-60px_rgba(15,23,42,0.4)] backdrop-blur xl:p-8">
          <div className="grid gap-8 lg:grid-cols-[1.5fr_0.9fr] lg:items-end">
            <div className="space-y-5">
              <Badge className="rounded-full px-4 py-1.5">
                Modi / AI document ingestion
              </Badge>
              <div className="space-y-3">
                <h1 className="max-w-3xl text-4xl font-semibold tracking-tight text-foreground sm:text-5xl">
                  Turn a PDF into a quote submission, client record update, and activity in one pass.
                </h1>
                <p className="max-w-2xl text-sm leading-6 text-muted-foreground sm:text-base">
                  This demo mirrors the insurance workflow in a reliable, interview-friendly
                  way: upload a quote submission, watch Modi classify and extract fields,
                  validate the result, and sync it into a live record.
                </p>
              </div>
            </div>
            <div className="grid gap-3 sm:grid-cols-2">
              <div className="rounded-2xl border border-border/70 bg-background/80 p-4">
                <div className="flex items-center gap-2 text-sm font-medium">
                  <Upload className="h-4 w-4 text-primary" />
                  PDF intake
                </div>
                <p className="mt-2 text-xs text-muted-foreground">
                  Native drag-and-drop with no extra upload dependency.
                </p>
              </div>
              <div className="rounded-2xl border border-border/70 bg-background/80 p-4">
                <div className="flex items-center gap-2 text-sm font-medium">
                  <DatabaseZap className="h-4 w-4 text-primary" />
                  Sync layer
                </div>
                <p className="mt-2 text-xs text-muted-foreground">
                  Deterministic API contract to keep the backend swap easy later.
                </p>
              </div>
              <div className="rounded-2xl border border-border/70 bg-background/80 p-4">
                <div className="flex items-center gap-2 text-sm font-medium">
                  <FileCheck2 className="h-4 w-4 text-primary" />
                  Validation
                </div>
                <p className="mt-2 text-xs text-muted-foreground">
                  Block missing quote-critical fields before quote generation.
                </p>
              </div>
              <div className="rounded-2xl border border-border/70 bg-background/80 p-4">
                <div className="flex items-center gap-2 text-sm font-medium">
                  <BarChart3 className="h-4 w-4 text-primary" />
                  Live status
                </div>
                <p className="mt-2 text-xs text-muted-foreground">
                  Polls the selected job until the pipeline reaches a terminal state.
                </p>
              </div>
            </div>
          </div>
        </section>

        <section className="mb-8 grid gap-4 sm:grid-cols-2 xl:grid-cols-4">
          {metrics.map((metric) => (
            <Card key={metric.label} className="border-white/60 bg-white/85 shadow-sm backdrop-blur">
              <CardContent className="p-5">
                <p className="text-xs uppercase tracking-wide text-muted-foreground">
                  {metric.label}
                </p>
                <p className="mt-3 text-3xl font-semibold tracking-tight">{metric.value}</p>
                <p className="mt-2 text-xs text-muted-foreground">{metric.hint}</p>
              </CardContent>
            </Card>
          ))}
        </section>

        <section className="grid gap-6 lg:grid-cols-[420px_minmax(0,1fr)]">
          <div className="space-y-6">
            <UploadDropzone
              error={uploadError}
              file={selectedFile}
              isUploading={isUploading}
              onFileSelected={(file) => {
                setUploadError(null);
                setSelectedFile(file);
              }}
              onClear={() => {
                setSelectedFile(null);
                setUploadError(null);
              }}
              onInvalidFile={(message) => setUploadError(message)}
              onUpload={() => void handleUpload()}
            />
            <JobsList
              jobs={jobs}
              isLoading={jobsLoading}
              onSelectJob={(jobId) => {
                startTransition(() => {
                  setSelectedJobId(jobId);
                });
              }}
              selectedJobId={selectedJobId}
            />
            {uploadError ? (
              <div className="flex items-start gap-3 rounded-2xl border border-red-500/20 bg-red-500/10 px-4 py-3 text-sm text-red-700 dark:text-red-100">
                <AlertCircle className="mt-0.5 h-4 w-4 shrink-0" />
                <p>{uploadError}</p>
              </div>
            ) : null}
          </div>

          <div className="space-y-6">
            <JobDetails job={selectedJob} isRetrying={isRetrying} onRetry={() => void handleRetry()} />
            <div className="flex items-center justify-between rounded-2xl border border-border/70 bg-white/80 px-4 py-3 text-xs text-muted-foreground">
              <span>
                Backend: <strong className="text-foreground">{BACKEND_API_URL}</strong>
              </span>
              <span>Polling every 1.8 seconds on active jobs</span>
            </div>
          </div>
        </section>
      </div>
    </main>
  );
}
