# 🌸 **YasarPad**

A lightweight, elegant text editor for `.yasar` and plain-text files — built with **.NET 8 WPF**.
Designed for simplicity, speed, and comfort with a modern UI, multiple themes, and subtle quality-of-life features.

---

## ✨ Features

* 🧭 **Modern Toolbar:** New, Open, Save, Word Wrap toggle, Zoom slider
* 🎨 **Themes:** Light · Dark · Sakura (switch instantly)
* 🌈 **Accent Colors:** Blue, Purple, Pink, Orange, Green, Teal — automatically saved
* 📊 **Status Bar:** Shows caret line/column, character count, and current font size
* 🔤 **Text Controls:** Word wrap toggle · Zoom (Ctrl++ / Ctrl+- / Ctrl+0)
* 📂 **File Handling:** Recent files menu · drag & drop support
* 🔄 **File Watcher:** Auto-detects external file changes with reload prompt
* 📁 **Quick Access:** *Open Containing Folder* from File menu
* 💾 **Persistent Settings:** Saves theme, window size, preferences between sessions

---

## ⚙️ Build & Run

### Requirements

* 🪟 Windows 10 or 11
* 🧱 .NET 8 SDK installed

### Build

```bash
# From repo root
dotnet build -c Release
```

### Run

* Using the `dotnet` CLI:

  ```bash
  dotnet run -c Release
  ```
* Or run the compiled binary directly:

  ```bash
  bin/Release/net8.0-windows/YasarPad.exe
  ```

### Publish (example — framework-dependent)

```bash
dotnet publish -c Release -r win-x64 --self-contained false -o publish/YasarPad
```

---

## 💡 Usage Tips

* **Open files:** *File ▸ Open…* or drag files into the window
* **Recent files:** *File ▸ Open Recent*
* **Word wrap:** *View ▸ Word Wrap* or toggle in the toolbar
* **Zoom:** *View ▸ Font Size* or use the toolbar slider
* **Themes:** *View ▸ Theme* or change via toolbar
* **Accent color:** *View ▸ Accent Color*

---

## ⌨️ Keyboard Shortcuts

| Action             | Shortcut                   |
| ------------------ | -------------------------- |
| New                | **Ctrl + N**               |
| Open               | **Ctrl + O**               |
| Save               | **Ctrl + S**               |
| Save As            | **Ctrl + Shift + S**       |
| Zoom In            | **Ctrl + +**               |
| Zoom Out           | **Ctrl + -**               |
| Reset Zoom         | **Ctrl + 0**               |
| Cut / Copy / Paste | Standard Windows shortcuts |

---

## 🧩 Settings & Persistence

* Settings stored at: `%APPDATA%\YasarPad\settings.json`
* Persists:

  * Theme & accent color
  * Word wrap
  * Font size
  * Window placement
  * Recent files
* Supports command-line file open (double-click `.yasar` files or drag to EXE)

---

## 🗂️ Project Structure

| File                                    | Description                                 |
| --------------------------------------- | ------------------------------------------- |
| `App.xaml`, `App.xaml.cs`               | App startup, theme resources, settings load |
| `MainWindow.xaml`, `MainWindow.xaml.cs` | Main UI and editor logic                    |
| `Themes/`                               | Light, Dark, Sakura theme dictionaries      |
| `Settings.cs`                           | JSON-based settings model                   |
| `YasarDocument.cs`                      | Document model and dirty tracking           |
| `Assets/yasar.ico`                      | Application icon                            |

---

## 📦 Installer (Optional)

An **Inno Setup** script is included — `YasarPad_Installer.iss` — for generating a Windows installer:
🧩 Double-click the script or open it inside *Inno Setup Compiler* to build your installer.

---

## 🚀 Roadmap Ideas

* 🔍 Find / Replace panel (**Ctrl+F**)
* 🪟 Optional Mica/Acrylic background & custom title bar (Windows 11)
* 🔎 Zoom tooltip and enhanced status info

---

## 📜 License

> Yasar License

---

**Made with ❤️ and 🫁**
