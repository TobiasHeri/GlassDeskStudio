# Testbericht · GlassDesk Studio

## 1.9.9 · Panorama

130 Tests bestanden. OpenGL-Galerie 37 rendert drei Ausschnitte aus 7920 × 1440 in 2560 × 1440, 3440 × 1440 und 1920 × 1200. Im separaten verkleinerten Vergleich beider Fahrtrichtungen ergaben sich null abweichende Pixel. Die neue Quelle ist 2079 Pixel breit. Ein proportionaler Ausschnitt und kubische Rekonstruktion verhindern horizontale Streckung, ersetzen jedoch keine nativ in 7920 Pixeln gezeichnete Landschaft. Ausgewogen kann durch die höhere Auflösung mehr GPU-Zeit benötigen. Keine Verbrauchsmessung für diesen Build.

## 1.9.7 · Notch und Panorama

130 automatisierte Prüfungen, darunter Profilwechsel, Monitorzuordnung und Tastensequenzen. Renderprobe des dreiteiligen Panoramas mit `--gallery 37` auf Hin- und Rückfahrt. Test-Shell mit drei Anzeigen, Wechsel auf zwei und zurück ins Panorama. Acht Szenen mit und ohne Regen bis 4K. Drei AppBar-Reservierungen bleiben auf dem isolierten Desktop blockiert.

Die Notch nutzt Windows-Leistungszähler. Argus wird lokal über die Standardinstallation aufgerufen. Abweichungen zwischen Messintervallen oder GPU-Engines sind möglich. Die Positionierung bereits geöffneter oder erhöhter Fenster, alle individuellen Tray-Apps und Schaltflächen im echten Explorer sowie physische Bildschirmübergänge sind manuell zu prüfen. Die beiden zusätzlichen Landschaften wurden mit Bildgenerierung aus der vorhandenen Szene erstellt und werden lokal aus einem gemeinsamen Atlas gemischt.

## 1.9.6 · GlassWallpaper

Intel Arc Pro, eigener Windows-Testdesktop, echtes OpenGL, drei physische Anzeigen. [Rohdaten](messdaten/Wallpaper-196.txt). In jeder Zeile kommt ein Monitor hinzu. Alle drei zeigen gleichzeitig ihre eigene Szene in Ausgewogen. 30,00 FPS je Anzeige, keine dynamische Reduktion. Median je Spalte aus drei Läufen à 8 Sekunden nach 18 Aufwärmbildern. Reihenfolge alt, neu, neu, alt, alt, neu. Alte Mess-EXE aus dem Stand 3093521 mit Messroutine vor den Renderänderungen. Ein erster Lauf mit Terrain statt Sakura auf dem Ultrawide wurde wegen des Profilwechsels aus diesem Vergleich ausgeschlossen.

| Anzeigen | GPU-Engine % alt → neu | CPU ms/s alt → neu | Privater Speicher MiB alt → neu |
|---|---:|---:|---:|
| 3440 × 1440 Sakura Train | 9,02 → 6,51 | 15,62 → 15,62 | 91,9 → 91,6 |
| + 2560 × 1440 Black Hole | 14,83 → 13,07 | 25,39 → 31,25 | 121,3 → 122,6 |
| + 1920 × 1200 Sakura Train | 21,46 → 17,63 | 33,20 → 37,11 | 144,7 → 136,6 |

Drei Anzeigen bei 15 FPS im separaten Einzellauf ergaben 8,08 % GPU-Engine, 13,67 CPU-ms/s und 135,5 MiB. Das misst die reduzierte Rate, nicht den automatischen Übergang nach drei Minuten. CPU-Zeit schwankt stark und verbesserte sich im Median nicht. Bei drei Anzeigen lag die GPU-Engine vorher zwischen 21,08 und 21,80 %, danach zwischen 17,33 und 18,96 %.

Die Messung nutzt die Differenz der höchsten kumulierten RunningTime pro Testprozess aus Win32_PerfRawData_GPUPerformanceCounters_GPUEngine. Das ist eine Näherung für die stärkste Engine. Ein Wechsel der Engine oder unterschiedliche Taktraten beeinflussen den Wert. Argus misst möglicherweise weitere Prozesse oder andere Engines. Der Test zeichnet alle Szenen unabhängig von Verdeckung und ohne den normalen Host in eigenen Fenstern. Er misst weder DWM noch die gesamte Studio-Anwendung oder die verbrauchte Energie. CPU-Zeit umfasst alle Prozess-Threads. 10 ms/s entsprechen einem Prozent eines logischen Kerns. Private Bytes sind kein Working Set und kein VRAM-Messwert.

### Einzeltests

3440 × 1440, je ein Durchlauf pro Version und Szene bei 30 FPS, GL_TIME_ELAPSED in ms/Bild. GPU-Takt und konkurrierende Last wurden nicht fixiert. Einzelwerte erlauben keine generelle Aussage über einen Geschwindigkeitsgewinn.

| Hintergrund | 1.9.5 | 1.9.6 | Änderung oder geprüfter Pfad |
|---|---:|---:|---|
| Matrix Rain | 0,273 | 0,289 | Sichtbare Zeilen begrenzen, transparente Zeichen früher überspringen. Glyphen und Glow bleiben im Atlas. |
| Clouds 2 | 9,611 | 6,290 | Dichte abschätzen, leere Lichtproben vermeiden, erste Rauschprobe wiederverwenden |
| Black Hole | 1,975 | 2,492 | Unsichtbare Plasmaradien und ausgefilterte Mikrodetails überspringen |
| Cyber Terrain | 4,388 | 2,978 | Strahlen oberhalb der maximalen Höhe und am Sichtende beenden |
| Living Circuit Board | 0,778 | 0,960 | Keine Pulsberechnung ausserhalb von Leiterbahnen |
| Liquid Fluid | 1,713 | 1,422 | Inaktive und praktisch wirkungslose Impulse überspringen, Jacobi-Pässe beibehalten |
| Realistic Earth | 2,229 | 1,509 | Stern- und Wolkenproben bedarfsabhängig, Karten teilen |
| Sakura Train | 1,935 | 1,858 | Vor der Rotation Blüten aussortieren, Zugbereich und Bildatlas wiederverwenden |
| Cyber Terrain Ultra | 4,196 | 6,696 | Gleiche Auflösungsgrenze |
| Sakura Train mit Regen | 2,944 | 3,154 | Zusätzlicher Brechungspass bleibt aktiv |

### Prüfung

126 automatisierte Tests bestanden. Separater Windows-Test mit zwei echten aneinanderliegenden Fenstern und Freilegen, geteilter Erdtextur und Weiterbetrieb nach Entfernen des ersten Kontexts. Test-Shell mit drei Anzeigen, Ausschluss einer Anzeige, Panorama, Deaktivierung, Besitzerabsturz und Hostwechsel bestanden. Alle acht Szenen mit und ohne Regen in fünf Formaten von Hochformat bis 4K bestanden. Drei AppBar-Prüfungen der Oberfläche waren ohne echten Explorer blockiert. Echte Spiele, lange Standby- und Lastwechsel, GPU-Wechsel, automatische Leerlaufumschaltung, Leistung in Watt und Argus-Messung am normalen Desktop bleiben offen.

