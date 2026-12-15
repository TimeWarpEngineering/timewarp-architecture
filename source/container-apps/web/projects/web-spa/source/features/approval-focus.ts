// #region Purpose
// Moves keyboard focus onto the newest pending agent approval card (task 616): Approve, or the
// card itself when the tool is destructive.
// #endregion
//
// #region Design
// The Ask card and the WebMCP banner both mark the card with data-approval-card, its keyboard
// default with data-approval-default ("approve" or "none", AgentApprovalFocus), and the Approve
// button with data-approval-approve. Only a pending card renders Approve, so the newest pending
// card is the last card matching the caller's selector that holds that button. A recorded card has
// no button and never takes focus.
// "approve" focuses Approve, so Enter approves. "none" (a destructive tool) focuses the card
// itself (tabindex -1): no button has focus, so Enter does nothing, and Escape still reaches the
// card's keydown handler, which rejects. Tab from the card reaches both buttons.
// Composer guard: focus does not move when the focused element (through open shadow roots) is an
// enabled, writable text field or contenteditable that already holds text. That text is a draft,
// and Enter there must keep its meaning (send it, or a newline), not approve. An empty or
// disabled field holds no draft, so focus moves. The Ask composer is disabled by the library
// while a turn streams or waits on an approval, so the Ask card always takes focus; the guard
// matters for the WebMCP banner, which an outside agent can raise while the person types in the
// composer or a page form. Focus already inside the card is left where it is.
// The card can render a frame after the caller's render, so a missing card is retried for a few
// animation frames, the same way FocusComposerOnOpen waits for the textarea.
// #endregion

const ApproveSelector = "[data-approval-approve]";
const DefaultAttribute = "data-approval-default";
const ApproveDefault = "approve";
const CardFrames = 30;
const TextInputTypes = new Set(["text", "search", "email", "url", "tel", "password", "number"]);

export function FocusApproval(cardSelector: string): void {
  let frames = 0;
  const attempt = (): void => {
    const card = newestPendingCard(cardSelector);
    if (card !== null) {
      place(card);
      return;
    }

    frames += 1;
    if (frames < CardFrames) {
      requestAnimationFrame(attempt);
    }
  };
  attempt();
}

function newestPendingCard(cardSelector: string): HTMLElement | null {
  const cards = document.querySelectorAll<HTMLElement>(cardSelector);
  for (let index = cards.length - 1; index >= 0; index -= 1) {
    if (cards[index].querySelector(ApproveSelector) !== null) {
      return cards[index];
    }
  }

  return null;
}

function place(card: HTMLElement): void {
  const active = document.activeElement;
  if (active !== null && card.contains(active)) {
    return;
  }

  if (holdsDraft(deepestActive(active))) {
    return;
  }

  if (card.getAttribute(DefaultAttribute) === ApproveDefault) {
    const approve = card.querySelector<HTMLElement>(ApproveSelector);
    if (approve !== null) {
      approve.focus();
      return;
    }
  }

  card.focus();
}

function deepestActive(active: Element | null): Element | null {
  let current = active;
  while (current?.shadowRoot?.activeElement) {
    current = current.shadowRoot.activeElement;
  }

  return current;
}

function holdsDraft(element: Element | null): boolean {
  if (element instanceof HTMLTextAreaElement) {
    return !element.disabled && !element.readOnly && element.value.length > 0;
  }

  if (element instanceof HTMLInputElement) {
    return TextInputTypes.has(element.type) && !element.disabled && !element.readOnly && element.value.length > 0;
  }

  if (element instanceof HTMLElement && element.isContentEditable) {
    return (element.textContent ?? "").length > 0;
  }

  return false;
}
