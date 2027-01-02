// #region Purpose
// Use a same-origin browser request so the sign-in cookie and fetch metadata reach the server in both render modes.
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
