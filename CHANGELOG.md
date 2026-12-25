# Änderungen

## GlassDesk Studio 1.9.15

- Die Deinstallation funktioniert auch dann, wenn die Programmdatei fehlt oder blockiert ist. Bisher brach Windows mit der Meldung ab, dass ein erforderliches Programm nicht ausgeführt werden konnte (Fehler 1721).

## GlassDesk Studio 1.9.14

- Glass Start komplett neu gestaltet: Kopfbild aus dem eigenen Wallpaper mit Begrüßung und Uhr, leuchtendes Suchfeld, Kacheln in der Farbe der jeweiligen App, Schnellzugriff mit farbigen Symbolen und weiche Bewegungen.
- Sperren, Energie sparen, Neu starten und Herunterfahren sind große, farbige Knöpfe auf einer eigenen Seite im Menü.
- Die Farben kommen automatisch aus dem Wallpaper. In den Einstellungen stehen außerdem Sakura, Aurora, Ozean, Sonnenuntergang und Silber zur Wahl.

## GlassDesk Studio 1.9.13

- Schneller nach der Anmeldung: normale statt niedriger Startpriorität, Live-Wallpaper und Dock-Symbole laden parallel als Erstes. Bestehende Autostart-Aufgaben werden angepasst.
- Anmeldebild: Ein Standbild des Live-Wallpapers ersetzt das Windows-Hintergrundbild, damit beim Anmelden kein anderes Bild erscheint. Das bisherige Bild wird gesichert und beim Beenden, Abschalten oder Deinstallieren wiederhergestellt. Diashow und Spotlight bleiben unverändert.
- Deutlich weniger Prozessorlast im Leerlauf: Papierkorb, Hintergrund-Apps und Grafikwerte werden nur noch bei Bedarf abgefragt. Glas und Dock zeichnen schneller, bei pixelgleichem Ergebnis.
- Einstellungen mit neuer Farbgebung, farbigen Kategorien, weichen Schaltern und flüssiger Suche.
- Weniger belegter Arbeitsspeicher: Was nur beim Start oder für ein offenes Fenster gebraucht wurde, wird danach freigegeben.
- Speichern scheitert nicht mehr, wenn ein anderes Programm die Einstellungsdatei gerade liest. Ist sie länger gesperrt, läuft das Programm weiter.
- Das Live-Wallpaper startet von selbst neu, wenn sein Prozess endet, zum Beispiel nach einem Neustart des Grafiktreibers.
- Launcher und Suche finden auf deutschem Windows wieder alle Apps aus dem Startmenü.
- Rückgängig behält Notizen und Aufgaben, die seit der Änderung geschrieben wurden.
- Dock: Ausgeblendete Apps und gerade leere Fences bleiben beim Umsortieren angeheftet. Zuordnungen von Dateien auf abgezogenen Laufwerken bleiben erhalten.
- Behobene Abstürze: Mausrad über Widget-Popups, ersetzte Symbole in offenen Popups und in der Suche, schließende Fences, Dock-Export auf gesperrte Datenträger, Laufzeiten über 24 Tage.
- Panels bleiben nach einem Explorer-Neustart hinter anderen Fenstern. Strg+Alt+G blockiert nicht mehr.
- Dateien, die nicht in den Papierkorb passen, werden erst nach Rückfrage gelöscht.

## GlassDesk Studio 1.9.11

- Angeheftete Store-Apps bleiben nach App-Updates gültig, und fehlende Dock-Symbole werden wiederhergestellt.
- Weniger Grafiklast bei Sakura Train und Black Hole. Verdeckte Wallpaper werden stärker gedrosselt.
- Das Dock zeigt bei der Windows-Anmeldung zuerst die angehefteten Apps und erscheint dadurch früher.

## GlassDesk Studio 1.9.10

- Drei separate Landschaften für Sakura Train, überarbeiteter Himmel in der Mitte und Einzelauswahl neben dem Original.

## GlassDesk Studio 1.9.9

- Neues Panorama mit unverzerrter Projektion und kubischem Filter. Ausgewogen rendert im Sakura-Panorama bis zu fünf Millionen Pixel pro Monitor. Eco bleibt reduziert.

## GlassDesk Studio 1.9.8

- Sakura Train verwendet im Panorama ein durchgehendes Motiv mit gemeinsamem Massstab und festem Schienenverlauf.

