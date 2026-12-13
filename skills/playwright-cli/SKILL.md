---
name: playwright-cli
description: Use Playwright CLI to navigate a browser, interact with pages, inspect UI state, and run or debug Playwright tests.
allowed-tools: Bash(playwright-cli:*) Bash(npx playwright:*) Bash(npx --no-install playwright:*)
---

# Browser automation with Playwright CLI

## Start and inspect

Check `playwright-cli --version`. A project-provided Playwright CLI is also usable when its own help confirms the same command. For less common options, check `playwright-cli <command> --help` against the installed version. If the executable or browser is missing, follow the host's approved installation or browser fallback workflow.

Use a distinct session name per concurrent browser task, including on every follow-up command. Separate artifact directories and browser profiles too; a session name alone does not isolate an attached browser, shared profile or account. Serialize operations on shared state. Examples without `-s` assume the task session is selected. Pass `--headed` on every interactive `open`; do not switch to headless without explicit user approval. Choose an installed browser (for example `--browser=msedge` on Windows). A bundled-skill version warning is not permission to overwrite this customized skill.

```powershell
$browserSession = 'settings-' + [guid]::NewGuid().ToString('N').Substring(0, 8)
playwright-cli "-s=$browserSession" open https://example.com --headed
playwright-cli "-s=$browserSession" snapshot
# Use a ref from the current snapshot, for example e3 if it is the intended element.
playwright-cli "-s=$browserSession" click e3
playwright-cli "-s=$browserSession" snapshot
playwright-cli "-s=$browserSession" close
```

Use the current snapshot to locate controls. Refresh it after navigation or changes to the page, and verify the resulting state after each consequential action. Use a targeted snapshot, `find`, or an evidence-backed Playwright locator when it is clearer. For PowerShell navigation, pass a URL with query parameters as one quoted argument, such as `playwright-cli "-s=$browserSession" goto 'https://example.com/?a=1&b=2'`.

Check login by an observable account-page state, not by printing cookies, storage, request headers or tokens. Treat snapshots, screenshots, traces and recordings as potentially sensitive; capture only what is needed and review before sharing. Use screenshots for visual details and verification. Put output in the task's artifact directory. Close the session created for this task when finished. If the task uses an existing browser through `attach`, detach at the end and keep the browser open. Use existing profiles, persistent data, and the browser dashboard only when the task calls for them. An explicit request for live, annotated feedback can use `show --annotate` when supported.

## References by task

- [Command examples](references/command-reference.md) for navigation, snapshots, tabs, emulation, data, network inspection, DevTools and WebMCP.
- [Session management](references/session-management.md) for profiles and attachment. [Storage state](references/storage-state.md) can contain credentials, so use the task's authorized storage and sharing boundaries.
- [Run custom Playwright code](references/running-code.md), [inspect attributes](references/element-attributes.md) or [mock requests](references/request-mocking.md).
- [Run and debug tests](references/playwright-tests.md) or [plan, generate and repair tests](references/test-generation.md).
- [Trace](references/tracing.md) or [record video](references/video-recording.md). When the user authorizes a GitHub write, see [PR attachments](references/pr-attachments.md) and check that the installed client supports the upload flag.

## Provenance

Adapted from Microsoft's [`@playwright/cli` 0.1.23 package](https://www.npmjs.com/package/@playwright/cli/v/0.1.23), originally copied from its bundled `skills/playwright-cli/` directory. The entry point and command examples have local changes for Windows, session isolation, and version checks. See [Apache License 2.0](LICENSE).
