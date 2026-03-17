"use client";

import { RefreshCcw, ShieldCheck, Sparkles } from "lucide-react";

import type { IngestionJobDetails } from "lib/api/types";

import { Badge } from "components/ui/badge";
import { Button } from "components/ui/button";
import {
  Card,
  CardContent,
  CardDescription,
  CardHeader,
  CardTitle,
} from "components/ui/card";
import {
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
} from "components/ui/table";
import { Tabs, TabsContent, TabsList, TabsTrigger } from "components/ui/tabs";
import { SyncSummary } from "components/ingestion/sync-summary";
import { ValidationIssues } from "components/ingestion/validation-issues";
import { JobTimeline } from "components/ingestion/job-timeline";
import {
  formatConfidence,
  formatFieldValue,
  formatTimestamp,
  jobStatusTone,
} from "lib/ingestion-status";
import { cn } from "lib/utils";

type JobDetailsProps = {
  job: IngestionJobDetails | null;
  isRetrying: boolean;
  onRetry: () => void;
};

const retryableStatuses = new Set(["NeedsReview", "Failed", "Unsupported"]);

function StatCard({
  label,
  value,
  hint,
}: {
  label: string;
  value: string;
  hint?: string;
}) {
  return (
    <div className="rounded-xl border border-border/70 bg-background/80 p-4">
      <p className="text-xs uppercase tracking-wide text-muted-foreground">{label}</p>
      <p className="mt-2 text-sm font-semibold">{value}</p>
      {hint ? <p className="mt-1 text-xs text-muted-foreground">{hint}</p> : null}
    </div>
  );
}

export function JobDetails({ job, isRetrying, onRetry }: JobDetailsProps) {
  if (!job) {
    return (
      <Card className="border-white/60 bg-white/90 shadow-[0_24px_70px_-36px_rgba(15,23,42,0.35)] backdrop-blur">
        <CardHeader className="border-b border-border/60 bg-gradient-to-br from-slate-50 to-blue-50/60">
          <CardTitle className="text-xl">Ingestion details</CardTitle>
          <CardDescription>
            Select a job from the list to inspect extraction, validation, and sync output.
          </CardDescription>
        </CardHeader>
        <CardContent className="pt-6">
          <div className="rounded-2xl border border-dashed border-border/70 bg-muted/30 p-8 text-sm text-muted-foreground">
            Once the first PDF is uploaded, the selected job will appear here.
          </div>
        </CardContent>
      </Card>
    );
  }

  const canRetry = retryableStatuses.has(job.status);
  const fieldEntries = Object.entries(job.extractedFields).sort(([left], [right]) =>
    left.localeCompare(right),
  );

  return (
    <Card className="border-white/60 bg-white/90 shadow-[0_24px_70px_-36px_rgba(15,23,42,0.35)] backdrop-blur">
      <CardHeader className="space-y-4 border-b border-border/60 bg-gradient-to-br from-slate-50 via-white to-blue-50/60">
        <div className="flex flex-col gap-4 lg:flex-row lg:items-start lg:justify-between">
          <div className="space-y-3">
            <div className="flex flex-wrap items-center gap-2">
              <Badge className={cn("rounded-full", jobStatusTone(job.status))}>
                {job.status}
              </Badge>
              <Badge variant="outline" className="rounded-full">
                {job.submissionType}
              </Badge>
              <Badge variant="outline" className="rounded-full">
                {job.classification ?? "Unclassified"}
              </Badge>
            </div>
            <div className="space-y-2">
              <CardTitle className="text-2xl">{job.fileName}</CardTitle>
              <CardDescription className="max-w-2xl">
                Created {formatTimestamp(job.createdAt)} and updated{" "}
                {formatTimestamp(job.updatedAt)}. Modi keeps the pipeline deterministic so
                interview demos remain reliable.
              </CardDescription>
            </div>
          </div>
          <div className="flex flex-wrap items-center gap-2">
            {canRetry ? (
              <Button onClick={onRetry} disabled={isRetrying} type="button" variant="outline">
                <RefreshCcw className={cn("mr-2 h-4 w-4", isRetrying && "animate-spin")} />
                {isRetrying ? "Retrying" : "Retry ingestion"}
              </Button>
            ) : null}
          </div>
        </div>

        <JobTimeline stages={job.stages} />
      </CardHeader>

      <CardContent className="pt-6">
        <Tabs defaultValue="overview" className="space-y-4">
          <TabsList className="grid w-full grid-cols-2 sm:grid-cols-4">
            <TabsTrigger value="overview">Overview</TabsTrigger>
            <TabsTrigger value="extraction">Extraction</TabsTrigger>
            <TabsTrigger value="validation">Validation</TabsTrigger>
            <TabsTrigger value="sync">Sync</TabsTrigger>
          </TabsList>

          <TabsContent value="overview" className="space-y-4">
            <div className="grid gap-3 md:grid-cols-3">
              <StatCard
                label="Confidence"
                value={formatConfidence(job.confidence)}
                hint="Classifier + extractor confidence"
              />
              <StatCard
                label="Processing note"
                value={job.processingMessage ?? "Processing continues through the pipeline."}
              />
              <StatCard
                label="Extracted fields"
                value={`${fieldEntries.length} items`}
                hint="Structured values available for sync"
              />
            </div>

            <div className="grid gap-3 md:grid-cols-2">
              <div className="rounded-2xl border border-border/70 bg-background/80 p-5">
                <div className="flex items-center gap-2 text-sm font-semibold">
                  <Sparkles className="h-4 w-4 text-primary" />
                  Automation outcome
                </div>
                <p className="mt-2 text-sm text-muted-foreground">
                  The document will attach to the client record, create an activity, and
                  generate a quote submission draft once the validation stage clears.
                </p>
              </div>
              <div className="rounded-2xl border border-border/70 bg-background/80 p-5">
                <div className="flex items-center gap-2 text-sm font-semibold">
                  <ShieldCheck className="h-4 w-4 text-primary" />
                  Document workflow
                </div>
                <p className="mt-2 text-sm text-muted-foreground">
                  Uploaded PDF, deterministic classification, extraction, validation,
                  sync, and quote creation all stay visible for the demo.
                </p>
              </div>
            </div>
          </TabsContent>

          <TabsContent value="extraction" className="space-y-4">
            {fieldEntries.length > 0 ? (
              <Table>
                <TableHeader>
                  <TableRow>
                    <TableHead>Field</TableHead>
                    <TableHead>Value</TableHead>
                  </TableRow>
                </TableHeader>
                <TableBody>
                  {fieldEntries.map(([key, value]) => (
                    <TableRow key={key}>
                      <TableCell className="w-1/3 font-medium">{key}</TableCell>
                      <TableCell>{formatFieldValue(value)}</TableCell>
                    </TableRow>
                  ))}
                </TableBody>
              </Table>
            ) : (
              <div className="rounded-2xl border border-dashed border-border/70 bg-muted/30 p-6 text-sm text-muted-foreground">
                No structured fields were returned yet.
              </div>
            )}
          </TabsContent>

          <TabsContent value="validation" className="space-y-4">
            <ValidationIssues issues={job.validationIssues} />
          </TabsContent>

          <TabsContent value="sync" className="space-y-4">
            <SyncSummary
              quoteSubmission={job.quoteSubmission}
              syncResult={job.syncResult}
            />
          </TabsContent>
        </Tabs>
      </CardContent>
    </Card>
  );
}