## GlassDesk Studio 1.9.7

- Notch mit GPU-Wert aus Windows. Argus über Aktivität, Notch und Systemkachel, Windows-Taskmanager als Ersatz. Rechtsklick auf Aktivität zeigt die Prozessliste.
- Synchron und Panorama übernehmen die aktuelle Szene und teilen die Animationsuhr. Sakura Train fährt im erweiterten Panorama hin und zurück.

## GlassDesk Studio 1.9.6

- Individuelle FPS-Limits je Szene und Anzeige, auch bei Panorama. Optionale adaptive Bildrate und feinere automatische Auflösung.
- Verdeckte Arbeitsflächen pausieren auch bei mehreren Fenstern. Gemeinsame Texturen für Wolken, Terrain, Erde und Sakura bei kompatiblen OpenGL-Kontexten.
- Renderpfade aller acht Szenen überarbeitet. Messwerte und Grenzen im Testbericht.

## GlassDesk Studio 1.9.5

- Clouds 2 mit höherer interner Auflösung, feineren Volumenstrukturen und weniger Überstrahlung.

## GlassDesk Studio 1.9.4

- Vorübergehende Monitorverluste beim Aufwachen abfangen. Bestehende Wallpaper-Flächen bei unverändertem Explorer-Host neu positionieren und nur fehlende Flächen hinzufügen.

## GlassDesk Studio 1.9.3

- Liquid Fluid mit höherer Gitterauflösung, geglätteten Wirbeln und sichtbarer Tinte auf hellen oder gleichfarbigen Hintergründen.

## GlassDesk Studio 1.9.2

- Energieoptionen in Glass Start (Alt + P) und Hinweis auf lokal bekannte Windows-Updates.
- Geschwindigkeitsänderungen behalten die Animationsphase bei. Der Sakura-Zug beendet seine aktuelle Fahrt vor einem Wechsel des Fahrplans.

## GlassDesk Studio 1.9.1

- Wallpaper-Regler reagieren in beide Richtungen, aktualisieren die Zahl beim Ziehen und speichern beim Loslassen.
- Realistic Earth lässt sich mit aktivierter Mausinteraktion horizontal und vertikal drehen. Die Blickrichtung gilt für die aktuelle Sitzung der Szene.
- Sakura Train erhält einen Mond, Spiegelungen und eine neue Nachtbeleuchtung.

## GlassDesk Studio 1.9.0

- Fünf zusätzliche Live-Hintergründe mit Vorschau und eigenen Reglern. Rainy Window lässt sich über alle acht integrierten Szenen legen.
- Die obere Leiste liest die aktuelle CPU-Last auch bei ausgeblendeten Widgets. Grün, Gelb, Orange und Rot kennzeichnen die Last.
- Neue Schalter, Auswahlfelder mit Szenenbildern und gruppierte Einstellungen. Vorhandene Profile bleiben lesbar.
- Weniger Speicher für die Berechnung des Glaseffekts, bedarfsgesteuerte Messungen und Pausen bei gesperrter Sitzung. Die Testversion enthält weiterhin experimentelle Funktionen, siehe Testbericht.
- Five additional live wallpapers, optional rain, refreshed Studio controls and more responsive CPU readings.

## GlassDesk Studio 1.8.4

- Neue und bereits laufende Apps folgen dem unteren Dock. Ein lokales Fenster erhält bei mehreren Fenstern Vorrang. Vorschau und Dock-Gruppen verwenden dieselbe Monitorwahl.
- Dateitreffer aus Glass Start öffnen sich mit der Windows-Standardapp auf dem Bildschirm der Suche. Bei einem wiederverwendeten Fenster prüft Studio die App und den Dokumenttitel.

## GlassDesk Studio 1.8.3

- Glass Start verwendet den Bildschirm des Suchfensters für gestartete Apps und die Studio-Einstellungen. Bei erkennbaren Fenstern korrigiert Studio eine abweichende Startposition kurz nach dem Öffnen. Maximierte Fenster bleiben maximiert.

## GlassDesk Studio 1.8.2

