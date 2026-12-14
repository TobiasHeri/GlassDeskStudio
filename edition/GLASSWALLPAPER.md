# GlassWallpaper

## Leistung ab 1.9.6

Unter **Wallpaper** den Bildschirm und den Hintergrundtyp wählen. **FPS-Limit** speichert 5 bis 144 Bilder pro Sekunde je Kombination. Vorhandene Profile behalten ihr bisheriges Limit als Ausgangswert. **Alle** überträgt das Limit der aktuellen Szene. In Synchron und Panorama teilen sich die Bildschirme die Szene, haben aber eigene Obergrenzen. Zurücksetzen entfernt dort die lokale Ausnahme. Die Vorschaubox bleibt auf 15 FPS begrenzt.

- **Bei Verdeckung pausieren** ist voreingestellt. Alle 350 ms prüft Studio pro Arbeitsfläche, ob ein oder mehrere Fenster sie lückenlos bedecken. Die Ansicht behält beim Pausieren ihre Texturen. Deaktivieren entfernt den Renderkontext. Bei ausgeschalteten Anzeigen kann die bewusst geöffnete Studio-Vorschau weiterlaufen.
- **Spielpause → Dieser Monitor** pausiert bei einem Spiel oder Vollbildfenster im Vordergrund nur die betreffende Anzeige. Eine explizite Wahl von **Alle Monitore** hat Vorrang. Für durchsichtige Fenster nutzt Windows unterschiedliche Techniken. Layered-Fenster werden vorsichtshalber ignoriert. Glasflächen, abgerundete Ecken und Sonderformen sind anhand von Fensterrechtecken nur näherungsweise erkennbar.
- **Renderqualität → Auto** setzt bei Überlastung der 3D- und Bildshader zunächst beide Renderdimensionen auf 86 Prozent, bevor die nächste Detailstufe greift. Die Steuerung beobachtet Bildintervalle und die Dauer der Frame-Aufrufe, nicht den GPU-Prozentwert. Matrix behält die native Schriftauflösung.
- **Adaptive Bildrate** ist optional. Sie senkt bei verfehlten Bildzeiten in Schritten von 12,5 Prozentpunkten die Obergrenze bis auf die Hälfte. Nach drei Minuten ohne Eingabe gilt ebenfalls das halbe Limit, mindestens 5 FPS. Die Rückkehr aus dem Leerlauf erfolgt bei Eingabe, die Erholung von Überlastung nach jeweils fünf guten Messfenstern.
- Hintergrundübergreifend teilen kompatible WGL-Kontexte unveränderliche Rauschtexturen und gleich grosse Bildatlanten. Schreibbare Puffer für Strömung, Brechung, Platine und Lichtbahnen bleiben getrennt. Bei fehlender Treiberunterstützung arbeitet jede Anzeige separat.

[Messungen und Testgrenzen](TESTBERICHT.md)

## Studio 1.9.0

Wähle **Wallpaper → Bildschirm → Hintergrundtyp**. Bei **Individuell** bleiben Farben, Effekte und Leistungsoptionen pro Bildschirm getrennt. **Alle** überträgt genau einen Wert. **Synchron** teilt den Stil, **Panorama** verwendet den virtuellen Desktop. Synchron und Panorama übernehmen den gerade ausgewählten Stil. Individuell stellt die getrennten Profile wieder her. Sakura Train verwendet bei horizontalem Panorama drei Landschaften mit durchgehender Schiene. Unter **Landschaft** sind Wassermühle, Fuji, Torii und Original einzeln wählbar, wenn Panorama ausgeschaltet ist. Das virtuelle Desktoprechteck bestimmt die Bildausschnitte. Bei versetzten Monitoren können Teile der Strecke ausserhalb der sichtbaren Fläche liegen. Die Vorschau läuft mit maximal 15 FPS und endet beim Verlassen der Seite. Die Auswahlliste lädt kleine Standbilder aus dem Renderer.

