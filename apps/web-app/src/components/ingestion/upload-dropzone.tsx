"use client";

import { useRef, useState } from "react";
import {
  FileText,
  LoaderCircle,
  UploadCloud,
  XCircle,
} from "lucide-react";

import { Badge } from "components/ui/badge";
import { Button } from "components/ui/button";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "components/ui/card";
import { cn } from "lib/utils";

type UploadDropzoneProps = {
  file: File | null;
  error: string | null;
  isUploading: boolean;
  onFileSelected: (file: File) => void;
  onInvalidFile: (message: string) => void;
  onClear: () => void;
  onUpload: () => void;
};

function isPdf(file: File) {
  return file.type === "application/pdf" || file.name.toLowerCase().endsWith(".pdf");
}

export function UploadDropzone({
  file,
  error,
  isUploading,
  onFileSelected,
  onInvalidFile,
  onClear,
  onUpload,
}: UploadDropzoneProps) {
  const inputRef = useRef<HTMLInputElement | null>(null);
  const [isDragging, setIsDragging] = useState(false);

  const pickFile = () => {
    inputRef.current?.click();
  };

  const handleFiles = (list: FileList | null) => {
    const nextFile = list?.[0];
    if (!nextFile) {
      return;
    }

    if (!isPdf(nextFile)) {
      onInvalidFile("Only PDF documents are supported in this demo.");
      return;
    }

    onFileSelected(nextFile);
  };

  return (
    <Card className="border-white/60 bg-white/90 shadow-[0_24px_70px_-36px_rgba(15,23,42,0.45)] backdrop-blur">
      <CardHeader className="space-y-3 border-b border-border/60 bg-gradient-to-br from-slate-50 to-blue-50/60">
        <div className="flex items-center justify-between gap-3">
          <div>
            <CardTitle className="text-xl">Ingest a quote submission</CardTitle>
            <CardDescription className="max-w-md">
              Drag a PDF into the drop zone or browse locally. Modi will classify,
              extract, validate, and sync the submission.
            </CardDescription>
          </div>
          <Badge variant="outline" className="rounded-full px-3 py-1">
            PDF only
          </Badge>
        </div>
      </CardHeader>
      <CardContent className="space-y-4 pt-6">
        <div
          className={cn(
            "group rounded-2xl border-2 border-dashed p-6 transition-colors",
            isDragging
              ? "border-primary bg-primary/5"
              : "border-border/70 bg-white/70",
          )}
          onDragEnter={(event) => {
            event.preventDefault();
            setIsDragging(true);
          }}
          onDragOver={(event) => {
            event.preventDefault();
            setIsDragging(true);
          }}
          onDragLeave={(event) => {
            event.preventDefault();
            setIsDragging(false);
          }}
          onDrop={(event) => {
            event.preventDefault();
            setIsDragging(false);
            handleFiles(event.dataTransfer.files);
          }}
          role="button"
          tabIndex={0}
          onClick={pickFile}
          onKeyDown={(event) => {
            if (event.key === "Enter" || event.key === " ") {
              event.preventDefault();
              pickFile();
            }
          }}
        >
          <input
            ref={inputRef}
            accept="application/pdf"
            className="hidden"
            data-testid="ingestion-file-input"
            onChange={(event) => handleFiles(event.target.files)}
            type="file"
          />
          <div className="flex flex-col gap-4 sm:flex-row sm:items-center sm:justify-between">
            <div className="space-y-2">
              <div className="inline-flex h-12 w-12 items-center justify-center rounded-2xl bg-primary/10 text-primary">
                <UploadCloud className="h-6 w-6" />
              </div>
              <div className="space-y-1">
                <p className="text-lg font-semibold text-foreground">
                  Drop a PDF here
                </p>
                <p className="max-w-lg text-sm text-muted-foreground">
                  Scanned or digital PDFs work well. The demo pipeline will keep the
                  extracted values deterministic so the workflow is reliable to show.
                </p>
              </div>
            </div>
            <div className="space-y-2 text-sm text-muted-foreground">
              <p>Supported output:</p>
              <ul className="space-y-1">
                <li className="flex items-center gap-2">
                  <FileText className="h-4 w-4 text-primary" />
                  Quote submission
                </li>
                <li className="flex items-center gap-2">
                  <FileText className="h-4 w-4 text-primary" />
                  Client record sync
                </li>
                <li className="flex items-center gap-2">
                  <FileText className="h-4 w-4 text-primary" />
                  Activity and attachment creation
                </li>
              </ul>
            </div>
          </div>
        </div>

        {error ? (
          <div className="flex items-start gap-3 rounded-xl border border-red-500/20 bg-red-500/10 px-4 py-3 text-sm text-red-700 dark:text-red-200">
            <XCircle className="mt-0.5 h-4 w-4 shrink-0" />
            <p>{error}</p>
          </div>
        ) : null}

        {file ? (
          <div className="flex flex-col gap-3 rounded-xl border border-border/70 bg-muted/40 p-4 sm:flex-row sm:items-center sm:justify-between">
            <div className="space-y-1">
              <p className="text-sm font-semibold">{file.name}</p>
              <p className="text-xs text-muted-foreground">
                {Math.max(1, Math.round(file.size / 1024))} KB ready to ingest
              </p>
            </div>
            <div className="flex flex-wrap items-center gap-2">
              <Badge className="rounded-full">Selected</Badge>
              <Button
                aria-label="Clear selected file"
                onClick={(event) => {
                  event.stopPropagation();
                  onClear();
                }}
                type="button"
                variant="ghost"
              >
                Clear
              </Button>
            </div>
          </div>
        ) : null}

        <div className="flex flex-col gap-3 sm:flex-row">
          <Button
            className="sm:flex-1"
            onClick={onUpload}
            disabled={!file || isUploading}
            type="button"
          >
            {isUploading ? (
              <>
                <LoaderCircle className="mr-2 h-4 w-4 animate-spin" />
                Uploading
              </>
            ) : (
              <>
                <UploadCloud className="mr-2 h-4 w-4" />
                Start ingestion
              </>
            )}
          </Button>
          <Button onClick={pickFile} type="button" variant="outline">
            Browse files
          </Button>
        </div>
      </CardContent>
    </Card>
  );
}
