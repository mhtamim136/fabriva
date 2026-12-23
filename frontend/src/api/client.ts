export class ApiError<T = unknown> extends Error {
  status: number;
  data: T | null;

  constructor(status: number, message: string, data: T | null = null) {
    super(message);
    this.status = status;
    this.data = data;
  }
}

let unauthorizedHandler: ((reason?: string) => void) | null = null;

export function setUnauthorizedHandler(handler: (reason?: string) => void) {
  unauthorizedHandler = handler;
}

function extractErrorMessage(payload: unknown, fallback: string): string {
  if (!payload || typeof payload !== 'object') return fallback;
  const obj = payload as Record<string, unknown>;
  if (typeof obj.message === 'string' && obj.message.trim()) return obj.message;
  if (obj.errors && typeof obj.errors === 'object') {
    const firstList = Object.values(obj.errors as Record<string, unknown[]>)[0];
    if (Array.isArray(firstList) && typeof firstList[0] === 'string') {
      return firstList[0];
    }
  }
  if (typeof obj.title === 'string') return obj.title;
  return fallback;
}

export async function apiRequest<T>(path: string, init: RequestInit = {}): Promise<T> {
  const isFormData = init.body instanceof FormData;
  const headers = new Headers(init.headers);
  if (!isFormData && init.body && !headers.has('Content-Type')) {
    headers.set('Content-Type', 'application/json');
  }

  const response = await fetch(path, {
    ...init,
    headers,
    credentials: 'include',
  });

  const text = await response.text();
  let parsed: unknown = null;
  if (text) {
    try {
      parsed = JSON.parse(text);
    } catch {
      parsed = { message: text };
    }
  }

  if (!response.ok) {
    if (response.status === 401 && path !== '/api/auth/login' && path !== '/api/auth/me') {
      const msg = extractErrorMessage(parsed, 'Your session expired. Please sign in again.');
      unauthorizedHandler?.(msg === 'Unauthorized' ? 'Your session expired. Please sign in again.' : msg);
    }
    throw new ApiError(
      response.status,
      extractErrorMessage(parsed, `Request failed (${response.status})`),
      parsed,
    );
  }

  return parsed as T;
}
