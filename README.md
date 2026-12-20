# Local Writing Tools ✍️

[![Platform: macOS | Windows](https://img.shields.io/badge/Platform-macOS%20%7C%20Windows-brightgreen.svg)](#-repository-structure-monorepo)
[![Privacy: 100% Local](https://img.shields.io/badge/Privacy-100%25%20Local-success.svg)](#-privacy--local-security)
[![Engine: LM Studio & FastFlowLM](https://img.shields.io/badge/Engine-LM%20Studio%20GPU%20%7C%20FastFlowLM%20NPU-orange.svg)](#-getting-started)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](#-license)

> **Local Writing Tools** is a private, lightweight writing companion designed specifically for customer support specialists and professional communications. It connects to locally hosted LLMs via **FastFlowLM (AMD Ryzen AI NPU)** on laptops or **LM Studio (NVIDIA/AMD GPU)** on desktop PCs to refine, edit, and summarize drafts instantly with **zero cloud dependencies**, zero subscription fees, and no risk of customer data leaks.


## 📥 Download for Windows (One-Click Installer)

[![Download Windows Installer](https://img.shields.io/badge/Download_for_Windows_10_%2F_11-LocalWritingTools--Setup.exe-6366F1?style=for-the-badge&logo=windows&logoColor=white)](https://github.com/Vasylenk014/LocalWritingTools/releases/latest/download/LocalWritingTools-Setup.exe)

- **Direct Download:** [**LocalWritingTools-Setup.exe (Latest Release)**](https://github.com/Vasylenk014/LocalWritingTools/releases/latest/download/LocalWritingTools-Setup.exe)
- Includes .NET 8 runtime out of the box (no extra installations or Administrator rights required).

---

## 🔒 Why Local Writing Tools?

Customer support teams handle sensitive customer information, ticket threads, order numbers, and personal details daily. Pasting customer communications into cloud-based AI tools (OpenAI, Anthropic, etc.) creates compliance risks and compromises customer privacy.

**Local Writing Tools** solves this by:
- Running **100% on your local machine** using local models via FastFlowLM (NPU) or LM Studio (GPU).
- Using **stateless REST requests** (`"store": false`) so ticket context is never retained or indexed into model memory.
- Operating unobtrusively in your **macOS Menu Bar** or **Windows System Tray** with quick global hotkeys.

---

## ✨ Features

- ⚡️ **Global Hotkey Workflow:** Select any text anywhere (support portals, email, browser), press `⌥⌘G` (macOS) or `Alt+Shift+G` (Windows), and the app safely copies your selection (releasing held modifier keys and verifying clipboard sequence updates so stale clipboard contents are never accidentally sent), generates an improved response, and copies it back (`Auto-copy`).
- 🛠️ **4 Purpose-Built Support Modes (`Ctrl+1..4`):**
  - **Quick Fix:** Grammatical correction, clarity, and tone improvements while strictly preserving original meaning, length, facts, and dynamic placeholders (`{{customer.first_name}}`, `{{ticket_id}}`).
  - **💡 Brainstorm:** Write rough, unpolished thoughts or shorthand notes in your own words — AI breaks them down logically step by step into a structured, clear explanation.
  - **Detailed Review:** Structured feedback broken down into: `CORRECTED`, `CONCISE` (with dedicated `⚡ Copy Concise` button), `CHANGES` (with grammar/style rationale), and `NOTES`.
  - **Summarize:** Extracts core issues, key details, and the customer's goal from lengthy, AI-generated customer messages in 5 seconds (with strict buffer isolation per tab).
- 🔁 **Iterative Refinement (`↑ Use as Draft`):** Move any generated output back into the Draft input in 1 click to further shorten, rephrase, or adjust tone.
- 🔀 **Universal Multi-Provider Architecture (Windows):**
  - **⚡ FastFlowLM (NPU):** AMD Ryzen AI NPU on laptop (port `52625`), zero GPU load, highly battery efficient.
  - **🎮 LM Studio (GPU):** Desktop PC with GPU server on port `1234` (supports DeepSeek, Qwen, Llama, Gemma 4).
  - **🌐 Custom / Ollama:** Standard OpenAI-compatible server endpoint support (with built-in privacy alert if a non-local URL is entered).
  - **1-Click Switching & Pinning:** Instant provider switcher pill (`[⚡ NPU ▾]` / `[🎮 LM Studio ▾]`), **Light / Dark / System Auto** themes, and **`📌 Pin Always on Top`** (`Ctrl+T`).
- 💬 **Ticket Context & Custom Instructions:** Collapsible context box with visual active badge, live word counter, and 1-click **Quick Instruction Chips** (`+ Shorter`, `+ Step-by-step`, `+ Politely decline`, `+ Bullets`, `+ → EN`, `+ → UA`).
- 🎭 **Tone & Audience Presets:** Instant modifiers: `✨ Standard`, `🤝 Friendly`, `⚡️ Concise`, `🛡️ De-escalate`, `👔 Formal`, `🔄 Rephrase` (fresh wording for follow-up replies), and `💬 Internal` (direct teammate-to-teammate notes without customer-facing pleasantries).
- 🪄 **Zero-Latency Offline Transformations (No AI):** Instant deterministic text formatting (0 ms, zero GPU load):
  - **Case:** Make Upper Case, Make Lower Case, Capitalize Words, Sentence Case.
  - **Formatting:** Clean Extra Spaces (removes double spaces & collapses empty lines), Straighten Quotes (`«»“”` → `""`), Remove Line Breaks (unwraps paragraphs).
- 📊 **Word-Level Visual Diff:** Memory-bounded LCS diff algorithm with prefix/suffix trimming highlights modifications inline (green for additions, strikethrough red for removals).
- 📈 **Live Hardware Telemetry (Windows):** Real-time monitoring of RAM usage and compute load (`NPU:` or `GPU:`), automatically paused (`0%` CPU) when minimized to the System Tray.
- 🕒 **Searchable History & RAM-Only Privacy Option:** Keeps up to 20 recent checks with instant search filtering, tone badges, `Restore` / `Copy` / individual `✕` delete, plus a **RAM-only session mode** that writes zero history to disk.
- 🧪 **Automated Verification:** Comprehensive automated test suite with 26 built-in verification tests.

---

## 📂 Repository Structure (Monorepo)

```text
LocalWritingTools/
├── macos/                     # Native macOS app (Swift 5.9, SwiftUI, AppKit)
│   ├── Sources/               # Modular Swift sources
│   ├── build.sh               # Standalone zero-dependency build script
│   ├── AppIcon.icns           # Multi-resolution macOS icon
│   └── Package.swift          # SPM package configuration
├── windows/                   # Native Windows app (C# .NET 8 WPF, Light/Dark/Auto themes)
│   ├── installer/             # Standalone GUI Windows Setup & Uninstaller builder
│   ├── Models/                # Data models (AppSettings, FlmModel, HistoryItem)
│   ├── Services/              # Backend services (API, Diff, Telemetry, Hotkey, SmartCopy)
│   ├── tests/                 # Automated test suite (26 passing tests)
│   ├── MainWindow.xaml/.cs    # Main UI window, streaming, provider controls
│   └── WritingTools.csproj    # .NET 8 project file
├── shared/                    # Standardized system prompts & assets
│   └── prompts/               # Verified prompts for QuickFix, DetailedReview, Summarize
├── docs/                      # Architecture manuals and porting specifications
│   ├── MACOS_BUILD_GUIDE.md   # Complete macOS architecture & build guide
│   └── WINDOWS_PORT_SPEC.md   # Windows PRD & master specification
├── .gitignore                 # Optimized for Swift, Xcode, .NET, C#, and Visual Studio
└── README.md
```

---

## 🚀 Getting Started

### 1. Prerequisites (Local LLM Server)

#### Option A: LM Studio (Desktop PC with GPU or Mac)
1. Install [LM Studio](https://lmstudio.ai/).
2. Download any capable instruction-tuned model (e.g. `Qwen 2.5 7B / 14B`, `DeepSeek R1 / Distill`, `Llama 3.1 8B`).
3. Navigate to the **Developer Tab** (`<->`) in LM Studio and click **Start Server** on port `1234` with CORS enabled.

#### Option B: FastFlowLM (Laptop with AMD Ryzen AI NPU)
- Windows app connects to local FastFlowLM on port `52625` (`flm serve <model> --port 52625`).

---

### 2. Running on Windows (Desktop PC or Laptop)

#### Method 1: Run directly from repository (requires .NET 8 SDK)
```powershell
# 1. Clone repository
git clone https://github.com/Vasylenk014/LocalWritingTools.git
cd LocalWritingTools\windows

# 2. Run application
dotnet run

# 3. (Optional) Run automated tests
dotnet run --project tests/WritingTools.Tests.csproj
```

#### Method 2: Build Windows Setup Installer (`LocalWritingTools-Setup.exe`)
```powershell
cd LocalWritingTools\windows\installer
powershell -ExecutionPolicy Bypass -File .\build-installer.ps1
```
Generates `windows\installer\output\LocalWritingTools-Setup.exe` (self-contained graphical installer with `.NET 8` bundled, Desktop/Start Menu shortcuts, and full `Installed Apps` uninstaller).

---

### 3. Running on macOS

```bash
# 1. Clone the repository
git clone https://github.com/Vasylenk014/LocalWritingTools.git
cd LocalWritingTools/macos

# 2. Build release bundle
chmod +x build.sh
./build.sh

# 3. Install into /Applications
cp -R WritingTools.app /Applications/
xattr -cr /Applications/WritingTools.app
open /Applications/WritingTools.app
```

The menu bar icon will appear in your top bar. Set up `Login Items` in macOS Settings if you want it to launch on boot.
For troubleshooting and detailed architecture, check [docs/MACOS_BUILD_GUIDE.md](docs/MACOS_BUILD_GUIDE.md).

---

## 🔒 Privacy, Security & Corporate Compliance

Local Writing Tools is engineered specifically for corporate and regulated environments where customer data, internal communications, and intellectual property must never leave the employee workstation.

- **Air-Gapped & Zero Cloud:** 100% of LLM inference runs locally on the workstation (NPU or GPU). Zero dependencies on external cloud APIs (OpenAI, Anthropic, AWS, etc.).
- **Zero External Telemetry:** No analytics, trackers, or crash reporting services are included.
- **Strict Network Boundary:** Network traffic is strictly isolated to internal loopback socket connections (`http://127.0.0.1:52625` for FastFlowLM, `http://localhost:1234` for LM Studio).
- **Stateless Requests:** Requests use `"store": false` to ensure context and ticket history are never cached in model memory or persistent server databases.
- **Zero Data Transmission (100% Local):** All drafts, prompts, and correspondence remain strictly on the local machine. The application never sends data over the internet, eliminating third-party data processor agreements (DPA) and data leak risks.
- **Auditable & Open:** Read our full [Security Architecture & Audit Guide (SECURITY.md)](SECURITY.md) for network verification steps using PowerShell and Wireshark.

---

## 📄 License

Distributed under the MIT License.