Zur Wiederholung im Projektordner die Test-EXE mit ` .\edition\build.ps1 -TestMain RainBench -TestFile edition/RainBench.cs` bauen. `python edition/windows-smoke.py` mit jeweils einer Optionengruppe ausführen. `--monitors` verwendet drei angeschlossene Bildschirme und die aktuellen lokalen Stile, `--idle-test` fixiert 15 FPS, `--measure --all-scenes` prüft die einzelnen Szenen, `--rain` die Test-Shell und `--gallery 98` die Formate. Für Vergleiche die lokale Belegung gleich lassen und die alte Test-EXE mit `--rain-binary` auswählen.

## 1.9.5

Clouds 2, 3440 × 1440, Ausgewogen, Intel Arc Pro, je ein Messlauf vor und nach der Änderung. 30 FPS in beiden Läufen. GPU-Zeit 1,949 → 4,841 ms/Bild, privater Speicher 72,8 → 76,0 MiB. Sichtkontrolle mit --gallery 1 und --gallery 21. Alle acht Szenen mit und ohne Regen in fünf Formaten bis 4K bestanden.

## 1.9.4

119 Programmtests und 157 UI-Prüfungen bestanden. Drei simulierte Anzeigenmeldungen führten zu einer Aktualisierung nach 1094 ms ohne Austausch des Docks. Wallpaper-Test auf separatem Desktop mit 3 → 2 → 3 Flächen, Explorer-Ersatz und Prozessabbruch bestanden. Anmeldetest bestanden. Drei AppBar-Reservierungen ohne echten Explorer blockiert. Manuell prüfen durch Zuklappen, Aufwachen mit externen Anzeigen und tatsächliches Abziehen eines Monitors. Im Log die Zeilen mit Display settled mit den sichtbaren Wechseln vergleichen.

## 1.9.3

Liquid Fluid, Intel Arc Pro, Stufe 1, ein Durchlauf pro Version. 1.9.2 → 1.9.3 bei jeweils 30 FPS. GPU 1,742 → 2,151 ms/Bild, CPU 28,6 → 33,9 ms/s, privater Speicher 93,2 → 98,5 MiB. Testbilder mit dunklem, weissem und zur Tinte identischem Hintergrund über --gallery 5, 25 und 35.

## 1.9.2

111 Programmtests und 155 Prüfungen im UI-Lauf bestanden. Das Energiemenü wurde auf drei Anzeigen geöffnet und geschlossen, die Update-Zustände simuliert. Keine Energieaktion wurde ausgeführt. Im separaten Test war der globale Start-Hotkey belegt, drei Explorer-Reservierungen waren blockiert. Der Test der Animationszeit simuliert eine Stunde und prüft Positionskontinuität beim Wechsel der Geschwindigkeit. GPU-Test aller acht Szenen mit und ohne Regen in fünf Formaten bestanden. Keine Garantie für ruckelfreie tatsächliche Monitorwechsel.

## 1.9.1

111 Programmtests und 141 Prüfungen im UI-Test bestanden. Getestet wurden unter anderem Richtungswechsel, Live-Zahl, Speichern nach Loslassen und die Drehlogik der Erde mit simulierten Eingaben. Drei Prüfungen zur Platzreservierung durch Explorer blieben auf dem separaten Desktop blockiert. Alle acht Szenen mit und ohne Regen liefen im GPU-Test in fünf Formaten von Hochformat bis 4K. Die Sakura-Nachtansicht wurde separat gerendert. Das Zusammenspiel der Maus mit der echten Explorer-Auswahl auf dem Desktop bleibt manuell zu prüfen.

## Frühere Testläufe

Die Windows-Tests liefen auf Build 26300.10251 in einer angemeldeten Sitzung. Der Testtreiber erzeugte einen **privaten Win32-Desktop** und liess den Eingabedesktop des Benutzers aktiv. Die Monitore gehörten zur tatsächlichen Displaytopologie der Sitzung. Die Explorer-Fenster für den Wiederherstellungstest waren eine gesonderte Testnachbildung.

## Studio 1.9.0 · 13. Dezember 2026

### Vergleich mit 1.8.4

Messung im privaten Windows-Testdesktop mit aktiviertem Dock und angeforderter oberer Leiste. Keine erfolgte Explorer-AppBar-Reservierung. Die Messung umfasst beim Start die Zeit vom Erzeugen des Prozesses bis zur Sichtbarkeit des ersten Docks. Der Anmeldevorgang vor dem Prozessstart ist ausgeschlossen. Der ältere Programmstand und die ältere RainBench wurden vor den Anpassungen gesichert. Die Tabellen zeigen Einzelreihen. Beschleunigungen auf anderen Geräten lassen sich daraus nicht ableiten.

| Messgrösse | 1.8.4 | 1.9.0 |
|---|---:|---:|
| Start, Median aus sieben Durchläufen | 250 ms | 235 ms |
| Erster Start dieser Reihe | 641 ms | 594 ms |
| Prozess-CPU-Zeit über 25 s Leerlauf | 296,9 ms | 250,0 ms |
| Physisch zugeordneter Speicher am Ende (Working Set) | 76,33 MiB | 72,60 MiB |
| Privater Speicher am Ende (Private Bytes) | 44,35 MiB | 41,01 MiB |
| Handles / GDI / USER am Ende | 624 / 132 / 99 | 631 / 133 / 100 |
| Liquid Glass, 3440 × 48, Median pro Aktualisierung | 3,890 ms | 3,642 ms |
| Speicher der Abbildung für diese Glasfläche | 1 197 120 Byte | 701 760 Byte |

Die CPU-Angaben entsprechen 1,19 und 1,00 Prozent **eines** logischen Kerns im Mittel. Der vollständige CPU-Anteil am Rechner ist kleiner. Die Leerlaufmessung begann nach vier Sekunden Wartezeit. Ein Zwischenstand lag vor der Optimierung der Glasflächen bei 390,6 ms CPU und 44,8 MiB privaten Bytes. Die kurzen Läufe schwanken, die Anzahl der Handles sank nicht. Der zweite Test vergleicht fünf Blöcke zu je 200 wechselnden synthetischen Hintergründen. Er erfasst Skalierung, Unschärfe und Brechung ohne Bildschirmaufnahme. Das PNG am Ende hatte in beiden Versionen denselben SHA-256-Hash. Die Indexkarten wurden um 41,4 Prozent kleiner, die Zeit in diesem Test um 6,4 Prozent kürzer.

### GPU und Wallpaper

Je Szene sechs Sekunden nach zwölf Aufwärmbildern, 3440 × 1440, Intel Arc Pro Graphics. 30 FPS, ausgewogen, keine Audioreaktion. GPU-Timer vom Renderbeginn bis vor SwapBuffers. CPU-Zeit des Testprozesses in Millisekunden pro Sekunde. Die Intervalle beziehen sich auf die Bildstarts. Die Präsentation am physischen Monitor kann abweichen. Ein Messlauf umfasst jeweils genau eine Szene und einen eigenen Testprozess.

