# Bekannte Einschränkungen

## Studio 1.9.0

- Rainy Window arbeitet mit den acht integrierten OpenGL-Szenen. Externe Videos, beliebige eigene Bilder, Windows-Diashows und fremde Renderer haben keinen gemeinsamen Zugriff auf diese Textur. Dafür gibt es bisher keinen Overlay-Fallback.
- Spiel- und Maximierungserkennung betrachten das Vordergrundfenster. Der Bildschirmstatus gilt für die Sitzung. Einzeln per Hardware-Schalter abgeschaltete, weiterhin angemeldete Monitore lassen sich darüber nicht zuverlässig unterscheiden.
- Bei unterschiedlichen Pausen, Auflösungen oder Bildraten können Simulationen in Panorama oder Synchron auseinanderlaufen. Die Brechung an den Bildschirmrändern verwendet jeweils die eigene Textur. Liquid Fluid simuliert pro Anzeige und löst keine Teilchen über die physische Bildschirmgrenze hinweg. Die Matrix-Qualitätsstufe Eco beschränkt die Ebenen, Ultra bringt dort keinen weiteren Detailgrad. Der OLED-Versatz wirkt bei vorab berechneten Texturen nur begrenzt.
- Die Platine verwendet CPU und RAM. Es gibt keine Temperatur-, GPU- oder Netzwerksteuerung. Die Monitorvorschau simuliert keine Live-Hardware- oder Audiodaten. Audio setzt einen unterstützten Gleitkomma-Wiedergabe-Endpunkt voraus. Bei einem Wechsel des Standardgeräts kann Aus- und Einschalten nötig sein.
- Sakura Train kombiniert eine gemalte Landschaft mit Shader-Animationen. Der Nachtmodus nähert beleuchtete Fenster über Farbwerte an. Hochformat zeigt einen Ausschnitt. Die Erdbeleuchtung verwendet ein vereinfachtes Sonnenmodell und eine Näherung für Meeresflächen.
- CPU-Farben zeigen Last, keine Temperatur oder Hardwaregesundheit. Windows-Task-Manager und Studio können verschiedene Zeitfenster und Berechnungsverfahren verwenden. Im privaten Testdesktop fehlen echte Explorer-AppBar-Reservierungen.


## Anmeldung und Monitore

Die Anmeldeaufgabe hat keine feste Verzögerung. Windows bestimmt den tatsächlichen Startzeitpunkt. Das Wallpaper wartet auf einen geeigneten Explorer-Desktop. Bei gesperrter Aufgabenplanung bleibt der normale Run-Autostart als Rückfalloption. „Alle“ kopiert einmalig auf angeschlossene Monitore. Nach dem Notaus müssen Dock, obere Leiste und Wallpaper bei Bedarf wieder eingeschaltet werden. Der gemeldete Eingabeausfall auf einem anderen PC war auf dem Testdesktop nicht reproduzierbar.

## Starthilfe und Updates

Der einmalige Import liest die Windows-Verknüpfungen im TaskBar-Ordner. Nicht jede angeheftete Store-App ist dort vertreten. Ohne Treffer enthält ein neues Dock nur den Startknopf als festen Eintrag. Die automatische Suche benötigt Zugriff auf api.github.com. Rate-Limits, Offlinebetrieb oder fehlende Prüfsummen können das Update verhindern. Die SHA-256-Prüfung erkennt abweichende Downloads. Sie ersetzt keine unabhängige Signatur des Herausgebers. Die Dateien sind unsigniert. Schreibgeschützte Verzeichnisse oder gesperrte Dateien können ein manuelles Update erfordern.

## Freigabestatus

GlassWallpaper benötigt eine kompatible Explorer-Fensterhierarchie und funktionierendes Windows-OpenGL. Win+D, echter Explorer-Neustart, Icon-Bedienung, Hotplug, Energiesparzustände, Vollbildspiele und Langzeitlast sind noch am echten Desktop zu prüfen. [Prüfliste und technische Grenzen](GLASSWALLPAPER.md).

Die Version 1.3.0 wird als Windows-Testversion ausgeliefert. Drei reale Displayausgaben wurden aus einem privaten Win32-Desktop heraus geprüft. Für eine Freigabe als dauerhaft laufender Ersatz auf dem Arbeitsdesktop fehlen die unten beschriebenen Systemtests. Der gelegentliche Absturz aus der ursprünglichen Aufgabenstellung war ohne Crashbericht oder reproduzierbare Schrittfolge keiner einzelnen Ursache zuzuordnen.