| Szene | Einstellungen und Verhalten |
|---|---|
| Cyber Terrain | Kamerahöhe, Berge, Nebel und Gitter. Der Shader berechnet die Schnittpunkte mit einer bewegten Höhenlandschaft und filtert die Linien nach ihrer Pixeldichte. |
| Living Circuit Board | Dichte, Signale, Leuchten und neue Struktur. Die Grafikkarte speichert Leiterbahnen, Gruppen und Signalwege pro Ansicht. Optional steuern geglättete CPU- und RAM-Werte die Schaltung. |
| Liquid Fluid | Wirbel, Zähigkeit, Tinte, vier Farbmodi, automatischer Fluss und Mausimpulse. Zwei wiederverwendete RGBA16F-Texturen enthalten Geschwindigkeit, Farbstoff und abwechselnd Wirbel oder Druck. Je nach Qualität 136, 256 oder 448 Zeilen und 4, 8 oder 14 Druckiterationen. |
| Realistic Earth | Position, Grösse, Distanz, Wolken, Atmosphäre, Sterne und Parallaxe. Filmisch setzt die Sonne frei. Echtzeit nähert die Sonnenrichtung einmal pro UTC-Minute aus Jahreszeit und Uhrzeit an. Texturen mit 1024 oder 2048 Pixeln Breite bleiben lokal. |
| Sakura Train | Tag, Sonnenuntergang, Nacht oder lokale Uhrzeit. Wind, Blüten, Zugfrequenz und Mausparallaxe sind einstellbar. Der Zug fährt zwischen den Pausen selbständig durch die Landschaft. |
| Rainy Window | Unter **Effekte** aktivieren. Stärke, Grösse, Tempo, Unschärfe, Brechung und optional ein langsamer Gewittereffekt. Der Shader liest ausschliesslich das Renderziel des Wallpapers. Ohne Regen entfällt dieser Durchlauf. |

Die Option **Auf Musik reagieren** analysiert lokal die Windows-Wiedergabe in den ersten drei neuen Szenen. Sie ist standardmässig aus. Die Analyse läuft im Wallpaperprozess, verwendet den Wiedergabe-Endpunkt und verwirft die Daten. Der Vorschauprozess öffnet kein zusätzliches Audiogerät. Der Desktop reagiert auf den Bass und die geglättete Lautstärke, aus tiefen, mittleren und hohen Anteilen zusammengefasst. Bei einem Gerätefehler wird der nächste Versuch um 30 Sekunden verzögert.

**Neue Variante** ändert visuelle Parameter. Die bestehenden Profile, die automatische Speicherung und das Rückgängigmachen gelten weiter. **Stil zurücksetzen** stellt die Vorgaben des gewählten Typs samt Effekten wieder her.

**Auto** beginnt ausgewogen. Die Zeitsteuerung wertet jeweils mindestens vier Sekunden aus und verringert bei klar verfehlter Bildrate die Qualität. Erhöhen erfordert fünf gute Zeitfenster. Leistungsmodus und Energiesparen haben Vorrang. Bei individuellen Pausen ruht die lokale Zeit. Verdeckte Teile eines Panoramas folgen beim Aufdecken wieder der gemeinsamen Zeit. Die Spielpause ist je Anzeige oder für alle wählbar. Das zusätzliche Pausieren bei maximierten Fenstern setzt eine verdeckte Arbeitsfläche auf dem aktiven Bildschirm voraus. Die Windows-Sitzung und der Anzeigezustand werden über Nachrichten überwacht. **OLED-Schonmodus** begrenzt die Helligkeit und verschiebt die Szene, soweit der Shader es unterstützt. Die separate Dimmung greift nach drei Minuten ohne Eingabe. Beides kann das Risiko statischer Bilder reduzieren. Ein Schutz vor Einbrennen ist nicht garantiert.

Die neuen Shader und Bilder sind Ressourcen der EXE. RainHost verwaltet die Bildschirmflächen, die Bildtaktung und gemeinsame Signale. RainRenderer gibt beim Wechsel die vorherigen Programme, Simulationspuffer und grossen Texturen frei. Im Fehlerfall bleibt Matrix als Rückfalloption. Bei fehlendem Regenshader bleibt die Szene ohne Regen sichtbar. Die Vorschau hat einen eigenen Prozess. Studio liest auch die drei älteren Formate der RainStyle-Werte. Vor einem Downgrade sollten die Einstellungen aus einer passenden Sicherung wiederhergestellt werden.

## Bestehende Hintergründe