| Szene | FPS | GPU ms/Bild | CPU ms/s | Privat MiB | 95. Perzentil Bildabstand ms |
|---|---:|---:|---:|---:|---:|
| Matrix Rain | 30,00 | 0,304 | 23,4 | 73,0 | 33,59 |
| Clouds 2 | 30,00 | 5,220 | 18,2 | 71,6 | 33,70 |
| Black Hole | 30,00 | 1,992 | 13,0 | 105,6 | 33,61 |
| Cyber Terrain | 30,00 | 2,991 | 20,8 | 72,7 | 33,75 |
| Living Circuit Board | 30,00 | 0,787 | 23,4 | 84,0 | 33,70 |
| Liquid Fluid | 30,00 | 1,027 | 15,6 | 93,1 | 33,72 |
| Realistic Earth | 30,00 | 0,975 | 23,4 | 124,8 | 33,71 |
| Sakura Train | 30,00 | 3,411 | 28,6 | 86,5 | 33,55 |
| Sakura Train mit Regen | 30,00 | 5,898 | 20,8 | 86,7 | 33,66 |

1.8.4 lieferte bei 30 FPS für Matrix 1,054 ms GPU und 72,5 MiB, für Clouds 2 2,825 ms und 70,1 MiB und für Black Hole 2,039 ms und 107,6 MiB. Bei Clouds zeigten zwei zusätzliche abwechselnde Vergleiche 5,781 → 2,637 und 2,931 → 3,737 ms. Der Median aller drei Messungen stieg von 2,931 auf 3,737 ms. Keine belastbare Verbesserung bei Clouds. Auch Matrix und Black Hole haben schwankende CPU-Zeiten. Black Hole erreichte bei 60 FPS 2,412 ms GPU pro Bild, damit rund 145 ms GPU-Zeit je Sekunde statt rund 60 ms bei 30 FPS. Die gespeicherten FPS wurden nicht geändert.

Cyber Terrain Eco erreichte 14,97 von 15 FPS, Living Circuit Board Ultra 60,00 von 60 und Eco 120,00 von 120. Beim synthetischen Wechsel von acht Szenen nacheinander bei 1920 × 1080 brauchten die fünf Durchgänge 181, 166, 159, 176 und 167 ms inklusive GPU-Synchronisation. Das ist ein bereits aufgewärmter Prozess. Im wiederholten Wechseltest erreichten die privaten Bytes im ersten Entwicklungsstand 502 MiB. Nach dem zeilenweisen Hochladen der Erde und weiteren Optimierungen stabilisierten sich zwei Folgeläufe bei 439 bzw. 442 MiB. Die Handles schwankten zwischen 535 und 537. **Dieser Spitzenwert beim Szenenwechsel bleibt hoch.** Ein dauerhaftes Leck ist mit wenigen Durchgängen weder nachgewiesen noch ausgeschlossen.

Messdaten stehen in [Studio-190.txt](messdaten/Studio-190.txt). Für den Nachtest die Testprogramme über edition/build.ps1 mit TestMain und TestFile erstellen. windows-smoke.py unterstützt --rain, --gallery 98, --measure, --measure --scene 1, --login-check, --ui-only, --observe 25 und --startup-samples 7. Die Messungen entstanden vor der abschliessenden Bereinigung von Compilerwarnungen und der Prüfung des Explorer-Fensters pro Frame. Die GPU-Messung ruft den Renderer direkt auf.

### Ergebnisse und Fehlerprotokoll

- 111 automatisierte Programmprüfungen. Die UI-Prüfungen bestanden in drei Läufen je 135 Mal. Drei weitere Prüfungen pro Lauf blieben wegen fehlender Explorer-AppBar im privaten Desktop blockiert. Die parallele normale Instanz belegte das globale Start-Tastenkürzel. Das Öffnen von Glass Start über das Dock wurde geprüft.
- Beide simulierten Shell-Varianten mit drei Bildschirmen, Ausschliessen eines Monitors, Panorama, Ausschalten sowie Absturz des Besitzers bestanden. Verstecken und Wiederherstellen der Testtaskleisten nach Programmende und hartem Abbruch wurden geprüft. Beim letzten simulierten Login erschienen Dock und Wallpaper nach 203 und 421 ms.
- Die ersten GPU-Tests fanden zwei ungültige Shader-Bezeichner (noise2 und active). Beide wurden ersetzt. Weitere Korrekturen betrafen die Geländekanten, wiederholte Chips, zu helle und danach zu dunkle Flüssigkeit, den Erdglanz, zu regelmässige Sterne, eine helle Wolkenlinie, den Abstand zwischen Zug und Gleis sowie zu grelle Tropfen.
- Eine falsche Reihenfolge bei der WinForms-Initialisierung verhinderte den Wallpaperstart. Nach Korrektur erkannte eine weitere Logprüfung einen Zugriff auf eine zerstörte Zeichenfläche beim Explorer-Wechsel. Der Renderer prüft die Zugehörigkeit der Fenster und baut entfernte Flächen neu auf. Zwei Wiederholungen mit zusätzlicher Protokollprüfung bestanden.
- Die CPU-Messung hing zuvor von der Sichtbarkeit anderer Komponenten ab. Aktive Leisten teilen sich jetzt eine Messung etwa einmal pro Sekunde. Werte unter 40 Prozent sind grün, ab 40 gelb, ab 70 orange und ab 90 rot. Der Systemmonitor erfasst die Laufwerke nur bei Bedarf. Ein weiterlaufender Timer und ein unfreigegebenes Cover des Musik-Widgets, eine doppelte Freigabe des Tray-Menüs und überflüssige temporäre Arrays wurden korrigiert.
- Bei der ersten visuellen Prüfung übermalte eine Auswahl im Bildschirmabbild die Sprachbeschriftung. Nach der Korrektur war sie wieder sichtbar. Fehler im Testaufbau wurden ebenfalls behoben. Der Glastest benötigte zwei deckende Eingangsbilder. Ein lokaler Variablenname im Test kollidierte mit einer bestehenden Bezeichnung. Die vierte gewünschte Textur für Glanz war unter der geprüften URL nicht verfügbar. Studio nutzt die Farbwerte der Erdkarte. 19 Compilerwarnungen aus verdeckten Basisklassenmitgliedern, totem Code, einem nicht verwendeten Feld, der Vertex-Tiefe und einer Strukturreferenz wurden bereinigt.
- Visuelle Einzelbilder wurden in 856 × 360 und 856 × 480 erzeugt. Die Pixel- und Fehlerprüfung aller acht Szenen mit Regen an und aus bestand zusätzlich bei 1080 × 1920, 1920 × 1080, 2560 × 1440, 3440 × 1440 und 3840 × 2160. Das sind Renderflächen. Der Test prüft keine fünf realen Panels.
- Am realen System offen sind ein langer Speichertest, Gerätewechsel und Audio mit Musik, echte Windows-Sperre, Monitorabschaltung, Standby, An- und Abstecken, tatsächliche FPS im Spielebetrieb, Vergleich der CPU-Anzeige mit dem Task-Manager unter Last und echte AppBar-Reservierung. GPU-Prozentwerte, separater Videospeicher, Energie in Watt, Leerlauf bei Spielpause sowie der Speicher eines dauerhaft geöffneten Einstellungsfensters wurden nicht isoliert gemessen. Siehe auch [Einschränkungen](EINSCHRAENKUNGEN.md).

Die portable ZIP bestand die Anmelde- und Wiederherstellungstests separat (203 ms bis zum Dock, 391 ms bis zum Wallpaper). Die Dateitabelle der MSI wurde ohne Installation gelesen. Eine Installation und Deinstallation im aktiven Benutzerkonto wurde wegen der dort laufenden Version ausgelassen.

