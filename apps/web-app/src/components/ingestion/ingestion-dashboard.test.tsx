import { act } from "react-dom/test-utils";
import { afterEach, beforeEach, describe, expect, it, jest } from "@jest/globals";
import { render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";

import { IngestionDashboard } from "components/ingestion/ingestion-dashboard";
import type { IngestionJobDetails, IngestionJobSummary } from "lib/api/types";

const fetchMock = jest.fn<typeof fetch>();
const originalFetch = global.fetch;

function jsonResponse(payload: unknown) {
  return Promise.resolve(
    {
      ok: true,
      status: 200,
      statusText: "OK",
      text: async () => JSON.stringify(payload),
    } as Response,
  );
}

function createSummary(overrides: Partial<IngestionJobSummary> = {}): IngestionJobSummary {
  return {
    id: "job-1",
    fileName: "submission.pdf",
    submissionType: "quote",
    status: "Uploaded",
    classification: "QuoteSubmission",
    confidence: 0.91,
    createdAt: "2026-03-17T10:00:00.000Z",
    updatedAt: "2026-03-17T10:00:00.000Z",
    ...overrides,
  };
}

function createDetails(overrides: Partial<IngestionJobDetails> = {}): IngestionJobDetails {
  return {
    ...createSummary(overrides),
    stages: [
      {
        name: "Intake",
        status: "complete",
        startedAt: "2026-03-17T10:00:00.000Z",
        completedAt: "2026-03-17T10:00:01.000Z",
      },
      {
        name: "Classify",
        status: "complete",
        startedAt: "2026-03-17T10:00:01.000Z",
        completedAt: "2026-03-17T10:00:02.000Z",
      },
      {
        name: "Extract",
        status: "running",
        startedAt: "2026-03-17T10:00:02.000Z",
        completedAt: null,
      },
    ],
    extractedFields: {
      insuredName: "Acme Insurance",
      brokerEmail: "broker@example.com",
      requestedLimit: "1000000",
    },
    validationIssues: [],
    syncResult: null,
    quoteSubmission: null,
    processingMessage: "Working through the quote pipeline.",
    sourceTextPreview: null,
    ...overrides,
  };
}

beforeEach(() => {
  jest.useFakeTimers();
  fetchMock.mockReset();
  Object.defineProperty(global, "fetch", {
    configurable: true,
    writable: true,
    value: fetchMock,
  });
});

afterEach(() => {
  jest.clearAllTimers();
  jest.useRealTimers();
  Object.defineProperty(global, "fetch", {
    configurable: true,
    writable: true,
    value: originalFetch,
  });
});

describe("IngestionDashboard", () => {
  it("uploads a PDF and advances a job to the terminal success state", async () => {
    const user = userEvent.setup({ advanceTimers: jest.advanceTimersByTime });
    const file = new File(["%PDF-1.4 demo"], "submission.pdf", {
      type: "application/pdf",
    });

    fetchMock
      .mockImplementationOnce(() => jsonResponse([]))
      .mockImplementationOnce(() => jsonResponse(createSummary()))
      .mockImplementationOnce(() => jsonResponse(createDetails({ status: "Uploaded" })))
      .mockImplementationOnce(() =>
        jsonResponse(
          createDetails({
            status: "QuoteGenerated",
            stages: [
              {
                name: "Intake",
                status: "complete",
                startedAt: "2026-03-17T10:00:00.000Z",
                completedAt: "2026-03-17T10:00:01.000Z",
              },
              {
                name: "Classify",
                status: "complete",
                startedAt: "2026-03-17T10:00:01.000Z",
                completedAt: "2026-03-17T10:00:02.000Z",
              },
              {
                name: "Extract",
                status: "complete",
                startedAt: "2026-03-17T10:00:02.000Z",
                completedAt: "2026-03-17T10:00:03.000Z",
              },
              {
                name: "Validate",
                status: "complete",
                startedAt: "2026-03-17T10:00:03.000Z",
                completedAt: "2026-03-17T10:00:04.000Z",
              },
            ],
            syncResult: {
              clientRecordId: "client-7",
              clientRecordName: "Acme Insurance",
              attachedDocumentId: "doc-12",
              activityId: "activity-9",
              quoteSubmissionId: "quote-55",
              status: "Synced",
              message: "Synced to the demo client record.",
            },
            quoteSubmission: {
              id: "quote-55",
              status: "Draft",
              insuredName: "Acme Insurance",
              brokerName: "Northstar Brokerage",
              brokerEmail: "broker@example.com",
              effectiveDate: "2026-04-01",
              businessDescription: "Commercial office package",
              riskAddress: "100 Main St",
              coverageType: "Property",
              requestedLimit: "$1,000,000",
              deductible: "$5,000",
              priorLossesDeclared: "No",
            },
          }),
        ),
      );

    render(<IngestionDashboard />);

    await waitFor(() => expect(fetchMock).toHaveBeenCalledTimes(1));

    const input = screen.getByTestId("ingestion-file-input");
    await user.upload(input, file);
    await user.click(screen.getByRole("button", { name: /start ingestion/i }));

    await waitFor(() =>
      expect(fetchMock.mock.calls.some(([, init]) => init?.method === "POST")).toBe(true),
    );

    await act(async () => {
      await Promise.resolve();
    });

    await waitFor(() =>
      expect(
        fetchMock.mock.calls.some(([url]) =>
          String(url).endsWith("/api/ingestion/jobs/job-1"),
        ),
      ).toBe(true),
    );

    await act(async () => {
      jest.advanceTimersByTime(1800);
    });

    await waitFor(() =>
      expect(
        fetchMock.mock.calls.filter(([url]) =>
          String(url).endsWith("/api/ingestion/jobs/job-1"),
        ).length,
      ).toBeGreaterThanOrEqual(2),
    );
    expect(screen.getAllByText("QuoteGenerated").length).toBeGreaterThan(0);

    await user.click(screen.getByText("Sync"));
    expect(screen.getByText("Synced to the demo client record.")).toBeTruthy();
    expect(screen.getAllByText("Acme Insurance").length).toBeGreaterThan(0);
  });

  it("renders validation issues and retries a blocked job", async () => {
    const user = userEvent.setup({ advanceTimers: jest.advanceTimersByTime });

    fetchMock
      .mockImplementationOnce(() =>
        jsonResponse([createSummary({ id: "job-2", status: "NeedsReview" })]),
      )
      .mockImplementationOnce(() =>
        jsonResponse(
          createDetails({
            id: "job-2",
            status: "NeedsReview",
            validationIssues: [
              {
                field: "brokerEmail",
                severity: "blocking",
                message: "Broker email is required before quote generation.",
              },
            ],
            stages: [
              {
                name: "Intake",
                status: "complete",
                startedAt: "2026-03-17T10:00:00.000Z",
                completedAt: "2026-03-17T10:00:01.000Z",
              },
              {
                name: "Validate",
                status: "blocked",
                startedAt: "2026-03-17T10:00:02.000Z",
                completedAt: null,
                message: "Missing required fields",
              },
            ],
            processingMessage: "Validation blocked the quote pipeline.",
          }),
        ),
      )
      .mockImplementationOnce(() =>
        jsonResponse(
          createSummary({
            id: "job-2",
            status: "Uploaded",
            updatedAt: "2026-03-17T10:01:00.000Z",
          }),
        ),
      )
      .mockImplementationOnce(() =>
        jsonResponse(
          createDetails({
            id: "job-2",
            status: "Uploaded",
            validationIssues: [],
            processingMessage: "Retry accepted and the pipeline restarted.",
          }),
        ),
      )
      .mockImplementationOnce(() =>
        jsonResponse(
          createDetails({
            id: "job-2",
            status: "QuoteGenerated",
            validationIssues: [],
            syncResult: {
              clientRecordId: "client-22",
              clientRecordName: "Acme Insurance",
              attachedDocumentId: "doc-22",
              activityId: "activity-22",
              quoteSubmissionId: "quote-22",
              status: "Synced",
              message: "Sync complete after retry.",
            },
            quoteSubmission: {
              id: "quote-22",
              status: "Draft",
              insuredName: "Acme Insurance",
              brokerName: "Northstar Brokerage",
              brokerEmail: "broker@example.com",
              effectiveDate: "2026-04-01",
              businessDescription: "Commercial office package",
              riskAddress: "100 Main St",
              coverageType: "Property",
              requestedLimit: "$1,000,000",
              deductible: "$5,000",
              priorLossesDeclared: "No",
            },
          }),
        ),
      );

    render(<IngestionDashboard />);

    await waitFor(() => expect(fetchMock).toHaveBeenCalledTimes(1));

    await act(async () => {
      await Promise.resolve();
    });

    await waitFor(() =>
      expect(screen.getByRole("button", { name: /retry ingestion/i })).toBeTruthy(),
    );
    await user.click(screen.getByRole("tab", { name: /validation/i }));

    await waitFor(() =>
      expect(
        screen.getByText("Broker email is required before quote generation."),
      ).toBeTruthy(),
    );
    await user.click(screen.getByRole("button", { name: /retry ingestion/i }));

    await waitFor(() =>
      expect(
        fetchMock.mock.calls.some(([url, init]) =>
          String(url).endsWith("/api/ingestion/jobs/job-2/retry") && init?.method === "POST",
        ),
      ).toBe(true),
    );

    await act(async () => {
      await Promise.resolve();
    });

    await waitFor(() =>
      expect(
        fetchMock.mock.calls.filter(([url]) =>
          String(url).endsWith("/api/ingestion/jobs/job-2"),
        ).length,
      ).toBeGreaterThanOrEqual(2),
    );

    await act(async () => {
      jest.advanceTimersByTime(1800);
    });

    await waitFor(() =>
      expect(
        fetchMock.mock.calls.filter(([url]) =>
          String(url).endsWith("/api/ingestion/jobs/job-2"),
        ).length,
      ).toBeGreaterThanOrEqual(3),
    );
    expect(screen.getAllByText("QuoteGenerated").length).toBeGreaterThan(0);

    await user.click(screen.getByText("Sync"));
    expect(screen.getByText("Sync complete after retry.")).toBeTruthy();
  });
});