Über **Anordnung → Individuell** und **Hintergrundtyp** lässt sich für jeden Monitor ein eigener Effekt wählen. Clouds 2 nutzt einen nativen OpenGL-Shader nach Vanta.js mit eigener Rauschtextur. Bei Clouds 2 gelten die bisherigen Grenzen. Die drei Qualitätsstufen begrenzen die interne Bildfläche auf etwa 0,22, 0,64 oder 1,6 Millionen Pixel pro Anzeige. Der Energiesparmodus reduziert die interne Auflösung und begrenzt die Bildrate auf 12 FPS. Die Lizenz ist in LICENSE enthalten.

Für Black Hole sind die Obergrenzen 0,64, 5,2 und 8,4 Millionen Pixel. Black Hole verwendet zwei vorberechnete Schnittpunkte pro Lichtstrahl. Für Panorama werden die Koordinaten im gemeinsamen virtuellen Desktop berechnet. Bei einer Änderung der internen Auflösung, Monitorposition oder Desktopgrösse baut die GPU die Karte neu auf. Die Plasmaanimation verwendet diese Daten bei jedem Frame erneut.

## So richtest du den Regen ein

1. Beende eine bereits laufende Studio-Version über das Infobereich-Symbol. Beende Lively für den Test. Du kannst es installiert lassen.
2. Starte Studio, öffne die Einstellungen über das Infobereich-Symbol und wähle **Wallpaper** unten in der Navigation. Die Suche findet auch «Zeichensatz» oder «FPS-Limit».
3. Sieh dir die Vorschau an. Wähle den Bildschirm und ein Farbprofil. Schalte **GlassWallpaper aktivieren** ein. **Auf diesem Monitor** nimmt einzelne Anzeigen aus. Neue Anzeigen sind zunächst eingeschlossen.
4. **Individuell** speichert Stile pro Windows-Gerätekennung. **Synchron** wiederholt das gleiche Muster ab der linken oberen Ecke jeder Anzeige. Bei unterschiedlichen Grössen siehst du einen anderen Ausschnitt. **Panorama** berechnet eine durchgehende Fläche gemäss der Monitoranordnung in Windows. Die letzten beiden Modi teilen einen Stil und rechnen in physischen Pixeln. Beim ersten Wechsel starten sie mit Matrix Classic. Im individuellen Modus wird die Windows-Skalierung berücksichtigt.
5. Wähle Matrix Classic, Crimson, Neon Purple, Ice Blue, Minimal Dark oder OLED Black. **Wallpaper-Profil speichern** sichert Farben, Bewegung und Leistungsoptionen als Kopie im aktuellen Studio-Profil. Maximal 64 eigene Namen mit je 40 Zeichen. **Stil zurücksetzen** setzt den gewählten Hintergrundtyp auf seine Standardwerte. Der Pfeil neben einem Wert setzt nur diesen zurück. Änderungen werden automatisch gespeichert.
6. Zum Ausschalten den Hauptschalter deaktivieren oder Studio beenden. Windows behält seine eigene Hintergrundkonfiguration. Studios automatischer Bildwechsel setzt während des Regens aus. Windows-Diashows oder andere externe Programme können das darunterliegende Bild weiterhin ändern.

## Gestaltung und Leistung

