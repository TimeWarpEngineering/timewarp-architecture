// #region Purpose
// Thin browser WebAuthn (passkey) bridge: named exports for on-demand IJSRuntime import(), plus
// a window.Spa.WebAuthn object for optional string-identifier callers.
// #endregion
//
// #region Design
// Converts server-minted options JSON (challenge/user.id as base64url — see
// WebAuthnRegistration/WebAuthnAuthentication.BuildOptionsJson) into the ArrayBuffer shapes
// navigator.credentials.create/get require, and converts the browser binary response back into
// base64url strings matching CompletePasskeyRegistration/CompletePasskeyAuthentication fields.
// Hand-rolled base64url<->ArrayBuffer rather than WebAuthn Level 3 parseCreationOptionsFromJSON /
// toJSON: those trail browser support and this project's TypeScript DOM lib snapshot.
// Task 200: Login/Settings passkey C# imports this module (`./js/features/web-authn.js`) and
// calls the named exports. That path does not require window.Spa. The WebAuthn object remains
// on Spa for Counter-style string identifiers; the host JS initializer still must list Web.Spa
// for Spa.Counter.* (asserted on web-server).
// Task 350: SendJson is the browser leg for ceremony completions that issue the session. Under
// InteractiveServer the handler runs in the circuit and its HttpClient call is server→server, so
// the session Set-Cookie never reached the browser (same hole as task 251 sign-out). fetch here runs
// in the browser in every render mode, so the response's Set-Cookie lands in the browser's own jar.
// It is a raw transport (method, url, body in; status, content type, body out): the C# side
// (BrowserFetchHttpMessageHandler under HttpApiService) owns routes, serialization and problem
// mapping, so this file holds no route strings or contract shapes. Bodies are never logged.
// Task 551: CreateCredential and GetCredential return a typed WebAuthnCeremonyResult instead of
// rejecting into Blazor's JSException wrapper (which glues error.message + "\n" + error.stack and
// appends "undefined" when a DOMException has no stack). Failures carry only error.name and
// error.message — never stack — so .NET maps each DOMException name cleanly.
// #endregion

function base64UrlToBuffer(value: string): ArrayBuffer {
  const padLength = (4 - (value.length % 4)) % 4;
  const padded = (value + "=".repeat(padLength)).replace(/-/g, "+").replace(/_/g, "/");
  const binary = atob(padded);
  const bytes = new Uint8Array(binary.length);
  for (let i = 0; i < binary.length; i++) {
    bytes[i] = binary.charCodeAt(i);
  }
  return bytes.buffer;
}

