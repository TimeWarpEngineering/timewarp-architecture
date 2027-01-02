// #region Purpose
// Keep capture cookies on the browser origin in both server and WebAssembly render modes.
// #endregion
export async function exchange(path: string, request: unknown): Promise<unknown> {
  const response = await fetch(path, {
    method: "POST",
    mode: "same-origin",
    cache: "no-store",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(request),
  });
  if (!response.ok) throw new Error("Mail Explorer unavailable");
  return response.json();
}
