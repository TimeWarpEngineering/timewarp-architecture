---
name: tw-playwright
description: Browser automation via playwright-cli for web testing, screenshots, and interaction
---

# Playwright CLI Skill

Control browsers from the command line for web automation, testing, screenshots, and scraping.

## Basic Workflow

```bash
# Open a page (headless by default)
playwright-cli open https://example.com

# Open with visible browser
playwright-cli open https://example.com --headed

# Get element references
playwright-cli snapshot

# Interact using refs from snapshot
playwright-cli click "ref=123"
playwright-cli type "search text"

# Take screenshot
playwright-cli screenshot

# Close browser
playwright-cli close
```

## Commands

### Core Interaction

| Command | Description |
|---------|-------------|
| `open <url>` | Open URL in browser |
| `close` | Close the page |
| `snapshot` | Capture page snapshot to obtain element refs |
| `click <ref> [button]` | Click element (button: left/right/middle) |
| `dblclick <ref> [button]` | Double-click element |
| `type <text>` | Type text into focused element |
| `fill <ref> <text>` | Fill text into specific element |
| `hover <ref>` | Hover over element |
| `select <ref> <val>` | Select dropdown option |
| `check <ref>` | Check checkbox/radio |
| `uncheck <ref>` | Uncheck checkbox |
| `drag <startRef> <endRef>` | Drag and drop |
| `upload <file>` | Upload file(s) |

### Navigation

| Command | Description |
|---------|-------------|
| `go-back` | Navigate back |
| `go-forward` | Navigate forward |
| `reload` | Reload page |

### Keyboard

| Command | Description |
|---------|-------------|
| `press <key>` | Press key (e.g., `Enter`, `ArrowLeft`, `a`) |
| `keydown <key>` | Key down |
| `keyup <key>` | Key up |

### Mouse

| Command | Description |
|---------|-------------|
| `mousemove <x> <y>` | Move mouse to position |
| `mousedown [button]` | Mouse button down |
| `mouseup [button]` | Mouse button up |
| `mousewheel <dx> <dy>` | Scroll |

### Capture

| Command | Description |
|---------|-------------|
| `screenshot [ref]` | Screenshot page or element |
| `pdf` | Save page as PDF |

### Tabs

| Command | Description |
|---------|-------------|
| `tab-list` | List all tabs |
| `tab-new [url]` | Open new tab |
| `tab-close [index]` | Close tab |
| `tab-select <index>` | Switch to tab |

### DevTools

| Command | Description |
|---------|-------------|
| `console [min-level]` | List console messages |
| `network` | List network requests |
| `eval <func> [ref]` | Execute JavaScript |
| `run-code <code>` | Run Playwright code snippet |
| `tracing-start` | Start trace recording |
| `tracing-stop` | Stop trace recording |

### Dialogs

| Command | Description |
|---------|-------------|
| `dialog-accept [prompt]` | Accept dialog |
| `dialog-dismiss` | Dismiss dialog |
| `resize <w> <h>` | Resize browser window |

### Sessions

| Command | Description |
|---------|-------------|
| `session-list` | List all sessions |
| `session-stop [name]` | Stop session |
| `session-stop-all` | Stop all sessions |
| `session-delete [name]` | Delete session data |

## Options

| Option | Description |
|--------|-------------|
| `--headed` | Show browser window |
| `--session <name>` | Use named session (persistent profile) |

## Examples

### Screenshot a page
```bash
playwright-cli open https://github.com --headed
playwright-cli screenshot
playwright-cli close
```

### Fill and submit a form
```bash
playwright-cli open https://example.com/login --headed
playwright-cli snapshot
playwright-cli fill "ref=username" "myuser"
playwright-cli fill "ref=password" "mypass"
playwright-cli click "ref=submit"
```

### Scrape content
```bash
playwright-cli open https://news.ycombinator.com
playwright-cli snapshot
# Parse refs from snapshot output
playwright-cli eval "document.querySelector('.title').textContent"
```

### Multi-tab workflow
```bash
playwright-cli open https://example.com --session myproject
playwright-cli tab-new https://docs.example.com
playwright-cli tab-list
playwright-cli tab-select 0
```