function bufferToBase64Url(buffer: ArrayBuffer): string {
  const bytes = new Uint8Array(buffer);
  let binary = "";
  for (let i = 0; i < bytes.length; i++) {
    binary += String.fromCharCode(bytes[i]);
  }
  return btoa(binary).replace(/\+/g, "-").replace(/\//g, "_").replace(/=+$/, "");
}

interface CreationOptionsJson {
  challenge: string;
  rp: { id: string; name: string };
  user: { id: string; name: string; displayName: string };
  pubKeyCredParams: { type: string; alg: number }[];
  authenticatorSelection?: { residentKey?: string; userVerification?: string };
  attestation?: string;
  timeout?: number;
  /** WebAuthn Level 3 client hints: "client-device" | "hybrid" | "security-key" */
  hints?: string[];
}

interface RequestOptionsJson {
  challenge: string;
  rpId: string;
  allowCredentials: unknown[];
  userVerification?: string;
  timeout?: number;
  /** WebAuthn Level 3 client hints: "client-device" | "hybrid" | "security-key" */
  hints?: string[];
}

/** When preferHybrid, force hints to hybrid-only so Chrome prioritizes nearby-phone / QR UI. */
function applyHybridPreference<T extends { hints?: string[] }>(options: T, preferHybrid: boolean): T {
  if (!preferHybrid) {
    return options;
  }
  return { ...options, hints: ["hybrid"] };
}

export interface WebAuthnCeremonyResult {
  ok: boolean;
  credentialJson: string | null;
  name: string | null;
  message: string | null;
}

function toCeremonyFailure(error: unknown): WebAuthnCeremonyResult {
  if (error !== null && typeof error === "object") {
    const record = error as { name?: unknown; message?: unknown };
    const name = typeof record.name === "string" && record.name.length > 0 ? record.name : "UnknownError";
    const message = typeof record.message === "string" ? record.message : "";
    return {
      ok: false,
      credentialJson: null,
      name,
      message,
    };
  }

  return {
    ok: false,
    credentialJson: null,
    name: "UnknownError",
    message: typeof error === "string" ? error : "",
  };
}

export function IsSupported(): boolean {
  return typeof window.PublicKeyCredential !== "undefined";
}

// Returns a typed WebAuthnCeremonyResult. On success, credentialJson is a JSON string:
// { credentialId, clientDataJson, attestationObject, authenticatorAttachment, transports } —
// matching CompletePasskeyRegistration.Command / AddPasskey.Command field names.
// authenticatorAttachment is null when the browser does not report it; transports is null when
// getTransports() is unavailable (task 248-001: both are display-only registration-context hints,
// reduced server-side). On failure, returns { ok: false, credentialJson: null, name, message }
// without stack so .NET maps DOMException.name directly.
// preferHybrid: optional; when true, sets hints: ["hybrid"] for cross-device focused UI.
export async function CreateCredential(
  optionsJson: string,
  preferHybrid: boolean = false,
): Promise<WebAuthnCeremonyResult> {
  try {
    if (typeof window.PublicKeyCredential === "undefined" || !navigator.credentials) {
      return {
        ok: false,
        credentialJson: null,
        name: "NotSupportedError",
        message: "WebAuthn is not supported in this browser.",
      };
    }

    const options: CreationOptionsJson = applyHybridPreference(JSON.parse(optionsJson), preferHybrid);

    const publicKey = {
      ...options,
      challenge: base64UrlToBuffer(options.challenge),
      user: {
        ...options.user,
        id: base64UrlToBuffer(options.user.id),
      },
    } as unknown as PublicKeyCredentialCreationOptions;

    const credential = (await navigator.credentials.create({ publicKey })) as PublicKeyCredential | null;
    if (!credential) {
      return {
        ok: false,
        credentialJson: null,
        name: "NotAllowedError",
        message: "No credential was returned by the browser.",
      };
    }

    const response = credential.response as AuthenticatorAttestationResponse;
    const transports =
      typeof response.getTransports === "function" ? response.getTransports() : null;

    return {
      ok: true,
      credentialJson: JSON.stringify({
        credentialId: bufferToBase64Url(credential.rawId),
        clientDataJson: bufferToBase64Url(response.clientDataJSON),
        attestationObject: bufferToBase64Url(response.attestationObject),
        authenticatorAttachment: credential.authenticatorAttachment ?? null,
        transports: transports,
      }),
      name: null,
      message: null,
    };
  } catch (error: unknown) {
    return toCeremonyFailure(error);
  }
}

// Returns a typed WebAuthnCeremonyResult. On success, credentialJson is a JSON string:
// { credentialId, clientDataJson, authenticatorData, signature, userHandle } — matching
// CompletePasskeyAuthentication.Command's field names. userHandle is null when the authenticator
// did not return one. On failure, returns { ok: false, credentialJson: null, name, message }
// without stack so .NET maps DOMException.name directly.
// preferHybrid: optional; when true, sets hints: ["hybrid"] for "Passkeys from a nearby device".
export async function GetCredential(
  optionsJson: string,
  preferHybrid: boolean = false,
): Promise<WebAuthnCeremonyResult> {
  try {
    if (typeof window.PublicKeyCredential === "undefined" || !navigator.credentials) {
      return {
        ok: false,
        credentialJson: null,
        name: "NotSupportedError",
        message: "WebAuthn is not supported in this browser.",
      };
    }

    const options: RequestOptionsJson = applyHybridPreference(JSON.parse(optionsJson), preferHybrid);

    const publicKey = {
      ...options,
      challenge: base64UrlToBuffer(options.challenge),
    } as unknown as PublicKeyCredentialRequestOptions;

    const credential = (await navigator.credentials.get({ publicKey })) as PublicKeyCredential | null;
    if (!credential) {
      return {
        ok: false,
        credentialJson: null,
        name: "NotAllowedError",
        message: "No credential was returned by the browser.",
      };
    }

    const response = credential.response as AuthenticatorAssertionResponse;

    return {
      ok: true,
      credentialJson: JSON.stringify({
        credentialId: bufferToBase64Url(credential.rawId),
        clientDataJson: bufferToBase64Url(response.clientDataJSON),
        authenticatorData: bufferToBase64Url(response.authenticatorData),
        signature: bufferToBase64Url(response.signature),
        userHandle: response.userHandle ? bufferToBase64Url(response.userHandle) : null,
      }),
      name: null,
      message: null,
    };
  } catch (error: unknown) {
    return toCeremonyFailure(error);
  }
}

// Returns a JSON string: { status, contentType, body } — the response for
// BrowserFetchHttpMessageHandler to rebuild. credentials: "include" so the request carries the
// browser's cookies and the response's Set-Cookie is stored by the browser (task 350).
export async function SendJson(
  method: string,
  url: string,
  bodyJson: string | null,
): Promise<string> {
  const response = await fetch(url, {
    method,
    credentials: "include",
    cache: "no-store",
    headers: bodyJson === null
      ? { Accept: "application/json" }
      : { Accept: "application/json", "Content-Type": "application/json; charset=utf-8" },
    body: bodyJson,
  });

  return JSON.stringify({
    status: response.status,
    contentType: response.headers.get("Content-Type"),
    body: await response.text(),
  });
}

export const WebAuthn = {
  IsSupported,
  CreateCredential,
  GetCredential,
};