- Hintergrund, Primär- und Sekundärfarbe sind frei wählbar. Optional folgt die Primärfarbe dem GlassDock-Farbton. Die Regenbogen-Variante erzeugt ihre eigenen Farben. Deckkraft und Helligkeit wirken auf die Zeichen. Der Hintergrund ist deckend. Leuchten beeinflusst den Lichthof.
- Wähle Katakana und Ziffern, Dezimalzahlen, Binärzeichen, lateinische Zeichen oder Symbole. Geschwindigkeit steuert die Zahl der Zeilen pro Sekunde. Zeichenwechsel steuert die Häufigkeit der Symboländerungen innerhalb einer Spur. Grösse, Dichte, Spaltenabstand, Spurlänge und eine zweite Ebene bestimmen die Bildfülle. Die Maus kann Zeichen verdrängen, ohne Mausklicks abzufangen.
- Änderungen am Schieberegler werden beim Loslassen übernommen. Die Vorschau zeigt einen kleinen eigenen Ausschnitt mit maximal 15 FPS. Sie erzeugt keinen massstabsgetreuen Monitorverbund.
- Das Limit liegt bei 5 bis 144 FPS. Es ist eine Obergrenze. Energiesparen oder Studios LowPower begrenzen auf maximal 12 FPS und eine Ebene. Beginne auf dem Laptop mit 20 bis 30 FPS und einer Ebene.
- **Spielpause** berücksichtigt die aktive Vollbildanwendung und Spiele aus bekannten Installationspfaden. Standardmässig pausiert die Ausgabe auf dem betroffenen Monitor. «Alle Monitore» auf einem aktiven Bildschirm pausiert alle Ausgaben. «Nie» deaktiviert die lokale Regel. Jede Anzeige hält ihre Animationszeit während einer Pause an. Spiele ausserhalb bekannter Ordner und verdeckte Vollbildfenster werden nicht sicher erkannt.
- Bei fehlendem Hintergrund zuerst Lively beenden und den Monitor-Schalter prüfen. Bei Grafikproblemen im Studio-Datenordner `studio.log` ansehen. Nach drei aufeinanderfolgenden Renderfehlern endet der Hilfsprozess. Den Schalter aus- und wieder einschalten, um ihn neu zu starten. Bleibt die Shell-Struktur unbekannt, wartet das Modul auf eine passende Struktur. Ein freies Vordergrundfenster dient nie als Ersatz.

## Aufbau und Herkunft

Studio verwendet WinForms und die vorhandene INI-Speicherung. `RainSettings.cs` enthält Profile, Wertebereiche und Anzeigezuordnung. `StudioWallpaper.cs` integriert die Einstellungen. `RainHost.cs` startet bei Bedarf dieselbe EXE mit dem internen Argument `--wallpaper`. Alle Anzeigen teilen einen Hilfsprozess. Nur während der Vorschau kann ein zweiter laufen. Benannte Ereignisse melden Änderungen und das Ende. Die Hilfsprozesse überwachen den Besitzer. Bei dessen Ende verschwinden ihre Fenster. Es gibt keinen Zusatzdienst und keinen Eintrag in der Registry für das Wallpaper.

Der Host sucht die Explorer-Symbolebene und den dahinterliegenden WorkerW. Bei einem angehobenen Desktop ist ein transparent hit-testendes, deaktiviertes Kindfenster innerhalb von Progman unterhalb von SHELLDLL_DefView vorgesehen. Der klassische Desktop erhält Kindfenster im dahinterliegenden WorkerW. Die Struktur wird regelmässig geprüft. Die bereits vorhandenen Anzeige- und Aufwachereignisse stossen eine Aktualisierung an. Die Nachricht 0x052C und die Explorer-Fensterhierarchie sind undokumentierte Windows-Details und können sich ändern.

`RainRenderer.cs` verwendet Windows-OpenGL, einen pro Kontext erzeugten Zeichenvorrat aus Systemschriften und wiederverwendete Vertex-Puffer. Ein gemeinsamer Zeitwert und reproduzierbare Spaltenmuster ermöglichen übergreifende Ansichten. Pro Bildschirm gibt es einen eigenen Rendertermin. Ein langsamer Grafiktreiber kann andere Ausgaben im selben Prozess bremsen. Die GPU-Beschleunigung hängt vom Treiber ab.

