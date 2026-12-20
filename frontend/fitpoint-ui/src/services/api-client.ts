import type { ProblemDetails } from '@/types/api';

const BASE_URL = '/api/v1';

export class ApiError extends Error {
  readonly status: number;
  readonly type: string | undefined;
  readonly detail: string | undefined;
  readonly errors: Record<string, string[]> | undefined;

  constructor(status: number, problem: ProblemDetails) {
    super(problem.title ?? `Anfrage fehlgeschlagen (${status})`);
    this.name = 'ApiError';
    this.status = status;
    this.type = problem.type;
    this.detail = problem.detail;
    this.errors = problem.errors;
  }

  /** Das Problem-Type kann eine URI sein, verglichen wird das letzte Segment. */
  hasType(type: string): boolean {
    return this.type === type || (this.type?.endsWith(`/${type}`) ?? false);
  }
}

/** Feldfehler aus einer ValidationProblemDetails-Antwort (Feldname ohne Beachtung der Groß-/Kleinschreibung). */
export function fieldErrors(error: unknown, name: string): string[] | undefined {
  if (!(error instanceof ApiError) || !error.errors) return undefined;
  const key = Object.keys(error.errors).find((k) => k.toLowerCase() === name.toLowerCase());
  return key ? error.errors[key] : undefined;
}

export class MissingTokenError extends Error {
  constructor() {
    super('Die Oberfläche muss aus FitPoint.exe gestartet werden.');
    this.name = 'MissingTokenError';
  }
}

async function readProblem(response: Response): Promise<ProblemDetails> {
  try {
    return (await response.json()) as ProblemDetails; // ProblemDetails laut API-Vertrag
  } catch {
    return { title: `Anfrage fehlgeschlagen (${response.status})` };
  }
}

/**
 * Ruft die lokale API auf; `as: 'text'` liefert den Antworttext unverändert (z. B. importierte Originale),
 * `as: 'blob'` die Bytes (z. B. Anhänge).
 */
export async function request<T>(
  method: string,
  path: string,
  body?: unknown,
  as: 'json' | 'text' | 'blob' = 'json',
): Promise<T> {
  const token = window.fitpoint?.apiToken;
  if (!token) throw new MissingTokenError();

  const headers: Record<string, string> = { 'X-FitPoint-Token': token };
  if (body !== undefined) headers['Content-Type'] = 'application/json';

  const response = await fetch(`${BASE_URL}${path}`, {
    method,
    headers,
    body: body === undefined ? undefined : JSON.stringify(body),
  });

  if (!response.ok) {
    const problem = await readProblem(response);
    const error = new ApiError(response.status, problem);
    if (response.status === 409 && error.hasType('database-not-configured')) {
      window.location.hash = '#/setup';
    }
    throw error;
  }
  if (response.status === 204) return undefined as T; // kein Inhalt, T ist dann void
  if (as === 'text') return (await response.text()) as T;
  if (as === 'blob') return (await response.blob()) as T;
  return (await response.json()) as T; // Form laut API-Vertrag
}
