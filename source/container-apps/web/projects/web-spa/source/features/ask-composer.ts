// #region Purpose
// The Ask composer textarea selector ask-ai.ts uses.
// #endregion
//
// #region Design
// The library MessageInput renders the textarea; the panel root class scopes it to Ask. One copy
// so the @ insert and focus code always find the same element.
// #endregion

export const ComposerSelector = ".twe-agent-ask .sc-ai-input__textarea";
