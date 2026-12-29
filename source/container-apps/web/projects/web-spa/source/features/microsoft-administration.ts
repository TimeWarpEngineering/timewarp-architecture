// #region Purpose
// Keep antiforgery and one-use cookies in the browser even in an interactive server circuit.
// #endregion

export async function request(path: string, action: string, token: string, revision: string, selected: string[]) {
  const fields = new URLSearchParams({ action, revision, __RequestVerificationToken: token });
  for (const id of selected) fields.append("selected", id);
  const response = await fetch(path, {
    method: action ? "POST" : "GET",
    body: action ? fields : null,
    cache: "no-store",
    mode: "same-origin",
    redirect: "error",
  });
  if (!response.ok && response.status !== 409 && response.status !== 500) {
    throw new Error(`Request failed (${response.status})`);
  }
  return response.json();
}
