// #region Purpose
// Registers the agent tools (palette actions, navigate, page tools, page_context) with the
// browser model context so an external agent can call them.
// #endregion
//
// #region Design
// document.modelContext.registerTool is the current WebMCP entry, with an AbortSignal so the next
// page replaces the previous tools. navigator.modelContext is the older alias. provideContext is
// the earlier one-shot API. When none of those exist the call returns available false and
// registered 0. The page-load script may already have registered navigate; abort that handle
// before registerTool, and retry a rejected call once, or the shared name throws. execute posts
// the arguments to .NET InvokeTool and parses the JSON result.
// webMcpToolAnnotations carries the tool hints .NET decided (WebMcpToolHints); it is registered as
// the tool's annotations. A null hint and a false readOnlyHint or untrustedContentHint are left
// out, so the browser applies its own default.
// The server still authorizes every endpoint the store handler calls.
// #endregion

interface WebMcpHost {
  invokeMethodAsync(methodName: string, name: string, argumentsJson: string): Promise<string>;
}

interface WebMcpToolAnnotationsJson {
  title?: string | null;
  readOnlyHint?: boolean;
  destructiveHint?: boolean | null;
  openWorldHint?: boolean | null;
  untrustedContentHint?: boolean;
}

interface WebMcpToolAnnotations {
  title?: string;
  readOnlyHint?: true;
  destructiveHint?: boolean;
  openWorldHint?: boolean;
  untrustedContentHint?: true;
}

interface WebMcpTool {
  name: string;
  description: string;
  inputSchemaJson: string;
  webMcpToolAnnotations?: WebMcpToolAnnotationsJson | null;
}

interface WebMcpRegisteredTool {
  name: string;
  description: string;
  inputSchema: unknown;
  annotations?: WebMcpToolAnnotations;
  execute: (input: Record<string, unknown> | undefined) => Promise<unknown>;
}

interface WebMcpModelContext {
  registerTool?: (tool: WebMcpRegisteredTool, options?: { signal?: AbortSignal }) => void | Promise<void>;
  provideContext?: (context: { tools: WebMcpRegisteredTool[] }) => void;
}

interface WebMcpApplyResult {
  available: boolean;
  registered: number;
}

let controller: AbortController | null = null;

export async function Replace(host: WebMcpHost, tools: WebMcpTool[]): Promise<WebMcpApplyResult> {
  const modelContext = resolveModelContext();
  if (!modelContext) {
    return { available: false, registered: 0 };
  }

  abortPageLoad();
  const registeredTools = tools.map((tool) => toRegisteredTool(host, tool));
  if (typeof modelContext.registerTool === "function") {
    controller?.abort();
    controller = new AbortController();
    const signal = controller.signal;
    for (const tool of registeredTools) {
      await registerOne(modelContext, tool, signal);
    }

    return { available: true, registered: registeredTools.length };
  }

  if (typeof modelContext.provideContext === "function") {
    modelContext.provideContext({ tools: registeredTools });
    return { available: true, registered: registeredTools.length };
  }

  return { available: false, registered: 0 };
}

function abortPageLoad(): void {
  const pageLoad = window.__timewarpWebMcpPageLoad;
  if (!pageLoad) {
    return;
  }

  pageLoad.abort();
  window.__timewarpWebMcpPageLoad = undefined;
}

async function registerOne(
  modelContext: WebMcpModelContext,
  tool: WebMcpRegisteredTool,
  signal: AbortSignal,
): Promise<void> {
  try {
    await modelContext.registerTool?.(tool, { signal });
  } catch {
    abortPageLoad();
    await modelContext.registerTool?.(tool, { signal });
  }
}

function toRegisteredTool(host: WebMcpHost, tool: WebMcpTool): WebMcpRegisteredTool {
  const registered: WebMcpRegisteredTool = {
    name: tool.name,
    description: tool.description,
    inputSchema: JSON.parse(tool.inputSchemaJson) as unknown,
    execute: async (input) => {
      const json = await host.invokeMethodAsync("InvokeTool", tool.name, JSON.stringify(input ?? {}));
      return JSON.parse(json) as unknown;
    },
  };
  const annotations = toAnnotations(tool.webMcpToolAnnotations);
  if (annotations) {
    registered.annotations = annotations;
  }

  return registered;
}

function toAnnotations(source: WebMcpToolAnnotationsJson | null | undefined): WebMcpToolAnnotations | undefined {
  if (!source) {
    return undefined;
  }

  const annotations: WebMcpToolAnnotations = {};
  if (typeof source.title === "string" && source.title.length > 0) {
    annotations.title = source.title;
  }

  if (source.readOnlyHint === true) {
    annotations.readOnlyHint = true;
  }

  if (typeof source.destructiveHint === "boolean") {
    annotations.destructiveHint = source.destructiveHint;
  }

  if (typeof source.openWorldHint === "boolean") {
    annotations.openWorldHint = source.openWorldHint;
  }

  if (source.untrustedContentHint === true) {
    annotations.untrustedContentHint = true;
  }

  return Object.keys(annotations).length > 0 ? annotations : undefined;
}

function resolveModelContext(): WebMcpModelContext | undefined {
  const documentContext = (document as Document & { modelContext?: WebMcpModelContext }).modelContext;
  if (documentContext) {
    return documentContext;
  }

  return (navigator as Navigator & { modelContext?: WebMcpModelContext }).modelContext;
}
