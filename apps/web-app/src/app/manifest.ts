import { MetadataRoute } from "next";

export default function manifest(): MetadataRoute.Manifest {
  return {
    name: "Modi",
    short_name: "Modi",
    description: "AI document ingestion demo for insurance workflows.",
    start_url: "/",
    display: "standalone",
    background_color: "transparent",
    theme_color: "transparent",
    orientation: "portrait",
    scope: "/",
  };
}