- Glass Start zeigt unter „Alle“ passende Apps vor Dateien. „power“ bevorzugt PowerShell. Beim ersten Öffnen wartet die Dateiliste in dieser Ansicht auf die App-Liste.
- Windows + Alt + Leertaste ist das Standardkürzel für neue Profile und unter Startmenü auswählbar. Bereits gespeicherte Tastenkürzel bleiben bei einem normalen Update erhalten.

## GlassDesk Studio 1.8.1

- Zusätzlicher Schutz gegen kurz sichtbare Windows-Taskleisten beim Öffnen der Ausschnittauswahl. Studio setzt vorübergehend die Fenstertransparenz auf null und nimmt die eigene Änderung beim Beenden zurück. Bereits von anderen Anwendungen eingerichtete Transparenz bleibt unangetastet.

## GlassDesk Studio 1.8.0

- Glass Start mit HyperGlass-Optik, App- und Dateisuche, Dock-Favoriten, Direktzugriff und eigener Startmenü-Seite. Standardkürzel Strg + Alt + S.
- Windows-Taskleisten erhalten während der vollständigen Ausblendung zusätzlich eine leere Fensterregion, um ein Aufblitzen bei Bildschirmaufnahmen zu verhindern. Der Wiederherstellungsprozess entfernt die Maske nach einem Absturz. Komplexe Explorer-Regionen bleiben unangetastet.

## GlassDesk Studio 1.7.3

- Clouds 2 zeigt mehr Wolkenstruktur und eine vollständig eingerahmte Sonne. Die Vorschau übernimmt das Seitenverhältnis des gewählten Bildschirms oder des Panoramas.
- Synchronisierte 3D-Hintergründe verwenden pro Bildschirm den vollständigen Bildausschnitt.
- Bei vollständig ausgeblendeter Taskleiste reagiert Studio unabhängig vom Einstellungsfenster auf erneute Einblendungen und Positionsänderungen durch Explorer.
- Das Mausrad scrollt die Einstellungsseite über Zahlenfeldern, geschlossenen Auswahllisten und Reglern, ohne deren Werte zu ändern.

## GlassDesk Studio 1.7.2

- Die Einstellungen erscheinen auch nach einem versteckten Prozessstart. Beim Öffnen prüft Studio die tatsächliche Sichtbarkeit des Windows-Fensters.
- Die Startmenü-Verknüpfung des Installers ruft die Einstellungen ausdrücklich mit `--settings` auf.

## GlassDesk Studio 1.7.1

- Das Dock zeigt ein Zahnrad für die Windows-Einstellungen und sucht Symbole weiterer Windows-Apps über deren Paketkennung.
- Der Startknopf fordert das Startmenü auf dem Monitor des angeklickten Docks an. Bei fehlender Shell-Unterstützung greift der Windows-Standard.
- Die obere Leiste wird nach erfolgreicher Platzreservierung erneut eingeblendet. Beim Anmelden überprüft Studio die Platzierung und Sichtbarkeit auf jedem Bildschirm.
- Manuelles Öffnen der EXE ruft Studio auf und holt ein verborgenes oder minimiertes Einstellungsfenster zurück. Der Autostart bleibt im Hintergrund.

## GlassDesk Studio 1.7.0

- Clouds 2 verwendet ein kontinuierliches Wolkenfeld ohne zufällige Pixelversätze.
- Black Hole zeichnet in der Stufe Ausgewogen bis 5,2 Millionen Pixel direkt, einschliesslich 3440 × 1440. Sparsam reduziert die Auflösung.
- Präzisere Bildabstände und wiederverwendete Matrix-Farbwerte. Bestehende FPS-Limits bleiben erhalten.
- English · Smoother clouds, native ultrawide Black Hole rendering and improved frame pacing.

## GlassDesk Studio 1.6.1

- Der Windows-Startknopf ist bei der Einrichtung und beim Zurücksetzen des Docks enthalten. Bestehende gemeinsame und individuelle Pin-Listen erhalten ihn einmalig, falls er fehlt. Ein vorhandenes Startsymbol behält seine Position.
- English · Windows Start is included by default, even with no taskbar shortcuts. You can still remove it.

## GlassDesk Studio 1.6.0

- Black Hole ergänzt Clouds 2 und Matrix Rain. Alle drei lassen sich gleichzeitig auf unterschiedlichen Monitoren nutzen.
- English · Black Hole adds an animated accretion disk with cached light paths and adjustable colours. Adapted from sayed1145/glsl-black-hole (MIT).