## Studio 1.8.4

Der private Testdesktop prüft die Platzierung einer neu gestarteten, einer laufenden und einer minimierten Test-App über das Dock. Ein Dateitreffer öffnet eine temporäre .lnk-Verknüpfung zur Test-App. Separate Tests prüfen Titel mit und ohne Dateiendung und die Abgrenzung ähnlich benannter Dokumente.

Windows lieferte auf dem Testgerät App-Zuordnungen für TXT, PDF, DOCX und PNG. Echte Dokumente wurden dabei nicht geöffnet. Bei mehreren Tabs verschiebt sich das zugehörige Fenster als Ganzes, wenn die App und der Dokumenttitel erkennbar sind. Erhöhte Rechte, exklusive Vollbildfenster oder ein abweichender Fenstertitel können die Platzierung verhindern.

## Studio 1.8.3

82 automatisierte Prüfungen und 120 erfolgreiche UI-Prüfungen. Eine separate Test-App startete auf dem privaten Desktop absichtlich am Hauptbildschirm. Glass Start verschob sie auf die angeforderte externe Anzeige. Beim Rücktransfer blieb das Fenster maximiert und beim Wiederherstellen auf der Zielanzeige. Die Tests berücksichtigen negative Koordinaten und übergrosse Fenster. Der Anmeldetest mit nachgebildetem Explorer war erfolgreich. Die drei AppBar-Reservierungen bleiben auf dem privaten Desktop nicht prüfbar.

Die Monitorvorgabe erfolgt mit ShellExecuteEx und SEE_MASK_HMONITOR. Eine höchstens 6,5 Sekunden aktive Prüfung ordnet das neue Fenster über Prozess oder aktivierte App zu. Bereits vorhandene Fenster kommen nur bei passender Aktivierung kurz nach dem Start infrage. Die Tests decken keine konkreten Drittanbieter-Apps mit eigenen Startern, erhöhten Rechten oder dauerhafter Positionssteuerung ab.

## Studio 1.8.2

80 automatisierte Prüfungen bestanden. Lokale Suchprobe mit installierten Apps und Dateitreffern ergab Windows PowerShell für „power“, Word für „word“ und Visual Studio Code für „code“. Der Dateifilter enthielt in allen drei Fällen nur Dateisystemtreffer. Das Startmenü öffnete sich auf dem isolierten Testdesktop auf drei Anzeigen.

## Studio 1.8.1

Beim Öffnen der echten Windows-Ausschnittauswahl mit drei Monitoren ersetzte Explorer die leere Region von 1.8.0 zeitweise. In 1.8.1 blieb der Alpha-Wert in allen 585 Fensterabfragen bei null, davon 129 mit gesetzter Windows-Sichtbarkeit. Beim regulären Beenden wurden alle drei Taskleisten sichtbar und hatten keine erzwungene Transparenz mehr. Nach Neustart von Studio waren alle drei wieder verborgen. Das sind Stichproben der Fensterattribute, keine Aufzeichnung einzelner Bildschirmframes. Es wurde kein Ausschnitt gespeichert.

76 automatisierte Prüfungen und 114 UI-Prüfungen bestanden. Die simulierten Einblendungen prüften zusätzlich den Alpha-Wert und das Entfernen der Transparenz.

## Studio 1.8.0

- 76 automatisierte Prüfungen. Startmenü über die Dock-Aktion auf drei Anzeigen geöffnet, „GlassDesk Studio“ ausgewählt und das Schliessen bei ausstehender Suche geprüft. Test der Einstellungen und Rückkehr zum bestehenden Fenster auf isoliertem Desktop.
- Lokale Stichprobe mit 185 App-Einträgen und 107 Dateitreffern für „GlassDesk“ (vor Zusammenführung). Suchzeiten sind von Index und Datenträger abhängig.
- Maskierung in nachgestellten Einblendungen, Wiederherstellung der Sichtbarkeit nach Prozessabbruch und normalem Beenden sowie erneute Explorer-Erkennung geprüft. Der private Desktop unterstützt keine echte AppBar-Reservierung. Manuell mit Druck und Win+Umschalt+S auf jedem Monitor testen, auch nach Explorer-Neustart. Komplexe Fensterregionen und von Explorer neu gesetzte Regionen können abweichen.

## Studio 1.7.3

- 72 automatisierte Prüfungen und 105 erfolgreiche UI-Prüfungen. Die Mausradtests senden WM_MOUSEWHEEL an Zahlenfeld, inneren Editor, Schieberegler und Auswahlfeld. Die Werte bleiben unverändert und die Wallpaper-Seite scrollt beim Regler.
- GPU-Test auf Intel Arc Pro Graphics. Die helle Sonnenscheibe war in 768 × 480, 768 × 432, 768 × 324 und 240 × 432 in allen vier Richtungen von Himmel umgeben. Der Test des Wolkenfelds ergab 0,335 für das hochfrequente Residuum bei einem Grenzwert von 1,0 und keine abweichenden Pixel an der geprüften Teilansicht. 24 Bilder bei 3440 × 1440 dauerten in einem Testlauf 88 ms, im Sparmodus 24 ms. Keine Aussage zur Leistungsaufnahme.
- Drei simulierte Einblendungen aller Test-Taskleisten bei blockierter Studio-Oberfläche. Nach jeweils 120 ms waren alle wieder verborgen. Wiederherstellung nach normalem und erzwungenem Ende bestanden. Das ist keine Garantie gegen einzelne sichtbare Frames. Manuell mit Win+Umschalt+S und Druck auf den angeschlossenen Monitoren prüfen.

## Studio 1.7.2

Der isolierte Windows-Test startet Studio mit `--startup` und der Windows-Startvorgabe `SW_HIDE`. Eine zweite Instanz sendet `--settings`. Bei 1.7.1 blieb das Einstellungsfenster auch nach sechs Sekunden unsichtbar. Bei 1.7.2 meldet Windows das Fenster der ersten Instanz als sichtbar. Der stille Start selbst öffnet weiterhin kein Einstellungsfenster.

## Studio 1.7.1

