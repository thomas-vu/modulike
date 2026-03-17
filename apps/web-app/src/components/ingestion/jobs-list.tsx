"use client";

import { ArrowRight, Clock3 } from "lucide-react";

import type { IngestionJobSummary } from "lib/api/types";

import { Badge } from "components/ui/badge";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "components/ui/card";
import { ScrollArea } from "components/ui/scroll-area";
import {
  formatTimestamp,
  jobStatusTone,
} from "lib/ingestion-status";
import { cn } from "lib/utils";

type JobsListProps = {
  jobs: IngestionJobSummary[];
  selectedJobId: string | null;
  isLoading: boolean;
  onSelectJob: (jobId: string) => void;
};

export function JobsList({
  jobs,
  selectedJobId,
  isLoading,
  onSelectJob,
}: JobsListProps) {
  return (
    <Card className="border-white/60 bg-white/90 shadow-[0_20px_60px_-36px_rgba(15,23,42,0.35)] backdrop-blur">
      <CardHeader className="border-b border-border/60">
        <div className="flex items-start justify-between gap-4">
          <div>
            <CardTitle className="text-xl">Recent jobs</CardTitle>
            <CardDescription>
              Live queue snapshots from the ingestion service.
            </CardDescription>
          </div>
          <Badge variant="outline" className="rounded-full">
            {jobs.length} items
          </Badge>
        </div>
      </CardHeader>
      <CardContent className="pt-6">
        {isLoading ? (
          <div className="space-y-3">
            <div className="h-16 animate-pulse rounded-xl bg-muted/50" />
            <div className="h-16 animate-pulse rounded-xl bg-muted/50" />
            <div className="h-16 animate-pulse rounded-xl bg-muted/50" />
          </div>
        ) : jobs.length === 0 ? (
          <div className="rounded-xl border border-dashed border-border/70 bg-muted/30 p-6 text-sm text-muted-foreground">
            No jobs yet. Upload a PDF to create the first ingestion run.
          </div>
        ) : (
          <ScrollArea className="h-[28rem] pr-3">
            <div className="space-y-3">
              {jobs.map((job) => {
                const selected = job.id === selectedJobId;

                return (
                  <button
                    key={job.id}
                    className={cn(
                      "w-full rounded-2xl border p-4 text-left transition-all hover:-translate-y-0.5 hover:shadow-md",
                      selected
                        ? "border-primary bg-primary/5 shadow-[0_18px_50px_-36px_rgba(37,99,235,0.45)]"
                        : "border-border/70 bg-background/80",
                    )}
                    onClick={() => onSelectJob(job.id)}
                    type="button"
                  >
                    <div className="flex items-start justify-between gap-3">
                      <div className="space-y-2">
                        <div className="flex flex-wrap items-center gap-2">
                          <p className="font-semibold text-foreground">
                            {job.fileName}
                          </p>
                          <Badge className={jobStatusTone(job.status)}>
                            {job.status}
                          </Badge>
                        </div>
                        <p className="text-sm text-muted-foreground">
                          {job.classification ?? "Waiting for classification"}
                        </p>
                      </div>
                      <ArrowRight className="mt-1 h-4 w-4 text-muted-foreground" />
                    </div>
                    <div className="mt-3 flex flex-wrap items-center gap-3 text-xs text-muted-foreground">
                      <span className="inline-flex items-center gap-1">
                        <Clock3 className="h-3.5 w-3.5" />
                        {formatTimestamp(job.createdAt)}
                      </span>
                      <span>{job.submissionType}</span>
                      <span>
                        {job.confidence !== undefined && job.confidence !== null
                          ? `Confidence ${Math.round(job.confidence * 100)}%`
                          : "Confidence pending"}
                      </span>
                    </div>
                  </button>
                );
              })}
            </div>
          </ScrollArea>
        )}
      </CardContent>
    </Card>
  );
}
