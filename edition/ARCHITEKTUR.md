# Architektur der Windows-Edition

## Anmeldung und Oberfläche ab 1.4.0

StudioLogin nutzt ab 1.4.1 einen benutzerspezifischen Anmeldetrigger der Windows-Aufgabenplanung mit `--startup`, interaktivem Token, normalen Rechten und ohne Passwort. Der bisherige Run-Eintrag dient als Fallback. Das Prüfen der Aufgabe läuft nach dem Start der Oberfläche auf einem Hintergrundthread. Eine unterbrochene Sitzung wird diagnostiziert und ohne Rückfrage fortgesetzt. Nur `--safe` öffnet den Wiederherstellungsdialog. Erst ein erfolgreich gezeichnetes Dock mit Inhalt erlaubt das Verbergen der Taskleisten. Drei zeitlich begrenzte Kontrollen prüfen nach dem Start Anzeigegeometrie und Wallpaper-Prozess. Die Shell-Wiederherstellung bleibt unabhängig.

TrayApps liest Prozesse und Infobereich seriell im Hintergrund. Der UI-Thread übernimmt nur fertige Ergebnisse zur aktuellen Filtergeneration. Das Dock gruppiert laufende Fenster per Schlüssel. Die erste Glaszeichnung verwendet die Tönung bis zum lokalen Bildausschnitt. Der automatische Versionscheck merkt sich den HTTP-ETag nur für eine bereits aktuelle Installation.

## GlassWallpaper

[Modulaufbau und Prozessgrenzen](GLASSWALLPAPER.md) beschreiben die optionale Animation, die Verbindung mit Explorer und das Verhalten bei Ausfällen.

## Einrichtung und Updates ab 1.3.0

FirstRun prüft beim interaktiven Start vor dem Erzeugen der Sitzung, ob settings.ini oder eine Sicherung existiert. Die explizite Auswahl wird einmal als bereits importierte Pin-Liste gespeichert. Auch eine absichtlich leere Auswahl bleibt erhalten.

StudioUpdates prüft nach 30 Sekunden und dann stündlich, ob die letzte erfolgreiche Prüfung mindestens 24 Stunden zurückliegt. Nur bei Fälligkeit oder manueller Anforderung wird der öffentliche GitHub-Endpunkt von TobiasHeri/GlassDeskStudio abgerufen. Netzwerk und Prüfsummen laufen im Hintergrund. StudioRelease akzeptiert nur stabile Versions-Tags und die passende Datei desselben Releases. Die Prüfung umfasst Dateigrösse, SHA-256 aus der Release-API und bei einer EXE die Assembly-Version. Ein MSI wird dem Windows Installer übergeben. Eine einzelne EXE wird im gleichen Ordner ausgetauscht und nach Freigabe des Instanz-Mutex neu gestartet. Bei einem Fehler während des zweiten Umbenennens wird die vorige Datei zurückverschoben.

## Lebenszyklus

`Program.Main` ist der STA-Einstiegspunkt. Ein benannter Mutex begrenzt das laufende Studio auf eine Instanz pro Benutzer, Windows-Sitzung und Win32-Desktop. Zwei benannte Ereignisse vermitteln „Einstellungen öffnen“ und „Beenden“. Die Warteoperationen leiten die Arbeit über `BeginInvoke` an den WinForms-Thread weiter. Der Besitzer gibt die registrierten Warteoperationen und den Mutex beim Verlassen frei.

Vor dem Aufbau der Fenster stellt Studio ausstehende Explorer-Zustände wieder her. Ein Sitzungsmarker dokumentiert einen nicht abgeschlossenen Start. `RecoveryForm` kann die vorhandenen Einstellungen öffnen oder beide Konfigurationsgenerationen in einen lokalen Sicherungsordner verschieben. Während dieses Dialogs werden Dock, Widgets und Shell-Eingriffe noch nicht gestartet.

`App` verwaltet Infobereich, Monitorfenster, Desktop-Bereiche und Systemereignisse. `DisplaySettingsChanged` und das Fortsetzungsereignis nach einem Energiesparzustand laufen über einen 300-ms-Timer auf dem UI-Thread zusammen. Dort aktualisiert Studio die Bildschirmzuordnung und ordnet vorhandene Fenster neu zu.

## Fenster und Bildschirme

