"use client";

import { CheckCircle2, TriangleAlert } from "lucide-react";

import type { ValidationIssue } from "lib/api/types";

import { Alert, AlertDescription, AlertTitle } from "components/ui/alert";
import { Badge } from "components/ui/badge";
import {
  validationTone,
} from "lib/ingestion-status";

type ValidationIssuesProps = {
  issues: ValidationIssue[];
};

export function ValidationIssues({ issues }: ValidationIssuesProps) {
  if (issues.length === 0) {
    return (
      <Alert className="border-emerald-500/20 bg-emerald-500/10 text-emerald-900 dark:text-emerald-100">
        <CheckCircle2 className="h-4 w-4 text-emerald-600" />
        <AlertTitle>No validation blockers</AlertTitle>
        <AlertDescription>
          The extracted data satisfied the required quote submission rules.
        </AlertDescription>
      </Alert>
    );
  }

  return (
    <div className="space-y-3">
      {issues.map((issue) => (
        <Alert
          key={`${issue.field}-${issue.message}`}
          className="border-border/70 bg-background/80"
        >
          <TriangleAlert className="h-4 w-4 text-amber-600" />
          <div className="space-y-3">
            <div className="flex flex-wrap items-center gap-2">
              <AlertTitle className="mb-0">{issue.field}</AlertTitle>
              <Badge className={validationTone(issue.severity)}>
                {issue.severity}
              </Badge>
            </div>
            <AlertDescription>{issue.message}</AlertDescription>
            {issue.confidence !== undefined && issue.confidence !== null ? (
              <p className="text-xs text-muted-foreground">
                Confidence {Math.round(issue.confidence * 100)}%
              </p>
            ) : null}
          </div>
        </Alert>
      ))}
    </div>
  );
}
