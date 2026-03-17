import type { Metadata } from "next";

import { IngestionDashboard } from "components/ingestion/ingestion-dashboard";

export const metadata: Metadata = {
  title: "Modi | Ingestion",
  description: "AI document ingestion dashboard for quote submissions.",
};

export default function IngestionPage() {
  return <IngestionDashboard />;
}
