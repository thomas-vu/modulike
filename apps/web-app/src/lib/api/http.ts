import { BACKEND_API_URL } from "config";

function buildUrl(path: string) {
  const base = BACKEND_API_URL.replace(/\/$/, "");
  const normalizedPath = path.startsWith("/") ? path : `/${path}`;
  return `${base}${normalizedPath}`;
}

function parsePayload(raw: string) {
  if (!raw) {
    return undefined;
  }

  try {
    return JSON.parse(raw);
  } catch {
    return raw;
  }
}

function extractErrorMessage(payload: unknown, fallback: string) {
  if (typeof payload === "string" && payload.trim().length > 0) {
    return payload;
  }

  if (payload && typeof payload === "object") {
    const message = (payload as { message?: unknown }).message;
    if (typeof message === "string" && message.trim().length > 0) {
      return message;
    }
  }

  return fallback;
}

export async function requestJson<T>(
  path: string,
  init: any = {},
): Promise<T> {
  const headers = new Headers(init.headers);

  if (init.body && !(init.body instanceof FormData) && !headers.has("Content-Type")) {
    headers.set("Content-Type", "application/json");
  }

  const response = await fetch(buildUrl(path), {
    ...init,
    headers,
  });

  const raw = await response.text();
  const payload = parsePayload(raw);

  if (!response.ok) {
    throw new Error(
      extractErrorMessage(
        payload,
        response.statusText || `Request failed with status ${response.status}`,
      ),
    );
  }

  return payload as T;
}
