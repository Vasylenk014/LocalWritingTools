# Local Writing Tools for Windows

Нативна версія **Local Writing Tools** для Windows 11 / 10, розроблена на **C# .NET 8 (WPF)** із повною підтримкою локального апаратного прискорення на **NPU (AMD Ryzen AI)** та **GPU (через LM Studio)**.

---

## Основні можливості

- **Універсальний AI-провайдер**:
  - **⚡ FastFlowLM (NPU)**: робота безпосередньо з AMD Ryzen AI NPU на ноутбуці (порт `52625`), нульове навантаження на GPU, економія заряду батареї.
  - **🎮 LM Studio (GPU)**: підключення до локального сервера LM Studio на стаціонарному ПК (порт `1234`), підтримка DeepSeek, Qwen, Llama, Gemma 4.
  - **🌐 Custom Server**: можливість підключення до Ollama (`:11434`) або будь-якого OpenAI-сумісного локального сервера (із попередженням приватності при введенні не-локальної адреси).
- **4 спеціалізовані режими (`Ctrl+1..4`)**:
  - `Quick fix` — швидке виправлення граматики та тону.
  - `💡 Brainstorm` — перетворення чернеткових думок своїми словами у структуроване покрокове пояснення для клієнта чи колег.
  - `Detailed review` — блоки `CORRECTED`, `CONCISE` (з окремою кнопкою `⚡ Copy Concise`), `CHANGES` та `NOTES`.
  - `Summarize` — стисле резюме довгих звернень клієнтів за 5 секунд.
- **7 пресетів тону та аудиторії**: `✨ Standard`, `🤝 Friendly`, `⚡️ Concise`, `🛡️ De-escalate`, `👔 Formal`, `🔄 Rephrase` (свіже перефразування для повторних відповідей) та `💬 Internal` (нотатки та повідомлення для колег).
- **Ітеративне доопрацювання та швидкі інструкції**:
  - Кнопка `↑ Use as Draft` переносить результат назад у чернетку в 1 клік.
  - Розширене поле `Ticket context / Client message / Instructions` зі швидкими чіпсами інструкцій (`+ Shorter`, `+ Step-by-step`, `+ Politely decline`, `+ Bullets`, `+ → EN`, `+ → UA`).
- **Теми оформлення та закріплення вікна**:
  - Підтримка **Light**, **OLED Dark** та **Auto (System)** тем із синхронізацією Windows 11 DWM.
  - Кнопка **`📌 Pin Always on Top`** (`Ctrl+T`) та автоматичне запам'ятовування розміру й позиції вікна.
- **Надійний глобальний шорткат `Alt+Shift+G`**: безпечно відпускає модифікатори перед симуляцією `Ctrl+C` та перевіряє `GetClipboardSequenceNumber()`, щоб ніколи не перезаписувати чернетку застарілим буфером обміну.
- **Пошук в історії та RAM-only режим приватності**: зберігає до 20 перевірок із пошуком, бейджами тону, видаленням окремих карток (`✕`) та опцією зберігати історію виключно в оперативній пам'яті сесії без запису на диск.

---

## Структура проєкту

```text
windows/
├── App.xaml / App.xaml.cs         # Точка входу WPF, активація екземпляра та системний трей
├── MainWindow.xaml / .xaml.cs     # Головне вікно, теми, UI-контроли, стрімінг, налаштування
├── WritingTools.csproj            # Проєкт .NET 8 (WPF + WinForms для NotifyIcon)
├── installer/                     # Графічний інсталятор LocalWritingTools-Setup.exe та деінсталятор
├── Models/                        # Моделі даних (AppSettings, Enums, FlmModel, HistoryItem)
├── Services/                      # Бізнес-логіка (API, Diff, Hotkey, Metrics, SmartCopy)
└── tests/                         # Автоматизований набір верифікаційних тестів (26 тестів)
```

---

## Збірка та запуск

### Швидкий запуск із коду (.NET 8 SDK)
```powershell
dotnet run
```

### Запуск автоматичних тестів
```powershell
dotnet run --project tests/WritingTools.Tests.csproj -c Release -r win-x64 --self-contained false
```

### Збірка графічного інсталятора (`LocalWritingTools-Setup.exe`)
```powershell
powershell -ExecutionPolicy Bypass -File .\installer\build-installer.ps1
```
Готовий автономний інсталятор створюється у `installer\output\LocalWritingTools-Setup.exe`.
