# Security & Privacy Policy 🔒

This document outlines the security architecture, data handling practices, and compliance considerations for **Local Writing Tools**.

---

## 🏛️ Executive Summary

**Local Writing Tools** is an air-gapped, privacy-first desktop writing assistant for macOS and Windows. It assists customer support agents and business professionals in drafting, refining, and summarizing correspondence using **100% locally hosted Large Language Models (LLMs)**.

### Key Guarantees:
- **Zero Cloud AI Dependencies:** All inference is performed on the local device (NPU / GPU).
- **Zero External Telemetry:** No analytics, tracking, or crash-reporting services are embedded or contacted.
- **Air-Gapped Compatibility:** Functions completely without an internet connection once local model weights are present.
- **No Third-Party Data Processing:** Customer communications never leave the host operating system.

---

## 🛡️ Architecture & Data Flow

```
┌──────────────────────────────────────────────────────────────┐
│                    Host Machine (Local Only)                 │
│                                                              │
│  ┌───────────────────────┐         Local Loopback Socket     │
│  │ Local Writing Tools   │       (127.0.0.1 / localhost)     │
│  │ (Desktop App UI)      │ ─────────────────────────────────┐│
│  └───────────────────────┘                                  ││
│             ▲                                               ││
│             │ User-Triggered Hotkey (Alt+Shift+G / ⌥⌘G)     ││
│             ▼                                               ││
│  ┌───────────────────────┐                                  ││
│  │ Operating System      │                                  ││
│  │ Clipboard / Memory    │                                  ││
│  └───────────────────────┘                                  ││
│                                                             ▼│
│                                      ┌──────────────────────┐│
│                                      │ Local LLM Server     ││
│                                      │ • FastFlowLM (:52625)││
│                                      │ • LM Studio (:1234)  ││
│                                      │ • Ollama (:11434)    ││
│                                      └──────────────────────┘│
└──────────────────────────────────────────────────────────────┘
                                ✕
                      NO OUTBOUND INTERNET TRAFFIC
```

---

## 🔒 Security Specifications

### 1. Network Boundary
- **Loopback-Only Communication:** Network calls are strictly limited to `127.0.0.1` and `localhost`:
  - Port `52625`: FastFlowLM (AMD Ryzen AI NPU)
  - Port `1234`: LM Studio (NVIDIA / AMD GPU)
  - Port `11434`: Custom local OpenAI-compatible endpoints (e.g. Ollama)
- **Zero Outbound Calls:** The application makes **zero** outbound HTTP/HTTPS requests to the public internet during normal operation.
- **No Analytics / Telemetry:** The codebase contains no tracking SDKs (no Google Analytics, Sentry, Mixpanel, Datadog, etc.).
- **Non-Local URL Guard:** If a user manually enters a non-loopback address in `Custom Server URL`, the Settings UI immediately displays an explicit network-perimeter warning before saving.

### 2. Ephemeral Data & Stateless Inference
- **Stateless Execution:** All requests sent to local inference servers include `"store": false` to prevent local model engines from caching conversations in persistent chat databases.
- **No Model Fine-Tuning / Retention:** Prompt inputs and draft texts are never stored, queued, or used for model retraining.

### 3. Data at Rest & Storage
- **Settings & Preferences:** Stored locally in the user's protected profile:
  - **Windows:** `%APPDATA%\WritingTools\settings.json`
  - **macOS:** App sandboxed `UserDefaults`
- **Recent History & RAM-Only Mode:** Retains up to 20 recent checks locally in `settings.json` for convenience (`Restore` / `Copy` / single-item delete), with an optional **RAM-Only Session Mode** (`Save recent checks history to local disk = Off`) that purges saved history and keeps checks strictly in volatile memory until the app exits.
- **Diagnostic Logging:** System logs (`%TEMP%\WritingTools_log.txt`) record only application lifecycle events (process start, exit code, mutex initialization). **Draft texts, customer names, emails, and prompt contents are never written to log files.**

### 4. Clipboard Security
- **Sequence-Verified Explicit Trigger:** The clipboard is read exclusively when the user clicks "Paste" or triggers the global hotkey (`Alt+Shift+G` / `⌥⌘G`) AND the OS clipboard sequence counter (`GetClipboardSequenceNumber`) confirms new selected text was copied — preventing accidental ingestion of stale clipboard data.
- **No Background Polling:** The app does not run background clipboard sniffers, listeners, or clipboard history grabbers.

---

## 📋 Data Perimeter & Security Principles

The application is engineered so that sensitive information never leaves the local workstation:

| Security Principle | Architecture Guarantee | Implementation Details |
|---|---|---|
| **Zero External Transmission** | **100% Local Perimeter** | Drafts, customer names, and message contents are processed exclusively in local RAM/VRAM. No packets are sent over the internet. |
| **No Third-Party Processors** | **Zero Cloud Dependencies** | Operates entirely without OpenAI, Anthropic, AWS, or external AI APIs. No third-party Data Processing Agreements (DPA) required. |
| **Air-Gapped Operation** | **Offline Functional** | Works with full capability on completely offline, intranet-only, or firewall-isolated workstations. |
| **Stateless Execution** | **Zero Data Retention** | Requests are processed ephemerally in active memory. Texts are never stored, logged, or used for model retraining. |

---

## 🔍 Verification Guide for IT & Security Auditors

Corporate security teams can easily audit and verify the application's local-only behavior:

### 1. Active Socket Audit
Run PowerShell to verify that WritingTools connects exclusively to loopback addresses:
```powershell
Get-NetTCPConnection -OwningProcess (Get-Process WritingTools).Id | Select-Object LocalAddress, LocalPort, RemoteAddress, RemotePort, State
```
*Expected result:* All `RemoteAddress` entries are `127.0.0.1` or `::1`.

### 2. Network Sniffer Audit (Wireshark / Fiddler)
Filter for the `WritingTools.exe` process in Wireshark or Microsoft Network Monitor. When performing text improvement and summarization:
- Zero external DNS lookups.
- Zero outbound TCP/TLS connections to external IP addresses.

### 3. Binary Integrity & Open Source Inspection
The source code is fully open and auditable under the MIT License in this repository.

---

## 📬 Reporting Vulnerabilities

If you identify a security issue or potential vulnerability, please report it privately via GitHub Security Advisories or by contacting the project maintainer.