| Bereich | Derzeitige Grenze |
|---|---|
| Mehrere Monitore | Eine Dock-Instanz und eine obere Leiste je aktivierter Ausgabe. Eigene zusätzliche Docks auf derselben Ausgabe sind nicht vorgesehen. Monitorwechsel, Hotplug und Wiederaufnahme sind angebunden. Die dynamischen Wechsel brauchen eine Hardwareabnahme. |
| Monitoridentität | Kann ein Treiber keine stabile Geräteschnittstelle liefern, verwendet Studio den Windows-Anzeigenamen. Nach einem Treiberwechsel, einer anderen Dockingstation oder einer neuen Portzuordnung kann eine Neuzuordnung erforderlich sein. |
| Windows-Taskleiste | In privaten Tests wurden die nativen Taskleisten-Fensterklassen nachgebildet. Reaktionen des echten Explorers auf Maus am Bildschirmrand und Explorer-Neustart müssen am Arbeitsdesktop überprüft werden. Windows stellt dafür keine öffentliche Einstellung mit dauerhaftem Randverbot bereit. |
| Fensterintegration | Explorer entscheidet über den reservierten Arbeitsbereich. Der private Testdesktop hat keinen registrierenden Explorer. Fallback und Freigabe beim Schliessen wurden im Test beobachtet. Die Platzreservierung und die Zusammenarbeit mit FancyZones auf dem interaktiven Desktop sind offen. |
| Auto-Hide | Die Überlappungsprüfung betrachtet das Vordergrundfenster. Inaktivität richtet sich nach Mausbewegung auf dem Monitor. Vollbildspiele, exklusive Präsentation, Touch-/Stiftbedienung und schnelle Übergänge zwischen echten Spielen und Desktop benötigen Praxistests. |
| Glas und Animation | Das Glas beruht auf Bildabtastung und Bildverarbeitung. Geschützte Videooberflächen und Hardware-Overlays können unvollständige Hintergrundbilder oder Vorschauen liefern. Lively und Bildraten bei 120/144 Hz sind noch nicht abgenommen. |
| Dock-Apps | Gruppierung primär über den Programmpfad. Manche Store-Apps verwenden einen gemeinsamen Host. Prozesse mit höheren Rechten oder absichtlich geschützten Fenstern können Titel, Vorschau oder Aktivierung einschränken. Der Verlauf zählt Starts über das Dock. |
| Obere Leiste | Reihenfolge und Sichtbarkeit der rechten Statusfelder sind einstellbar. Logo, Vordergrund-App und Mittelbereich besitzen feste Zonen. Einige Felder öffnen Windows-Funktionen oder senden einen Medienbefehl. Eine vollständige eigene Bluetooth-Verwaltung, Benachrichtigungsliste und Übersicht virtueller Desktops fehlen. |
| Desktop und Profile | Studiobereiche besitzen eigene Positionen, Gruppen, Iconpakete und Stile. Die Explorer-eigene Iconanordnung bleibt unter der Kontrolle von Explorer. Widgets und einige übernommene Dialoge verwenden noch die ursprüngliche Skalierungslogik. |
| Bedienung | Studio-Einstellungen und Wiederherstellung sind deutsch und englisch. Einige alte Kontextmenüs, technische Bezeichner und Unterdialoge verwenden englischen Text. Die Dock-Vorschau setzt ein sichtbares Dock voraus. |
| Stabilität | Die zentrale Persistenz und mehrere native Ressourcenpfade sind abgesichert. Einige Legacy-Aufrufe fangen Fehler weiter lokal ab. Sehr grosse oder langsame Desktop- und Iconordner können beim Auflisten die UI verzögern. |
| Wiederherstellung | Nach gewaltsamem Ende gibt es nur bei einer protokollierten verwalteten Exception einen Stacktrace. Der Wächter benötigt einen laufenden Windows-Desktop und Zugriff auf Explorer. Bei ausstehendem Eintrag versucht die nächste Studio-Instanz die Wiederherstellung erneut. Ein Stromausfall oder eine abgerissene Windows-Sitzung kann keine sofortige Rückstellung ausführen. |
| Performance | Die vorhandenen Messungen betreffen den Glaskern und begrenzte Leerlaufläufe. GPU-Auslastung, Energiebedarf, dauerhaftes Speicherwachstum, Spiel-Frametimes und ein achtstündiger Belastungstest sind offen. |
| Installer und Plattform | EXE und MSI sind unsigniert. Der Installer ist pro Benutzer für Windows 11 gebaut. MSI-Upgrade über mehrere Studio-Releaseversionen, ARM64, ältere Windows-Versionen und fremde Unternehmensrichtlinien wurden nicht getestet. |

## Ausstehende Kompatibilitätsprüfung

Die Integration nutzt dokumentierte Fenster-, Monitor- und AppBar-Schnittstellen, wo verfügbar. Einzelne Explorer-Funktionen hängen vom jeweiligen Shell-Aufbau ab. Für PowerToys/FancyZones, Lively Wallpaper, Flow Launcher, Sigma File Manager, Visual Studio, Visual Studio Code, Steam, Discord und Explorer liegt keine durchgängige Freigabe vor. Der [Testbericht](TESTBERICHT.md) nennt konkrete Abläufe und erwartete Ergebnisse für die Abnahme.