Studio basiert auf dem MIT-lizenzierten GlassDesk. [Matrix Rain Customizable](https://github.com/bad1dea/lively_matrix/tree/4abb87ed72ecf88d48da4543098489a2cc740800) verwendet HTML-Canvas mit 14-Pixel-Zeichen, einem 50-ms-Takt, ausblendenden Spuren und optionalem Farbwechsel. Der geprüfte Stand enthält keine explizite Lizenzdatei. [Lively](https://github.com/lively-community/lively) nennt GPLv3. [WinDesktopCore](https://github.com/lively-community/lively/blob/core-separation/src/Lively/Lively/Core/WinDesktopCore.cs) diente als Referenz zur Fensterhierarchie. Animation und Anbindung sind eigenständig geschrieben. Kein Code, keine Schriften und keine Bilddateien dieser Projekte werden mitgeliefert. Die optische Annäherung verwendet berechnete Spuren anstelle des Canvas-Bildspeichers.

## Messungen und Prüfung am 12.12.2026

Windows-Testdesktop mit separaten portablen Daten, Intel Arc Pro Graphics. Die folgenden Bilder sind echte 512 × 512-Ausschnitte aus dem OpenGL-Puffer.

[Matrix Classic](messdaten/Matrix-Classic.png) · [Neon Purple](messdaten/Neon-Purple.png)

| Messung bei 3440 × 1440 | Bilder | Zeit | CPU-Zeit des Testprozesses | Private Bytes |
|---|---:|---:|---:|---:|
| Matrix Classic mit Tiefe, 30 FPS | 90 | 3,013 s | 171,875 ms | 69 MiB |
| Gleiches Profil mit Energiesparen | 36 | 3,009 s | 31,25 ms | 69 MiB |

Kurzer Einzelvergleich nach dem Aufwärmen mit eigener Taktung des Tests. Kein Nachweis einer dauerhaften Einsparung oder eines Vorteils gegenüber Lively. Ein separater [15-Sekunden-Lauf](messdaten/GlassWallpaper-3.csv) des Hilfsprozesses mit drei Ausgaben und simulierter Shell ergab nach vier Sekunden Aufwärmzeit 1,1094 s CPU-Zeit, zuletzt 80,8 MiB private Bytes und 240,2 MiB Working Set. Die drei Stichproben zeigten je 397 Handles, 17 GDI- und 17 USER-Objekte. Andere Tests liefen zeitweise parallel. Keine GPU-Last, Akkulaufzeit, physische Ausgabe-FPS oder Langzeit-Leckfreiheit gemessen.

Automatisiert bestanden sind Wertebegrenzung, Profil-Rundlauf, Pausenlogik, Pixelprüfung aller sechs Profilbasen mit variierenden Zeichen- und Farbmodi, Ausschnittvergleich für Panorama unter 1 % Pixelabweichung, Vorschau-Kindfenster und gespeichertes FPS-Limit. Auf den erkannten Anzeigen 1920 × 1200 bei 125 %, 3440 × 1440 und 2560 × 1440 bei 100 % wurden drei Kindfenster in zwei nachgebildeten Shell-Strukturen festgestellt. Wechsel der Shell-Struktur zur Laufzeit, Ausschluss einer Anzeige, Wechsel auf Panorama, Deaktivierung und hartes Ende des Besitzers bestanden. Die Sichtbarkeit des Symbolfensters wurde geprüft. Die Tests beweisen weder die optische Komposition durch den echten Explorer noch die Bedienbarkeit der Icons.

Reproduktion im Quellordner mit Windows PowerShell und Python unter Windows nach dem Studio-Build

```powershell
.\edition\build.ps1 -TestMain RainBench -TestFile edition/RainBench.cs
python edition/windows-smoke.py --rain --observe 15
.\edition\build.ps1 -TestMain UiChecks -TestFile edition/UiChecks.cs
.\edition\test.ps1
python edition/windows-smoke.py
```

## Noch am echten Arbeitsplatz prüfen

1. Lively beenden, unveränderten Hintergrund festhalten, Regen aktivieren. Desktop-Icons anklicken, verschieben und öffnen. Win+D mehrmals ausführen. Normale Fenster müssen davor bleiben.
2. Explorer über den Task-Manager neu starten. Nach dem Wiederaufbau müssen Icons und Regen ohne zweite Studio-Instanz erscheinen. Nach Ausschalten muss das Windows-Bild sichtbar sein.
3. Mit beiden Monitoren alle drei Modi, negative Koordinaten, unterschiedliche Hz und DPI prüfen. Ultrawide abziehen und wieder verbinden. Zuordnung und Panoramaübergang prüfen.
4. Standby und Ruhezustand durchlaufen. Auf einem Monitor ein Vollbildspiel starten, Alt-Tab und alle Pausenmodi prüfen. Den zweiten Monitor beobachten.
5. Mehrere Stunden CPU, GPU, Speicher und Handles vergleichen. Ein- und Ausschalten, Profilwechsel und Beenden wiederholen. Erst nach diesen Prüfungen über eine Deinstallation von Lively entscheiden.