- 69 automatisierte Prüfungen und 102 erfolgreiche UI-Prüfungen auf einem isolierten Desktop. Ein verborgenes Fenster ausserhalb der Anzeigen und ein minimiertes Studio wurden wieder angezeigt. Der erneute EXE-Aufruf erreichte die laufende Instanz.
- Anmeldetest mit nachgebildetem Explorer inklusive Neustart der Shell, Taskleisten-Rückgabe bei normalem und erzwungenem Ende bestanden.
- Lokale Stichprobe mit acht angehefteten Anwendungen und einer laufenden Windows-App. Vorher fehlte ein Symbol, danach konnte Studio alle neun laden. Keine Aussage über ungeöffnete Apps.
- Die Abfrage des undokumentierten Windows-Startdienstes und der Monitorobjekte gelang auf drei Anzeigen. Technische Referenz für die COM-Schnittstellen ist [TwinUIPatches.cpp](https://github.com/valinet/ExplorerPatcher/blob/master/ExplorerPatcher/TwinUIPatches.cpp). Die tatsächliche Menüposition nach Klick auf jedem Dock bleibt manuell zu prüfen.
- Der private Desktop bietet keine Explorer-AppBar-Registrierung. Alle drei Leisten blieben dort wie vorgesehen ausgeblendet. Nach echter Windows-Anmeldung die obere Leiste auf jeder aktivierten Anzeige und die freien Fenstertasten prüfen, auch nach verzögertem Monitoranschluss.

## Studio 1.7.0

67 automatisierte Tests bestanden. RainBench verglich zwei Animationszeitpunkte, Panorama-Ausschnitte und die sechs Matrix-Presets. Wolken-Restkörnung im unteren Testbereich (RMS des Grünkanals gegenüber vier Nachbarn) 0,296 statt 2,817 in 1.6.1. Der Black-Hole-Bildausschnitt wurde auf einer 3440 × 1440-Fläche geprüft.

Mit edition/windows-smoke.py --measure nach dem Bau von RainBench, je sechs Sekunden in einem eigenen Prozess mit einer Testfläche bei 3440 × 1440, 12 Aufwärmbilder. q1 ausgewogen, q2 hoch. CPU-Zeit des Testprozesses und private Bytes einschliesslich Testfenster. OpenGL-Zeitmessung vor SwapBuffers, verzögert ausgelesen. Keine Messung des Stromverbrauchs oder der GPU-Prozentauslastung. Kurze Stichprobe mit schwankenden CPU-Zeiten. Schwarzes Loch bei q1 nun nativ, daher mehr Speicher als bei der früheren reduzierten Auflösung.

```text
Matrix Rain q1 30fps: actual=30.00 CPU_ms/s=28.6 private_MiB=66.0 GPU_ms/frame=0.623 p95_interval_ms=33.59 p05=32.97 Intel(R) Arc(TM) Pro Graphics
Clouds 2 q1 30fps: actual=30.00 CPU_ms/s=2.6 private_MiB=70.0 GPU_ms/frame=4.815 p95_interval_ms=33.63 p05=32.93 Intel(R) Arc(TM) Pro Graphics
Black Hole q1 30fps: actual=30.00 CPU_ms/s=13.0 private_MiB=106.9 GPU_ms/frame=1.871 p95_interval_ms=33.62 p05=32.95 Intel(R) Arc(TM) Pro Graphics
Black Hole q1 45fps: actual=45.00 CPU_ms/s=18.2 private_MiB=106.7 GPU_ms/frame=2.205 p95_interval_ms=22.60 p05=21.93 Intel(R) Arc(TM) Pro Graphics
Black Hole q1 60fps: actual=60.00 CPU_ms/s=31.2 private_MiB=107.2 GPU_ms/frame=2.086 p95_interval_ms=17.05 p05=16.44 Intel(R) Arc(TM) Pro Graphics
Clouds 2 q2 30fps: actual=30.00 CPU_ms/s=18.2 private_MiB=73.5 GPU_ms/frame=11.704 p95_interval_ms=33.63 p05=32.94 Intel(R) Arc(TM) Pro Graphics
Black Hole q2 30fps: actual=30.00 CPU_ms/s=15.6 private_MiB=107.2 GPU_ms/frame=2.644 p95_interval_ms=33.64 p05=33.00 Intel(R) Arc(TM) Pro Graphics
```

## Studio 1.6.1

67 Tests bestanden. Der Assistent speicherte Start und die ausgewählten Windows-Verknüpfungen. Bei leerer Auswahl blieb Start erhalten. Die Migration bewahrte vorhandene Positionen und benutzerdefinierte Icons. Ein manuell entfernter Startknopf blieb nach erneutem Laden entfernt. Auf drei Anzeigen wurde jeweils an allen vier Kanten genau ein Startknopf erkannt. Anmeldung, Deaktivieren, leeres Dock nach bewusstem Entfernen, Prozessabbruch und Taskleistenwiederherstellung bestanden im isolierten Test. Das Öffnen des echten Windows-Startmenüs und die native AppBar-Reservierung bleiben manuelle Tests.

## Studio 1.6.0

65 Tests bestanden. Gespeicherte Monitorprofile mit Matrix, Clouds 2 und Black Hole wurden unabhängig zurückgelesen. Die UI-Prüfung wählte beide neuen Typen und prüfte die gespeicherte Auswahl. Mit drei Anzeigen und nachgebildeter Shell liefen alle drei Typen gleichzeitig. Die Prüfung umfasste Abschaltung einzelner Anzeigen, Panorama und die Bereinigung nach Prozessende. Die native Explorer-AppBar bleibt ein manueller Test. Black Hole lieferte nach dem Aufbau der Lichtkarte 24 Bilder in 17 ms, im Sparmodus 12 ms (Intel Arc Pro, 3440 × 1440, interne Auflösung reduziert, kein FPS-Limit). Im unskalierten Teilbildtest gab es null abweichende Pixel. Der erste Aufbau und dauerhaftes GPU-Verhalten sind darin nicht enthalten.

## Studio 1.5.0

63 Tests bestanden. Die UI-Prüfung wählte Clouds 2 auf einer Anzeige und kontrollierte das Speichern. Matrix-Profile der Vorgängerversion wurden eingelesen. Auf dem privaten Windows-Desktop mit drei Monitoren liefen die Shell-Nachbildungen, Ausschluss, Panorama, Abschalten und Bereinigung nach Prozessende. Native AppBar-Reservierung bleibt dort unprüfbar. RainBench auf Intel Arc Pro, 3440 × 1440, 24 Bilder nach Aufwärmen ohne FPS-Begrenzung, 67 ms ausgewogen und 16 ms sparsam. Der 768 × 324-Pixeltest erkannte Bewegung und verglich den rechten Teilausschnitt ohne Abweichung. Das ist keine Langzeitmessung oder Messung der GPU-Auslastung.

## Studio 1.4.1

61 automatisierte Prüfungen bestanden. Der private Windows-Testdesktop zeigte nach erzwungenem Prozessende ohne Rückfrage wieder das Dock. Der Diagnosebericht blieb verfügbar. Der manuelle Start mit `--safe`, das Aufräumen der Sitzungsdatei, das Wiederherstellen der Taskleisten und der Shell-Wechsel bestanden. GlassWallpaper lief auf drei Anzeigen unter beiden nachgestellten Explorer-Varianten. Der Test umfasste Ausschluss und Wiederaufnahme von Anzeigen sowie die Bereinigung nach Prozessabbruch. Die AppBar-Reservierung durch echten Explorer lässt sich auf diesem Desktop weiterhin nicht testen.

Drei Teststarts ab Prozessaufruf ergaben für das Dock 406, 172 und 157 ms und für das Wallpaper-Fenster 593, 344 und 344 ms. Das ist keine Messung vom Anmeldebildschirm bis zum ersten Bild. Bei der vorherigen Version vergingen auf dem Zielgerät rund 35 Sekunden zwischen Explorer- und Studio-Prozessstart. Der Wallpaper-Prozess folgte etwa eine Sekunde nach Studio. Der konkrete Anteil einzelner Windows-Dienste an der Wartezeit ist unbekannt.

Die Anmeldeaufgabe wurde doppelt abgeglichen und unter Windows zurückgelesen. Sie ist aktiv, benutzerspezifisch, interaktiv, ohne eingestellte Verzögerung, mit eingeschränkten Rechten und auf Akku verfügbar. Es blieb kein paralleler Run-Eintrag zurück. Die tatsächliche Dauer beim nächsten Windows-Login ist noch zu messen. Dazu Prozessstart, Dock-Status und erstes Wallpaper-Bild im studio.log mit dem Explorer-Start vergleichen.

## Studio 1.4.0

60 automatisierte Prüfungen bestanden. Windows-Smokes liefen auf einem privaten Desktop mit einer physischen Anzeige. Die UI-Prüfung nutzte zusätzlich zwei synthetische Monitorprofile. Sie prüfte unter anderem Icon-Grösse, Rückgängig und Wallpaper-FPS. Ersteinrichtung, Wiederöffnen, Notfall-Wiederherstellung, Auto-Hide ohne Maustreffer, zweite Instanz und Fenster-Vorschau bestanden. Bei leerem oder abgeschaltetem Dock blieb die Test-Taskleiste sichtbar. Nach neu angelegten Explorer-Testfenstern und nach hartem Prozessende funktionierte die Wiederherstellung. Die native AppBar-Reservierung war ohne echten Explorer blockiert.

### Vergleich gleicher Testprofile

Drei Starts je EXE mit windows-smoke.py --login-check --startup-samples 3 --comparison-exe PFAD. Zeit vom Prozessstart bis zum sichtbaren Dock bzw. zur erkannten Wallpaper-Fensterfläche. Das misst weder einen kompletten Bootvorgang noch das erste bewegte Bild.

| Version | Dock in ms | Wallpaper in ms | Median Wallpaper |
|---|---|---|---|
| 1.3.0 | 359 / 172 / 172 | 6531 / 6344 / 6328 | 6344 ms |
| 1.4.0 | 375 / 187 / 187 | 578 / 375 / 344 | 375 ms |

Das Dock erschien im Median 15 ms später. Der feste Aufschub für GlassWallpaper entfällt. Je ein 30-s-Leerlauf mit --with-bar --observe 30 --comparison-exe PFAD, ohne Rain und Update-Abfrage, mit Dock und angeforderter oberer Leiste. Werte für den Hauptprozess am Ende der Messung.

| Version | CPU-Zeit | Working Set | Private Bytes | Handles | GDI / USER |
|---|---|---|---|---|---|
| 1.3.0 | 0,1406 s | 73584640 | 40775680 | 628 | 104 / 74 |
| 1.4.0 | 0,1094 s | 72896512 | 40136704 | 616 | 105 / 75 |

Ein kurzer Lauf erlaubt keine Aussage über dauerhafte Einsparungen. Ein Zwischenbuild hielt bei der ersten Zeichnung einen zusätzlichen monitorfüllenden Bitmap-Cache. Dieser Pfad wurde für Live-Glas entfernt. GitHub latest mit GZip (Release 1.3.0) lieferte 1980 Byte Antwortinhalt, mit unverändertem ETag HTTP 304 und 0 Byte. Header und Verbindungsaufbau sind nicht enthalten. UpdateProbe bestätigte die bedingte Abfrage und prüfte EXE und MSI ohne Installation.

RainBench auf einer logischen 3440 × 1440-Fläche mit Intel Arc Pro erreichte 90 Bilder in 3002 ms, im Sparmodus 36 in 3010 ms. CPU-Zeit 78,1 bzw. 31,3 ms. Keine GPU-Lastmessung. Beide simulierten Shell-Varianten, Deaktivierung, Ausschluss, Span und Bereinigung nach Absturz bestanden. Separater Rain-Prozess nach 15 s mit 64184320 privaten Bytes und 0,2656 s CPU-Zeit.

### Offen am anderen Windows-PC

1. Autostart in Studio und Windows aktivieren, ein Dock mit Pins und Wallpaper speichern, abmelden und neu starten. Nach der Anmeldung Windows-Taste, Desktop-Icons und Klicks auf beiden Monitoren prüfen.
2. Taskleiste ausblenden, mit unterschiedlicher Skalierung unten bis zur echten Bildschirmkante fahren. Obere Leiste mit maximiertem Fenster, Explorer-Neustart, Standby und Wiederanschluss testen.
3. Notaus Strg + Alt + X prüfen und bei Bedarf Funktionen erneut aktivieren. Der gemeldete vollständige Eingabeausfall konnte im Labor nicht reproduziert werden. Keine Installation oder Änderung am normalen Desktop vorgenommen.

## Studio 1.3.0

49 Kerntests bestanden, darunter Auswahl und leere Pin-Liste, Erkennung bestehender Profile, Ablehnung fremder URLs, Vorabversionen und veränderter Dateien sowie Wiederherstellung bei fehlgeschlagenem Austausch. Der private Testdesktop bestätigte mit leerem Profil das Speichern der Auswahl ohne Desktop-Apps oder Widgets, das erneute Öffnen ohne Assistent und den Austausch einer laufenden Test-EXE samt Sicherung. Die bisherigen Dock-, Taskleisten- und UI-Tests bestanden. Die drei Reservierungen der oberen Leiste benötigen weiterhin echten Explorer.

Der separate Netzwerktest prüfte die öffentlichen Downloads von EXE und MSI für 1.2.1 ohne sie auszuführen. Eine vollständige Installation über den Update-Manager mit einer neueren Version, die 24-Stunden-Benachrichtigung und die MSI-Aktualisierung einer bestehenden Installation wurden nicht durchgespielt.

Zusätzliche Tests nach dem Build der UiChecks unter Windows

```powershell
python edition/windows-smoke.py --welcome
.\edition\build.ps1 -TestMain UpdateProbe -TestFile edition/UpdateProbe.cs
.\build\UpdateProbe.exe
```

## Studio 1.2.1

38 Kerntests bestanden, darunter Tastensequenz und native Strukturgrösse, App-Kennung, Messenger-Protokolle und Ausschlüsse beim Beenden. Auf dem privaten Windows-Desktop bestanden die Wiederherstellung eines minimierten Testfensters über den Tray-Handler, die Prüfung der Menüeinträge mit und ohne Hintergrund-App und die bisherigen Taskleisten- und Docktests. Die drei AppBar-Reservierungen bleiben ohne Explorer blockiert.

Am echten Desktop noch prüfen, ob zweimaliges Klicken die Schnelleinstellungen öffnet und schliesst, auch nach Schliessen mit Escape. Bei versteckter Windows-Taskleiste WhatsApp und Teams jeweils minimiert und als Hintergrund-App aufrufen. Das erzwungene Beenden wurde nicht an Benutzerprogrammen getestet. EXE und MSI wurden neu gebaut. Das MSI wurde nicht installiert.

## Studio 1.2.0

EXE und MSI wurden kompiliert. 31 Kerntests bestanden. Der private Windows-Testlauf bestand einschliesslich der 14 Einstellungsseiten, Dock-Vorschauen, Überwachung der Taskleisten und Wiederherstellung beim Beenden, Umschalten und erzwungenen Abbruch. Drei Prüfungen der AppBar-Reservierung blieben mangels echtem Explorer blockiert. Der neue Installer wurde nicht installiert. [GlassWallpaper mit Messungen und manueller Abnahme](GLASSWALLPAPER.md).

## Ergänzung für Studio 1.1.0

31 Kernprüfungen bestanden. Der private Windows-Desktop prüfte zusätzlich den Schalter in der deutschen Übersicht, Schnellzugriffe, eingeklappte Monitoroptionen und die Suche über Kategorien hinweg. Die bisherigen Fensterprüfungen auf drei Ausgaben liefen erneut.

Ein privater Testprozess stellte eine primäre und zwei sekundäre Taskleisten mit denselben Fensterklassen bereit, davon eine anfangs verborgen. Studio blendete alle drei aus, unterdrückte erneute Aufforderungen zum Einblenden und erkannte neu erzeugte Fenster. Beim Ausschalten im Einstellungsfenster, beim normalen Prozessende und nach einem erzwungenen Prozessabbruch kehrte jede der drei Taskleisten zu ihrer ursprünglichen Sichtbarkeit zurück. Auf dem interaktiven Desktop bleiben Mausbewegungen und ein realer Explorer-Neustart separat zu prüfen.

### Windows-Autostart

Sieben aufeinanderfolgende Starts pro Fassung auf einem privaten Desktop mit derselben Konfiguration und aktivierten Desktop-Bereichen. Gemessen wurde vom Prozessstart zum ersten sichtbaren Dockfenster. Der Vergleichsbuild basiert auf 1.0.0 und enthält dieselbe IPC-Isolierung für den Testdesktop wie 1.1. Das Anmelden bei Windows und die Fertigstellung der nachgelagerten Desktop-Bereiche sind ausserhalb dieser Messung.

| Stand | Einzelmessungen in ms | Median |
|---|---|---:|
| 1.0.0 | 750, 531, 547, 516, 515, 516, 500 | 516 ms |
| 1.1.0 | 438, 235, 250, 219, 250, 234, 234 | 235 ms |

Beim Autostart baut Studio das Dock in einem Renderdurchlauf auf. Desktop-Bereiche, Dateiwächter und die lokale Sicherung folgen nach rund sechs Sekunden. Der Vergleich misst die Zeit bis zum sichtbaren Dock und erlaubt keine Aussage über die Dauer des Laptopstarts.

## Nachweise der Version 1.0.0

## Automatisierte Ergebnisse

| Prüfung | Ergebnis |
|---|---|
| Windows-Build | Release-EXE mit dem Windows-Framework-Compiler gebaut, MSI mit WiX 3.14. Übernommene Compilerwarnungen bestehen, insbesondere über verdeckte Member und unerreichbare Legacy-Pfade. |
| Kernprüfungen | 31 bestanden. Darunter atomare Speicherung, Ersatz aus Backup, abgeschnittene Dateien, Grössen- und Indexgrenzen, kompatible Monitorformate, Desktop-Schutz, Iconcache, Gruppierung, Verzögerungen und eingebettete Lizenztexte. |
| Platzierungsgeometrie | 144 Kombinationen aus Bildschirmrechteck, Kante, Ausrichtung und DPI mit 96, 120, 144 und 192 DPI. Einschlüsse im Arbeitsbereich geprüft, einschliesslich Hochformat und negativen Ursprüngen. |
| Native Monitorfenster | Windows meldete 1920 × 1200 bei 125 %, 2560 × 1440 bei 100 % und 3440 × 1440 bei 100 %. Jede der vier Kanten je Display lag innerhalb der Bildschirmgrenzen. Abwahl entfernte das Dock. |
| Auto-Hide | Reale HWNDs wurden auf allen drei Ausgaben ausgeblendet und beim Moduswechsel wieder sichtbar. Kurze Randberührung, Mindestverweildauer und benachbarte Monitorkanten zusätzlich als deterministische Tests. |
| Andere Anwendungsfenster | Ein separater Prozess erzeugte und schloss 40 kurzlebige Fenster. Für ein maximiertes und ein randloses Vollbildfenster wurden Zustandsunterscheidung, Monitorzuordnung, Gruppierung und Entfernen nach Prozessende geprüft. |
| Einstellungen und Darstellung | Alle 13 Kategorien geöffnet, Suche verwendet, Brechung geändert, Speicherung erneut eingelesen, Undo geprüft, acht Materialien als Bitmaps gerendert. Profilwechsel und Rückkehr zum gespeicherten Layout bestanden. |
| Obere Leiste | Unabhängiger Start bei abgeschaltetem Dock und Anlage je gewählter Ausgabe bestanden. Auf dem privaten Desktop fehlte Explorer für die Reservierung. In allen drei Fällen blieb das Fenster verborgen. Für Rückgaberechtecke gibt es drei zusätzliche Kernprüfungen für Monitorgrenzen, abgeschnittene Höhe und Versatz durch eine zweite Leiste. Positive AppBar-Reservierung am echten Explorer bleibt offen. |
| Einzelinstanz und Absturz | Zweiter Start öffnete die vorhandenen Einstellungen. Geordneter IPC-Exit entfernte den Marker. Nach hartem Prozessende startete die nächste Instanz im Wiederherstellungsdialog. |
| Unabhängiger Wächter | Der Wächter blendete die zuvor von Studio ausgeblendeten Test-Icons nach hartem Beenden wieder ein und räumte das Journal vor dem nächsten Programmstart auf. Eine zweite portable Kopie konnte einen ausstehenden Zustand derselben Sitzung wiederherstellen. Ein ungültiger Eintrag wurde zur Diagnose archiviert. |
| MSI | Benutzerspezifische Installation, EXE-Hashvergleich, Startmenüeintrag und Deinstallation über Windows Installer geprüft. Ein im ersten Durchlauf entdeckter Fehler beim Entfernen aus einem alternativen Installationspfad wurde behoben und erneut getestet. Zusätzlich wurde die tatsächlich installierte EXE auf einem privaten Desktop gestartet und mit der MSI-Deinstallation sauber beendet. Der Sitzungsmarker wurde entfernt. |

Die UI-Prüfung mit drei Displays ergab 62 bestandene Einzelprüfungen und drei ausgewiesene offene AppBar-Reservierungen. Die Rohdaten der UI-Prüfung und der Prozessmessungen stehen unter [Messdaten](messdaten/). Ein erfolgreicher Bitmap-Test belegt einen funktionierenden Renderpfad. Die optische Beurteilung auf animierten Hintergründen und bei Bewegung steht aus.

EXE und portable Kennung wurden aus dem Release-Archiv entnommen und auf dem privaten Desktop gestartet. Das Windows-Quellarchiv wurde getrennt entpackt und mit dem Framework-Compiler neu gebaut. Das Git-Bundle liess sich offline mit dem Zweig `studio` klonen. Die Prüfsummen sind im Downloadordner unter `SHA256SUMS.txt` enthalten.

## Rendering-Messung

`edition/Bench.cs` zeichnet pro Durchlauf 160 Updates mit einer 840 × 120 Pixel grossen Quelle und einer 800 × 80 Pixel grossen Glasfläche. Das erste Sample dient zum Aufwärmen. Zum Bauen der ursprünglichen Windows-Quellen wurde die fehlende Visual-Basic-Referenz ergänzt.

| Stand | Millisekunden je 160 Updates, vier Durchläufe | Median ohne Warmlauf | Gen-0-Sammlungen je Durchlauf |
|---|---|---:|---|
| Original `9d92b19` | 193, 187, 188, 185 | 187 ms | 15, 14, 14, 14 |
| Wiederverwendete Puffer `793ba60` | 183, 175, 170, 172 | 172 ms | 0, 0, 0, 0 |
| Studio mit abschliessendem Renderer | 169, 162, 164, 168 | 164 ms | 0, 0, 0, 0 |

Der gelesene Kontrollpixel hatte in allen Durchläufen den ARGB-Wert −16731581. Das ist eine Stichprobe zur Vergleichbarkeit. Die Messung isoliert den Renderkern und erfasst weder Desktopaufnahme noch Bildausgabe, Eingabelatenz oder GPU-Zeit.

## Prozessmessung mit drei Docks

Gleiche Konfiguration auf dem privaten Desktop, drei sichtbare Docks mit Live-Glas, obere Leiste und Fences aus. Nach vier Sekunden Einlaufzeit las der Test alle fünf Sekunden CPU-Zeit, Working Set, Private Bytes, Handlezahl, GDI- und USER-Objekte aus dem Hauptprozess. Die beiden 120-Sekunden-Läufe vergleichen den Studio-Stand vor und nach angepasster Hintergrundabtastung und der gemeinsam genutzten Fensterliste.

| Wert am Ende | Vorher | Nachher |
|---|---:|---:|
| Beobachtete Dauer | 120,000 s | 120,016 s |
| Kumulierte CPU-Zeit | 6,3125 s | 2,7344 s |
| Anteil der Zeit eines logischen Kerns | 5,26 % | 2,28 % |
| Working Set | 126,51 MiB | 128,35 MiB |
| Private Bytes | 95,48 MiB | 97,11 MiB |
| Handles / GDI / USER | 661 / 114 / 78 | 660 / 114 / 78 |

In diesem Vergleich sank die CPU-Zeit, während der belegte Speicher am Messende leicht höher lag. Es gab jeweils einen Lauf pro Konfiguration. Ein Einfluss anderer Prozesse und der Windows-Speicherverwaltung ist möglich. Das Original unterstützt in der geprüften Form keine drei gleich konfigurierten Dockfenster und dient deshalb nur im Rendering-Test als Vergleich. [Vorher](messdaten/leerlauf-vorher.csv) · [Nachher](messdaten/leerlauf-nachher.csv)

Ein zusätzlicher Lauf mit dem Studio-Programmstand `5bbf72c` dauerte 600,047 Sekunden. Der Hauptprozess benötigte 13,8594 CPU-Sekunden, entsprechend 2,31 % eines logischen Kerns. Am Ende standen 130,00 MiB Working Set, 98,25 MiB Private Bytes, 649 Kernelhandles, 114 GDI- und 77 USER-Objekte. Die Messreihe enthält 120 Samples. Während der Beobachtung liefen auch Build- und Prüfaufgaben auf dem Rechner. [Messreihe über zehn Minuten](messdaten/leerlauf-600s.csv)

## Manuelle Abnahme auf dem Arbeitsdesktop

Für die folgenden Prüfungen ein Studio-Profil exportieren und die ursprüngliche Taskleisten- und Icon-Sichtbarkeit festhalten.

| Situation | Ablauf | Bestanden, wenn … |
|---|---|---|
| Ultrawide und DPI | 3440 × 1440 und zweiten Monitor mit verschiedenen Skalierungen betreiben, vertauschen, eine Anzeige drehen. Alle vier Kanten und je einen lokalen Pin testen. | Jede Leiste, Glasfläche und Interaktionszone bleibt auf ihrer Ausgabe. Eigene Pins und Grössen erscheinen nach Neustart wieder. |
| Hotplug | Zweiten Monitor bei offenem Dock-Popup abziehen, später wieder anschliessen. Primärmonitor wechseln. | Entfernte Fenster verschwinden, das verbleibende Dock ist bedienbar und das gespeicherte Profil kehrt zurück. |
| Standby und Ruhezustand | Einmal in jeden Zustand wechseln. Während eines Schlafzyklus den externen Bildschirm trennen. | Nach Rückkehr stimmt die Dockanzahl. Explorer, Infobereich, Einstellungsfenster und Hotkeys reagieren. |
| Arbeitsbereich und FancyZones | Obere Leiste aktivieren. Explorer und VS Code maximieren und durch FancyZones auf beiden Anzeigen einrasten. Leistenhöhe ändern, Auto-Hide auslösen und Leiste deaktivieren. | Titelleistenknöpfe und übrige Zonen bleiben erreichbar. Beim Entfernen wird der Arbeitsbereich wieder freigegeben. |
| Schnelle Mausbewegungen | Verschiedene Verzögerungen einstellen, die Kante kurz streifen, stehen bleiben und über die Monitornaht fahren. An der früheren Dockposition in die Anwendung klicken. | Kurzes Streifen löst kein unerwünschtes Dock aus. Ein vollständig verstecktes Dock fängt keine Klicks ab. |
| Steam, Lively, hohe Bildrate | Spiel in exklusivem und randlosem Vollbild testen, dann Alt-Tab. Auf dem zweiten Monitor ein Video oder Lively laufen lassen. Glas und Leistungsmodus nacheinander vergleichen. | Lokale Sichtbarkeit stimmt, der zweite Monitor bleibt nutzbar, keine sichtbaren Geisterbilder. Framezeit und GPU-Last für beide Einstellungen aufzeichnen. |
| App-Verwaltung | Drei VS-Code- oder Explorer-Fenster zwischen den Ausgaben verschieben, minimieren, wiederherstellen und schliessen. Discord, Sigma und Visual Studio zusätzlich prüfen. | Gruppierung, Filter und Vorschau folgen den Fenstern. Geschlossene Fenster verschwinden. |
| Launcher und Tastenkürzel | Flow Launcher, PowerToys Run und Profilwechsel auf dem normalen Arbeitsdesktop testen. Überschneidende optionale Studio-Kürzel abschalten. | Nur die jeweils vorgesehene Funktion wird ausgelöst. |
| Desktop-Dateien | Testverknüpfungen anlegen, Prüfsummen erfassen, in Bereiche gruppieren, in Explorer herausziehen, Pins entfernen und Studio beenden. | Die ursprünglichen Verknüpfungen bleiben unter gleichem Namen und mit identischer Prüfsumme erhalten. |
| Echte Explorer-Wiederherstellung | In einem Testbenutzerkonto Icons sichtbar und bereits verborgen testen. Studio ändern lassen und nur den Studio-Hauptprozess beenden. Bei einem einzigen Ausgang auch die drei Taskleistenmodi prüfen. | Der Wächter stellt genau den übernommenen Ausgangszustand her. Echte Icons, Taskleiste und deren Autohide-Einstellung stimmen auch nach Deinstallation. |
| Dauerbetrieb | Acht Stunden mit realen Anwendungen, wiederholtem Profilwechsel, vielen Fensterwechseln und mindestens einem Schlafzyklus beobachten. | UI bleibt reaktionsfähig. Private Bytes, GDI- und USER-Objekte sowie Handles nach Abklingen der Last mit dem Ausgangswert vergleichen. |

Die [README](../README.md) enthält die reproduzierbaren Build- und Testbefehle. Die [Einschränkungen](EINSCHRAENKUNGEN.md) nennen die noch offenen Produkt- und Hardwaregrenzen.

