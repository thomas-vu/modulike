import React from "react";
import type { Metadata } from "next";

import "app/globals.css";
import { Toaster } from "components/ui/toaster";

export const metadata: Metadata = {
  title: "Modi | AI Document Ingestion",
  description:
    "Demo-grade quote ingestion dashboard for insurance document workflows.",
};

export default function RootLayout({
  children,
}: {
  children: React.ReactNode;
}) {
  return (
    <html lang="en">
      <body>
        {children}
        <Toaster />
      </body>
    </html>
  );
}
