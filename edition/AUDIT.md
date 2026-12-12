# Analyse und Entwicklungsplan

Grundlage ist der Windows-Zweig im [Repository von Stapc-svg](https://github.com/Stapc-svg/GlassDesk/tree/9d92b19). Das Inventar umfasst 295 versionierte Dateien. 43 C#-Dateien bilden den Windows-Prozess. Android besitzt einen eigenen Einstiegspunkt und Assets. Linux enthält Start- und Installationsskripte sowie vorgebaute Pakete. Snap, Website, Bildergalerie, Release-Workflows und das vorhandene MSI sind separate Auslieferungspfade. Gegenstand dieser Edition ist Windows 11.

| Priorität | Befund im Ausgangsstand | Massnahme und Nachweis |
|---|---|---|
| P0 | `build.bat` bricht bei `Cleanup.cs:190` mit CS0234 ab. Der Linux-Build führt die fehlende Framework-Referenz mit. | Reproduzierbarer Windows-Build ohne automatischen Programmstart. |
| P0 | `App.ApplyTaskbar` ändert Explorer selbst bei fehlgeschlagenem Schreiben des Wiederherstellungsmarkers. Der Normalpfad von `App.Exit` bricht beim ersten Fehler ab. `FinishToggle` ändert zusätzlich die Desktop-Sichtbarkeit. | Vorzustand sichern, Wiederherstellung von UI-Lebensdauer entkoppeln, Einzelinstanz und sicheren Start testen. |
| P0 | `Settings.Save` löscht die aktive Datei vor dem Umbenennen. `Load` verwirft Parsefehler still. Fensterrechtecke sind nicht grössenbegrenzt. | Atomarer Austausch, begrenzte Eingaben, Backup, Diagnose und Tests mit beschädigten Dateien. |
| P1 | `LayeredCanvas.Ensure` verwendet ungeprüfte GDI-Handles. Beim Fehlschlag ist kein vollständiger Zeichenkontext garantiert. | Erwerb prüfen, Teilzustände freigeben. |
| P1 | `DockWindow.Relayout` und `MenuBar.Place` verwenden PrimaryScreen und eine DPI des gesamten Prozesses. `EdgeTouched` kann weit über die eigene Bildschirmkante hinaus auslösen. Vollbildmeldungen unterdrücken alle Docks. | Monitorgebundene Fenster, Arbeitsbereich, DPI, Fokusprüfung, Topologiewechsel und Geometrietests. |
| P1 | Ein ThreadPool-Wait für das Einstellungsfenster bleibt registriert. Dateisystemereignisse stellen für jedes Ereignis einen UI-Aufruf ein. Tray-Menüs und mehrere Timer besitzen unvollständige Freigabepfade. | Besitzer und Freigabe klären, Ereignisse zusammenfassen. |
| P1 | `LiquidSurface.Update` erzeugt bei identischer Geometrie wiederholt mehrere Bildpuffer. `Native.TrimMemory` wartet auf dem UI-Thread auf Finalizer. | Speicherpuffer wiederverwenden, erzwungene GC entfernen, CPU-Mikrobenchmark vor/nach Änderung. |
| P2 | App.cs koordiniert Desktop, Layout, Shell und UI. Dock.cs kombiniert Animation, Layout, Zeichenlogik und App-Verwaltung. | Gemeinsame Monitor- und Wiederherstellungslogik extrahieren, bewährte DWM-Vorschau, Gruppierung, Fences und Liquid-Renderer weiterverwenden. |
| P2 | Updater und Installer sind auf die ursprüngliche Releasequelle und Produktidentität festgelegt. | Eigene Identität, eigener Datenordner, Installations- und Deinstallationspfad. |

177 einzeilige leere Catch-Blöcke im Windows-Quellbaum erschweren die Zuordnung von Fehlern. Ein konkreter Absturz des Anwenders lässt sich ohne Stacktrace aus dieser Analyse nicht ableiten.

## Öffentliche Meldungen

Die GitHub-API lieferte vier Issues ohne Pull Requests. [#48](https://github.com/Stapc-svg/GlassDesk/issues/48) beschreibt fehlende Desktop-Icons nach der Deinstallation. [#37](https://github.com/Stapc-svg/GlassDesk/issues/37) betrifft die schmale Scrollfläche eines Fence. [#46](https://github.com/Stapc-svg/GlassDesk/issues/46) meldet einen Virenscanner-Alarm. Der Bericht allein klärt dessen Ursache nicht. [#24](https://github.com/Stapc-svg/GlassDesk/issues/24) wünscht eine chinesische Oberfläche. Keines der vier Issues enthält einen Stacktrace zum beschriebenen sporadischen Absturz.

## Entwicklungsfolge

Zuerst Build, Diagnose, Speicherung und Shell-Recovery absichern. Anschliessend Rendering messen, Monitorkoordinator und Geometrie integrieren. Darauf Dock, Sichtbarkeit, Glas, Leisten und Desktop-Bereiche aufbauen. Danach Einstellungen und Profile über die normalen Einstiegspunkte anbinden. Den Abschluss bilden automatisierte Tests, die dokumentierte Hardware-Abnahme und die Paketerstellung. Hardware-Freigaben werden im Testbericht separat ausgewiesen.


## Zuordnung der Windows-Komponenten

| Pfad oder Gruppe | Geprüfter Schwerpunkt |
|---|---|
| Program, App, Settings, Native, DockNative | Start und Ende, IPC, Systemereignisse, HWND- und GDI-Lebensdauer, Konfigurationsformat, Taskleiste und Explorer. |
| Dock, DockModel, DockTiles, DockPopups, DockIconLook | Fensterinventar, Pin-Gruppen, App-Fokus, Vorschauen, Monitorbezug, Iconcache und Drag-and-drop. |
| Liquid, GlassWindow, MenuBar, Zeichen- und Theme-Hilfen | Offscreen-Puffer, Pixelverarbeitung, Hintergrundabtastung, Timer, AppBar und DPI. |
| Fences, Launcher, Spotlight, Cleanup und erweiterte Dialoge | Dateioperationen, Desktopgrenzen, Such- und Sortierpfade. Rekursive Dateimuster konnten bei mehreren Sternen auf dem UI-Thread sehr lange laufen. |
| Widgets, Widget-Erweiterungen, MediaNow, Wetter, Kalender, GitHub, Clipboard und Leistungsdaten | Native und externe Datenquellen, Timer, Cachebesitz, Hintergrundarbeit und Aktivität bei ausgeblendeter Oberfläche. |
| Ursprüngliche Release-Dateien, Installer, Skripte und Workflows | Produktidentität, Updatequelle und Verteilung. Die ursprünglichen Release-Workflows sind im Studio-Zweig inaktiv archiviert. Der neue CI-Workflow baut Windows-Code und führt Kernprüfungen aus. |

Der Windows-Compiler bindet Standardbibliotheken des .NET Frameworks ein, zusätzlich System.Management und Microsoft.VisualBasic. Win32-, Shell-, DWM- und GDI-Einstiegspunkte kommen aus Windows. Es gibt für diese Windows-EXE keinen NuGet-Restore. Sprachdateien, Logo und Icon stammen aus der MIT-lizenzierten Quelle. Der Build bindet genau vier JPGs unter assets/scenes ein. Für sie liegen CC0-Text und Bildnachweis vor. Android, Linux, Snap und vorhandene Binärpakete gehören zur historischen Quelle und werden in den Studio-Windows-Binärpaketen nicht verteilt.

## Erledigte und offene Prioritäten

Die Schritte und Belege sind im [Changelog](../CHANGELOG.md) und [Testbericht](TESTBERICHT.md) zugeordnet. Für den sporadischen Absturz fehlt weiter eine ursprüngliche Fehlersignatur. Offene Abnahmen mit hoher Auswirkung sind der echte Explorer nach Prozessabbruch und Deinstallation, Display-Hotplug, Standby und Spiele. Der begrenzte Laufzeittest deckt langfristiges Speicherwachstum nicht vollständig ab. [Offene Einschränkungen](EINSCHRAENKUNGEN.md)
