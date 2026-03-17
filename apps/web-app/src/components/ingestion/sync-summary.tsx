"use client";

import type { ReactNode } from "react";
import { Activity, FileCheck2, Paperclip, ShieldCheck, Sparkles } from "lucide-react";

import type { QuoteSubmission, SyncResult } from "lib/api/types";

import { Badge } from "components/ui/badge";
import { Card, CardContent } from "components/ui/card";
import { Separator } from "components/ui/separator";

type SyncSummaryProps = {
  syncResult?: SyncResult | null;
  quoteSubmission?: QuoteSubmission | null;
};

function SummaryItem({
  icon,
  label,
  value,
}: {
  icon: ReactNode;
  label: string;
  value: string;
}) {
  return (
    <div className="rounded-xl border border-border/70 bg-background/80 p-4">
      <div className="flex items-center gap-2 text-xs font-medium uppercase tracking-wide text-muted-foreground">
        {icon}
        {label}
      </div>
      <p className="mt-2 text-sm font-semibold">{value}</p>
    </div>
  );
}

export function SyncSummary({ syncResult, quoteSubmission }: SyncSummaryProps) {
  const quoteRows = quoteSubmission
    ? [
        ["Insured", quoteSubmission.insuredName],
        ["Broker", quoteSubmission.brokerName],
        ["Broker email", quoteSubmission.brokerEmail],
        ["Effective date", quoteSubmission.effectiveDate],
        ["Coverage", quoteSubmission.coverageType],
        ["Limit", quoteSubmission.requestedLimit],
        ["Deductible", quoteSubmission.deductible],
        ["Prior losses", quoteSubmission.priorLossesDeclared],
      ]
    : [];

  return (
    <div className="space-y-4">
      <div className="grid gap-3 md:grid-cols-3">
        <SummaryItem
          icon={<ShieldCheck className="h-4 w-4 text-primary" />}
          label="Client record"
          value={syncResult?.clientRecordName ?? syncResult?.clientRecordId ?? "Pending"}
        />
        <SummaryItem
          icon={<Paperclip className="h-4 w-4 text-primary" />}
          label="Attachment"
          value={syncResult?.attachedDocumentId ?? "Pending"}
        />
        <SummaryItem
          icon={<Activity className="h-4 w-4 text-primary" />}
          label="Activity"
          value={syncResult?.activityId ?? "Pending"}
        />
      </div>

      <Card className="border-border/70 bg-background/80">
        <CardContent className="space-y-4 p-5">
          <div className="flex items-center justify-between gap-3">
            <div>
              <p className="text-sm font-semibold">Quote draft</p>
              <p className="text-xs text-muted-foreground">
                The demo writes a submission draft once validation passes.
              </p>
            </div>
            <Badge variant="outline">
              {quoteSubmission?.status ?? syncResult?.status ?? "Pending"}
            </Badge>
          </div>

          {quoteSubmission ? (
            <div className="grid gap-3 sm:grid-cols-2">
              {quoteRows.map(([label, value]) => (
                <div
                  key={label}
                  className="rounded-xl border border-border/70 bg-card p-4"
                >
                  <p className="text-xs uppercase tracking-wide text-muted-foreground">
                    {label}
                  </p>
                  <p className="mt-2 text-sm font-semibold">{value}</p>
                </div>
              ))}
            </div>
          ) : (
            <div className="rounded-xl border border-dashed border-border/70 bg-muted/30 p-4 text-sm text-muted-foreground">
              Quote submission details will appear once extraction and validation complete.
            </div>
          )}

          {syncResult?.message ? (
            <>
              <Separator />
              <p className="text-sm text-muted-foreground">{syncResult.message}</p>
            </>
          ) : null}

          <div className="flex flex-wrap gap-2 text-xs text-muted-foreground">
            <span className="inline-flex items-center gap-1">
              <Sparkles className="h-3.5 w-3.5 text-primary" />
              AI-assisted automation
            </span>
            {syncResult?.quoteSubmissionId ? (
              <span className="inline-flex items-center gap-1">
                <FileCheck2 className="h-3.5 w-3.5 text-emerald-600" />
                Quote draft linked
              </span>
            ) : null}
          </div>
        </CardContent>
      </Card>
    </div>
  );
}