## GlassDesk Studio 1.5.0

- Clouds 2 ergänzt Matrix Rain mit animierten Wolken aus Vanta.js (MIT).
- Wähle pro Monitor einen Hintergrundtyp, Farben, Bewegung und Leistung. Ältere Profile bleiben auf Matrix Rain.
- English · Clouds 2, independent wallpaper selection and adjustable GPU rendering quality.

## GlassDesk Studio 1.4.1

- Bei aktivem Autostart nutzt Studio die Windows-Aufgabenplanung ohne feste Wartezeit. Der bisherige Autostart bleibt als Rückfalloption verfügbar.
- Nach unterbrochenen Sitzungen lädt Studio gespeicherte Einstellungen ohne Dialog. Der manuelle Sicherheitsmodus bleibt über `--safe` erreichbar.
- GlassWallpaper prüft beim frühen Anmeldestart häufiger, ob Explorer bereit ist. Das lokale Protokoll erfasst den Dock-Status und das erste Wallpaper-Bild.

**English** · Earlier sign-in trigger, silent resume with saved settings and faster detection of the Explorer desktop. Unsigned Windows test build.

## GlassDesk Studio 1.4.0

- Studio zeichnet beim Anmelden zuerst das Dock und startet das gespeicherte Wallpaper direkt danach. Ohne einsatzbereites Dock bleibt die Windows-Taskleiste verfügbar.
- „Alle“ überträgt eine einzelne Monitor- oder Wallpaper-Einstellung auf die angeschlossenen Displays. Die Übertragung lässt sich rückgängig machen.
- Neue Einrichtungen starten mit oberer Leiste und ohne Desktop-Widgets. „Neu einrichten“ sichert vorhandene Profile vor einem Neustart der Starthilfe.
- Das untere Dock nutzt bei ausgeblendeter Windows-Taskleiste die physische Bildschirmkante.
- Die obere Leiste liest Hintergrund-Apps ausserhalb des UI-Threads. Automatische Update-Prüfungen vermeiden das erneute Laden unveränderter Versionsdaten.
- Unsignierte Testversion. Echte Anmeldungen, Explorer und mehrere physische Monitore bleiben Hardwaretests.

**English** · Faster wallpaper startup, safer taskbar recovery, per-setting display copy with undo, optional desktop widgets and a setup reset with backup.

## GlassDesk Studio 1.3.0

- Die neue Starthilfe führt durch Sprache, Design, Apps und Monitore. Vorhandene Profile bleiben erhalten.
- Neue Docks übernehmen nur ausgewählte Verknüpfungen der Windows-Taskleiste. Laufende Apps lassen sich getrennt einblenden.
- Der Update-Manager zeigt neue Versionen und Änderungen an. Automatische Suche ist optional, die Installation braucht eine Bestätigung.
- First-run setup, taskbar-only pins and an optional GitHub update check with verified downloads.

## GlassDesk Studio 1.2.1

- Der Schalter der oberen Leiste verwendet Win+A zum Öffnen und Schliessen der Windows-Schnelleinstellungen.
- Der Pfeil für Hintergrund-Apps bleibt auch ohne Überlauf erreichbar. Das Menü enthält Studio-Einstellungen und Studio beenden.
- App-Symbole unterstützen aktuelle Store-Pfade, App-Kennungen, Fensteraktivierung, normales Schliessen und bestätigtes erzwungenes Beenden.

## GlassDesk Studio 1.2.0 · Testversion

- GlassWallpaper mit eigenständigem OpenGL-Zeichenregen, sechs Vorlagen, eigenen Profilen, Vorschau und deutsch-englischer Suche.
- Individuelle, synchrone und bildschirmübergreifende Ausgabe, FPS-Limit, Spielpause und Energiesparmodus.
- Isolierter Renderprozess und Wiederanbindung an Explorer. [Tests und Einschränkungen](edition/GLASSWALLPAPER.md).

## GlassDesk Studio 1.1.1

- Die Dock-Vorschau verschwindet sofort, wenn ihr letztes Fenster über das rote X geschlossen wird. Offene Vorschauen werden auch unter dem Mauszeiger aktualisiert, wenn Fenster ausserhalb des Docks geschlossen werden.

## GlassDesk Studio 1.1.0

