// #region Purpose
// Bounded text summary of the page body for page_context. No screenshots.
// #endregion
//
// #region Design
// One walk of .twe-page__body, including open shadow roots, so every page gets headings,
// a clipped summary, forms, buttons, and items without a per-page list. Caps match
// PageAgentContext: 40 headings, 2,000 summary characters, 30 buttons, 10 forms,
// 20 fields, 40 items, and 500 elements visited. Card titles are h2 elements in light DOM.
// screenshot is not produced here: ScreenshotState.CaptureScreenshot (screenshot.ts) draws one only
// when asked, and the C# document carries its metadata (task 303-001).
// Two markers keep content out of the walk. data-agent-hidden skips the element and its subtree:
// no heading, button, form, field, item, or summary text comes from it. data-agent-secret keeps
// the element (a heading, button, or item is still listed, a field still gives its name) and reads
// every piece of text under it as [redacted]. A secret inherits down the tree and across an open
// shadow root. Text is read by one node walk, not textContent, so a marked descendant is replaced
// in its ancestors' text too. The names are the vercel-labs/ui ones; tw-blazor says where to put them.
// A textarea's text is its value, so it is skipped; a field reports its name only.
// #endregion

const maxHeadings = 40;
const maxSummaryCharacters = 2000;
const maxButtons = 30;
const maxForms = 10;
const maxFields = 20;
const maxItems = 40;
const maxElements = 500;

export const hiddenAttribute = "data-agent-hidden";
export const secretAttribute = "data-agent-secret";
export const redactedText = "[redacted]";

export interface PageSurfaceForm {
  name: string;
  fields: string[];
}

export interface PageSurfaceItem {
  id: string;
  text: string;
}

export interface PageSurface {
  headings: string[];
  summary: string;
  forms: PageSurfaceForm[];
  buttons: string[];
  items: PageSurfaceItem[];
}

interface VisitedElement {
  element: Element;
  secret: boolean;
}

export function summarizeJson(selector: string): string {
  const root = document.querySelector(selector);
  return JSON.stringify(summarize(root));
}

export function summarize(root: ParentNode | null): PageSurface {
  const surface: PageSurface = { headings: [], summary: "", forms: [], buttons: [], items: [] };
  if (!(root instanceof Element) || root.hasAttribute(hiddenAttribute)) {
    return surface;
  }

  const rootSecret = root.hasAttribute(secretAttribute);
  const visited = collect(root, rootSecret);
  for (const { element, secret } of visited) {
    if (/^H[1-6]$/.test(element.tagName)) {
      pushText(surface.headings, textOf(element, secret), maxHeadings, 200);
    }
  }

  surface.summary = textOf(root, rootSecret).slice(0, maxSummaryCharacters);

  for (const { element, secret } of visited) {
    if (element.tagName === "BUTTON" || element.getAttribute("role") === "button") {
      pushText(surface.buttons, textOf(element, secret), maxButtons, 120);
    }
  }

  let forms = 0;
  for (const { element, secret } of visited) {
    if (element.tagName !== "FORM" || forms >= maxForms) {
      continue;
    }

    forms++;
    const fields: string[] = [];
    for (const field of element.querySelectorAll("input, textarea, select")) {
      if (fields.length >= maxFields) {
        break;
      }

      if (field.closest(`[${hiddenAttribute}]`)) {
        continue;
      }

      const name = field.getAttribute("name")
        || field.getAttribute("aria-label")
        || field.getAttribute("id")
        || "";
      if (name) {
        fields.push(name.slice(0, 80));
      }
    }

    const legend = element.querySelector("legend");
    const legendShown = legend !== null && !legend.closest(`[${hiddenAttribute}]`);
    surface.forms.push({
      name: legendShown ? textOf(legend, secret || isSecret(legend)).slice(0, 120) : "",
      fields,
    });
  }

  for (const { element, secret } of visited) {
    if (surface.items.length >= maxItems) {
      break;
    }

    if (element.tagName !== "LI" && element.getAttribute("role") !== "listitem") {
      continue;
    }

    const id = element.id || element.getAttribute("data-id") || "";
    const value = textOf(element, secret);
    if (!id && !value) {
      continue;
    }

    surface.items.push({ id: id.slice(0, 80), text: value.slice(0, 200) });
  }

  return surface;
}

function collect(root: Element, rootSecret: boolean): VisitedElement[] {
  const found: VisitedElement[] = [];
  const visit = (parent: ParentNode, inherited: boolean): void => {
    for (const child of parent.children) {
      if (found.length >= maxElements) {
        return;
      }

      if (child.hasAttribute(hiddenAttribute)) {
        continue;
      }

      const secret = inherited || child.hasAttribute(secretAttribute);
      found.push({ element: child, secret });
      if (child.shadowRoot) {
        visit(child.shadowRoot, secret);
      }

      visit(child, secret);
    }
  };

  visit(root, rootSecret);
  return found;
}

function isSecret(element: Element): boolean {
  return element.closest(`[${secretAttribute}]`) !== null;
}

function textOf(element: Element, secret: boolean): string {
  if (secret) {
    return redactedText;
  }

  return readText(element).replace(/\s+/g, " ").trim();
}

function readText(node: Node): string {
  let text = "";
  for (const child of node.childNodes) {
    if (child.nodeType === Node.TEXT_NODE || child.nodeType === Node.CDATA_SECTION_NODE) {
      text += child.nodeValue ?? "";
      continue;
    }

    if (!(child instanceof Element) || child.tagName === "TEXTAREA" || child.hasAttribute(hiddenAttribute)) {
      continue;
    }

    text += child.hasAttribute(secretAttribute) ? ` ${redactedText} ` : readText(child);
  }

  return text;
}

function pushText(target: string[], value: string, cap: number, itemCap: number): void {
  if (!value || target.length >= cap) {
    return;
  }

  target.push(value.slice(0, itemCap));
}
