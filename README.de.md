# GK Docker

[English](README.md) · [Русский](README.ru.md) · [Українська](README.uk.md) · [Deutsch](README.de.md) · [Español](README.es.md)

Andockbares Bedienfeld zum Kalibrieren einseitiger CorelDRAW-Dokumente unter Windows mit drei Referenzpunkten. Zeigt GK-42-Koordinaten in ganzen Metern und optional den Gitterzellencode am Mauszeiger. Erfasste Punkte lassen sich als CSV kopieren.

## Installation

Entpacken Sie das Paket in einen festen lokalen Ordner. Drücken Sie in CorelDRAW Alt+F11 und dann Strg+G. Ersetzen Sie den Beispielpfad durch den tatsächlichen DLL-Pfad und führen Sie die Zeilen einzeln aus. Die erste Zeile muss den DLL-Dateinamen ausgeben. Bleibt die Ausgabe leer, korrigieren Sie zuerst den Pfad.

```vb
? Dir$("D:\GK-Docker\GK42.Overlay06.dll")
Application.FrameWork.AddDocker "e8e4d370-08e4-4a04-957c-b3f726257058", "GK42.Docker", "D:\GK-Docker\GK42.Overlay06.dll"
Application.FrameWork.ShowDocker "e8e4d370-08e4-4a04-957c-b3f726257058"
```

Öffnen Sie eine einseitige CDR-Datei. Laden Sie eine vorhandene Kalibrierung oder setzen Sie drei Referenzpunkte und speichern Sie die Kalibrierung. Die Bedienoberfläche ist auf Russisch. Administratorrechte sind nicht erforderlich.

Bleibt das Bedienfeld nach einer Registrierung mit falschem Pfad leer, beenden Sie CorelDRAW vollständig und starten Sie es neu. Registrieren Sie den richtigen Pfad mit einer neuen GUID in beiden Befehlen. Das hat bei Build 24.3.1.526 geholfen. Die Funktion wurde auch für CorelDRAW 2025 vom Benutzer bestätigt.
