# GK Docker

[English](README.md) · [Русский](README.ru.md) · [Українська](README.uk.md) · [Deutsch](README.de.md) · [Español](README.es.md)

A dockable Windows panel for calibrating a single-page CorelDRAW document with three reference points. It displays whole-metre GK-42 coordinates and an optional grid cell under the pointer, and copies sampled coordinates as CSV.

## Install

Extract the package to a fixed local folder. Open CorelDRAW, press Alt+F11 and then Ctrl+G. In the following commands, replace the example path with the actual DLL path and run each line separately. The first line must print the DLL filename. If it prints nothing, stop and correct the path before registering.

```vb
? Dir$("D:\GK-Docker\GK42.Overlay06.dll")
Application.FrameWork.AddDocker "e8e4d370-08e4-4a04-957c-b3f726257058", "GK42.Docker", "D:\GK-Docker\GK42.Overlay06.dll"
Application.FrameWork.ShowDocker "e8e4d370-08e4-4a04-957c-b3f726257058"
```

Open a single-page CDR. Load an existing calibration from the CDR or set three reference points and save the calibration. The panel interface is in Russian. Administrator permissions are not required.

If the panel opens empty after you initially registered an incorrect path, close CorelDRAW completely, restart it, and register the correct path using a fresh GUID in both commands. This resolved the issue on build 24.3.1.526. The panel has also been reported working in CorelDRAW 2025.