| Verantwortung | Implementierung |
|---|---|
| Identität, Arbeitsbereich, DPI | `MonitorTarget.Inventory` liest Windows-Displays, Geräteschnittstellen und effektive DPI. Der Geräteschnittstellenpfad dient als Schlüssel, der Anzeigename als Rückfallwert. |
| Nutzereinstellungen pro Ausgabe | `Settings.Displays` enthält `MonitorOptions`. Das Format liest auch frühere Eintragslängen ein. Abmessungen werden erst beim Layout in Geräte-Pixel umgerechnet. |
| Zuweisung von Fenstern | `App.UpdateMonitorWindows` gleicht getrennte Dictionaries für Docks und Leisten mit den aktiven Ausgaben ab. Entfernte Fenster lösen AppBar-Reservierungen und geben Renderressourcen frei. |
| Platzierung | `MonitorTarget.Place` arbeitet in virtuellen Desktopkoordinaten, auch bei negativem Ursprung. Die maximale Fenstergrösse ergibt sich aus der verfügbaren Kante und dem Arbeitsbereich. |
| Auto-Hide | `DockWindow` kombiniert das zugeordnete Display, sichtbare Fensterrechtecke, Maximierung, Vollbild und Interaktion. `HideDelay` verlangt eine kontinuierliche Verweildauer. Das vollständig ausgeblendete native Fenster erhält `Hide()`. |
| Laufende Programme | `DockApps` verwendet kurzzeitig dieselbe Fensterliste für mehrere Docks. Der optionale Monitorfilter wird vor der Gruppierung ausgewertet. DWM-Vorschauen gehören zum Dock-Popup. |
| Obere Leiste | `MenuBar` registriert eine AppBar über `DockNative`. Bei fehlgeschlagener Reservierung bleibt die Leiste verborgen. Die Leiste übernimmt das genehmigte Rechteck, wenn es innerhalb ihrer Ausgabe liegt und die erforderliche Höhe bietet. Nach einem Explorer-Neustart fordert sie die Reservierung erneut an. [Windows-AppBar-Protokoll](https://learn.microsoft.com/en-us/windows/win32/shell/application-desktop-toolbars) |

Einige übernommene Dialoge adressieren das erste aktive Dock. Diese Kompatibilitätsschicht ist im Code als `App.Dock` und `App.Bar` sichtbar. Die Koordination aktiver Monitore erfolgt über die Dictionaries.

## Rendering

`DockWindow` berechnet die Positionen und Animationszustände. `LiquidSurface` verarbeitet den erfassten Hintergrund mit wiederverwendeten Puffern. `LayeredCanvas` verwaltet DIB, Speicher-DC und den zuletzt übertragenen Bildinhalt. Der Pfad zu `UpdateLayeredWindow` prüft Ressourcenfehler. Das Rendering verwendet WinForms, GDI+, GDI und für unterstützte Fenstervorschauen DWM.

Der Dock-Timer berücksichtigt Bewegung und Hintergrundänderungen. Glättung arbeitet mit der verstrichenen Zeit und der eingestellten Animationsgeschwindigkeit. Die Zielbildrate ist eine Obergrenze. Ruhige oder unsichtbare Docks prüfen Rand und Fensterzustand mit geringerer Frequenz. Bewegte Hintergründe benötigen weiterhin Bildschirmabtastungen. `IconLook` übernimmt die Darstellung zwischengespeicherter Icons. Desktop-Bereiche halten eigene Bitmap-Kopien für bearbeitete Icons und geben alte Kopien bei Stilwechsel oder Entfernung frei.

## Daten und Wiederherstellung

`StudioStorage.Replace` schreibt zuerst eine temporäre Datei im Zielverzeichnis, leert den Dateipuffer und ersetzt dann die Zieldatei. `Settings.Read` begrenzt Datei-, Eintrags-, Index- und Rechteckgrössen. Studio-Dateien besitzen eine Abschlusszeile. Originalkonfigurationen können eingelesen werden. `StudioProfiles` speichert vollständige Layouts unter eigenen Dateinamen. `StudioPanel` hält bis zu zehn serialisierte Zustände als Undo-Verlauf.

`ShellRecovery` ermittelt die Sitzung und den Windows-Desktop. Vor der ersten Shell-Änderung startet es dieselbe EXE in einem unabhängigen Wartemodus. PID, Startzeit und ein einmaliges Bereitschaftsereignis ordnen Wächter und Besitzer einander zu. Erst nach Bereitschaft des Wächters und erfolgreichem Speichern des Vorzustands ändert Studio Explorer. Bei einem Prozessende erwirbt der Wächter den Besitz, falls inzwischen keine neue Instanz übernommen hat. Die neue Instanz prüft das gemeinsame Journal ebenfalls beim Start. Ein Eintrag verschwindet nach Prüfung des zurückgelesenen Zustands. Ungültige Einträge werden zur Diagnose archiviert.

Die vollständige Taskleistenausblendung verwaltet die primäre und sekundären Taskleisten desselben Shell-Prozesses. Studio sichert ihre ursprüngliche Sichtbarkeit als temporäre HWND-Eigenschaft und verwendet das Shell-Journal als Signal für den unabhängigen Wächter. Das Wiedereinblenden folgt dem zuvor erfassten Fensterzustand. Ein WinEvent-Hook reagiert auf Sichtbarkeitsereignisse. Ein Intervalltimer dient als Rückfallebene für neu erzeugte Shell-Fenster. Studio verwendet dabei keine Änderung der Windows-Auto-Hide-Einstellung. [ShowWindowAsync](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-showwindowasync) · [SetWinEventHook](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-setwineventhook)

Native Explorer-Icons und Desktop-Dateien sind unterschiedliche Ressourcen. `Organizer` ermittelt Benutzer- und öffentlichen Desktop. Die Dateitransferlogik schützt Quellen innerhalb dieser Ordner. Virtuelle Gruppen speichern Pfade, Regeln und Zuweisungen. Die Positionen von Studio-Bereichen gehören zum Layout. Explorer behält die Verwaltung seiner eigenen Iconpositionen.

## Abhängigkeiten und Grenzen

Die produktive EXE braucht keine zusätzlich ausgelieferten NuGet-Bibliotheken. `edition/build.ps1` verwendet den Framework-C#-Compiler, Windows Forms, System.Drawing, System.Management und Microsoft.VisualBasic. Die Windows-System-DLLs liefern Fensterverwaltung, Shell, Grafik, Monitore und Leistungszähler. Nur der MSI-Build braucht WiX. Nur die Integrationstests und das Downloadpaket brauchen Python. Die Lizenzen der verteilten Assets sind in der [README](../README.md) aufgeführt.

`App`, `DockWindow` und einige ursprüngliche Widgetklassen bündeln weiterhin mehrere Aufgaben. Besonders Shell-Iconauflösung, Datei- und Ordnerlisten sowie einige Legacy-Dialoge können auf dem UI-Thread arbeiten. Das dokumentierte Kurzzeitprofil dient als Ausgangspunkt für weitere Optimierungen. [Bekannte Einschränkungen](EINSCHRAENKUNGEN.md)

