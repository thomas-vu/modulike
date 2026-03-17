"use client";

import { CheckCircle2, Circle, Dot, LoaderCircle, TriangleAlert } from "lucide-react";

import type { StageStatus } from "lib/api/types";

import { Badge } from "components/ui/badge";
import { Progress } from "components/ui/progress";
import {
  formatTimestamp,
  stageTone,
} from "lib/ingestion-status";

type JobTimelineProps = {
  stages: StageStatus[];
};

function StageIcon({ status }: { status: StageStatus["status"] }) {
  switch (status) {
    case "complete":
      return <CheckCircle2 className="h-4 w-4 text-emerald-600" />;
    case "running":
      return <LoaderCircle className="h-4 w-4 animate-spin text-primary" />;
    case "blocked":
      return <TriangleAlert className="h-4 w-4 text-amber-600" />;
    case "failed":
      return <Dot className="h-4 w-4 text-red-600" />;
    default:
      return <Circle className="h-4 w-4 text-muted-foreground" />;
  }
}

export function JobTimeline({ stages }: JobTimelineProps) {
  const completed = stages.filter((stage) => stage.status === "complete").length;
  const progress = stages.length > 0 ? Math.round((completed / stages.length) * 100) : 0;

  if (stages.length === 0) {
    return (
      <div className="rounded-2xl border border-dashed border-border/70 bg-muted/30 p-5 text-sm text-muted-foreground">
        Stage history will appear here once the ingestion pipeline starts.
      </div>
    );
  }

  return (
    <div className="space-y-4 rounded-2xl border border-border/70 bg-background/70 p-5">
      <div className="flex items-center justify-between gap-3">
        <div>
          <p className="text-sm font-semibold text-foreground">Pipeline timeline</p>
          <p className="text-xs text-muted-foreground">
            A deterministic run-through of intake, classify, extract, validate, sync, and automate.
          </p>
        </div>
        <Badge variant="outline">{progress}% complete</Badge>
      </div>
      <Progress value={progress} />
      <div className="grid gap-3 md:grid-cols-2 xl:grid-cols-3">
        {stages.map((stage) => (
          <div
            key={stage.name}
            className="rounded-xl border border-border/70 bg-card p-4 shadow-sm"
          >
            <div className="flex items-start justify-between gap-3">
              <div className="flex items-start gap-2">
                <StageIcon status={stage.status} />
                <div className="space-y-1">
                  <p className="font-medium">{stage.name}</p>
                  <p className="text-xs text-muted-foreground">
                    {stage.message ?? "No additional notes"}
                  </p>
                </div>
              </div>
              <Badge className={stageTone(stage.status)}>{stage.status}</Badge>
            </div>
            <div className="mt-3 flex flex-wrap gap-3 text-xs text-muted-foreground">
              <span>Started {formatTimestamp(stage.startedAt)}</span>
              <span>Completed {formatTimestamp(stage.completedAt)}</span>
            </div>
          </div>
        ))}
      </div>
    </div>
  );
}