- Schalter zum Ausblenden der Windows-Taskleiste auf allen Monitoren mit Wiederherstellung pro Fenster.
- Übersicht mit Schnellzugriffen, verständlicherer Suche und aufklappbaren Monitoroptionen.
- Dock zuerst beim Windows-Autostart. Sicherung, Dateiwächter und Desktop-Bereiche starten zeitversetzt. Die erste Dock-Anordnung benötigt einen Renderdurchlauf weniger.

## GlassDesk Studio 1.0.0 · Testversion vom 12. Dezember 2026

Ausgangspunkt ist GlassDesk 3.0 am Commit `9d92b19`. Der lokale Zweig `studio` führt eine eigenständige Versionsfolge.

### Stabilität und Integration

- Fehlende Visual-Basic-Frameworkreferenz im Windows-Build ergänzt. Der Build funktioniert über PowerShell und startet das erzeugte Programm nicht automatisch.
- Konfiguration mit atomarem Austausch, letzter gültiger Generation, Grössenlimits und Prüfung auf abgebrochene Schreibvorgänge. Beschädigte Dock-Indizes können keine beliebig grossen Listen mehr anlegen.
- Einzelinstanz, geordneter Exit, lokales Diagnoselog, Crashberichte und sicherer Start nach einer unterbrochenen Sitzung.
- Explorer-Vorzustand vor einer Änderung speichern. Ein separater Prozess wartet auf das Ende des Besitzers. Installierte und portable Kopien können denselben ausstehenden Vorzustand wiederherstellen.
- GDI-Fehlerpfade, Ressourcenfreigabe und die Lebensdauer mehrerer Timer, Menüs und registrierter Warteoperationen überarbeitet. Rekursive Platzhaltersuche bei Sortierregeln durch eine iterative Suche ersetzt.

### Dock und Desktop

- Eigene Docks und obere Leisten pro Ausgabe, DPI-abhängige Geometrie, vier Kanten, Ausrichtung, lokale Fensterfilter und getrennte oder gemeinsame Pins.
- Sechs Sichtbarkeitsmodi, monitorbezogene Randprüfung, Verzögerungen und Ausblenden des nativen Fensters. Maximierung mit Titelleiste und randloses Vollbild werden unterschieden.
- Wiederverwendete Glaspuffer, gemeinsame Fensteraufnahme für zeitnah abgefragte Docks und angepasste Abtastrate bei ruhigem Hintergrund. Benchmark und Prozessmessungen sind im [Testbericht](edition/TESTBERICHT.md) dokumentiert.
- Acht Materialvorgaben, einstellbare Tönung, Brechung, Sättigung und Helligkeit. Übernommene App-Gruppen und DWM-Vorschauen sind in die Monitorverwaltung eingebunden.
- Eigenständige obere Leiste mit AppBar, Statusanzeigen und lokalen Optionen für Oberfläche, Höhe und Auto-Hide. Bei fehlender Reservierung wartet die Leiste auf Explorer. Fremde Monitorrechtecke und unpassende Reservierungshöhen werden zurückgewiesen.
- Desktop-Bereiche können auf vorhandene Dateien verweisen. Geschützte Desktop-Quellen werden bei Transfers kopiert. Beim Herausziehen bietet Studio Kopieren und Verknüpfen an. Eigene PNG-Pakete und Icon-Stile für diese Bereiche.

### Bedienung und Auslieferung

- Neues deutsch- und englischsprachiges Einstellungsfenster mit 13 Kategorien, Suche, Live-Vorschau, Einzelreset, Undo, Import und Export.
- Profile mit Monitoren, Docks, Gestaltung und Widgets. Schneller Wechsel über Strg + Alt + P.
- Eigene Produktidentität und Benutzerdaten, MSI für den aktuellen Benutzer, portable Ausgabe und eigenständige EXE. Der automatische Updatepfad zum Originalprojekt ist entfernt.
- Mitgelieferte Tests für Konfigurationsfehler, Fenstergeometrie, Auto-Hide, Prozessabbruch, Shell-Wiederherstellung und die MSI-Deinstallation.

Die frühere Versionsgeschichte ist im [Original-Changelog](https://github.com/Stapc-svg/GlassDesk/blob/9d92b19/CHANGELOG.md) dokumentiert.

