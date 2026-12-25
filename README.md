# GlassDesk Studio

**Windows 11 · Deutsch & English · Testversion**

[**Windows-Installer herunterladen (.msi)**](https://github.com/TobiasHeri/GlassDeskStudio/releases/latest/download/GlassDeskStudio.msi) · [**Portable ZIP**](https://github.com/TobiasHeri/GlassDeskStudio/releases/latest/download/GlassDeskStudio-portable.zip) · [Alle Versionen und Prüfsummen](https://github.com/TobiasHeri/GlassDeskStudio/releases)

Ein Glas-Dock für mehrere Bildschirme, eine anpassbare obere Leiste und acht animierte Hintergründe von Matrix Rain bis Sakura Train. Für den Einstieg lade den Installer herunter, öffne ihn und starte **GlassDesk Studio** über das Startmenü. Ein zweiter Start öffnet die Einstellungen. Der Download ist unsigniert. Bei Problemen mit der Taskleiste stellt **Strg + Alt + X** den Desktop wieder her.

**English** · Download the Windows installer above or extract the portable ZIP and run `GlassDeskStudio.exe`. Launch again to open settings. Select English under General. This is an unsigned Windows 11 test build. Press **Ctrl + Alt + X** to restore the desktop. To quit, choose **Diagnostics → Exit Studio**.

**Befehle für PowerShell** · [Installieren](#installation-mit-powershell) · [Löschen](#löschen-mit-powershell)

## Erste Einrichtung und Updates

Beim ersten Start wählst du Sprache, Glasdesign, Wallpaper, Update-Suche und den Windows-Autostart. Der Windows-Startknopf ist automatisch im Dock, auch wenn keine Verknüpfungen erkannt werden. Ältere Layouts erhalten ihn einmalig, sofern er fehlt. Wenn du ihn danach entfernst, bleibt das gespeichert. Im zweiten Schritt wählst du aus den erkannten **Windows-Taskleisten-Verknüpfungen**. Studio übernimmt keine zusätzlichen Programme vom Desktop. Manche Store-Apps und die genaue Windows-Reihenfolge sind über die Verknüpfungen nicht verfügbar. Ziehe fehlende Apps später auf das Dock. Laufende Apps werden separat angezeigt und lassen sich abschalten. Danach wählst du die Dock-Monitore und die Sichtbarkeit der Windows-Taskleiste. Die obere Leiste ist bei einer neuen Einrichtung aktiv. Desktop-Bereiche und Widgets erscheinen erst nach deiner Auswahl.

- **Übersicht → Bei Anmeldung starten** lädt Einstellungen, Docks und GlassWallpaper bei der Windows-Anmeldung. Bei einer neuen regulären Einrichtung ist die Option vorausgewählt. Bei der portablen Ausgabe aktiviere sie selbst und lasse den Ordner am gleichen Ort. Vor dem Entfernen der portablen Ausgabe den Autostart ausschalten. Studio richtet eine Aufgabe für die eigene Windows-Anmeldung ohne feste Verzögerung ein. Sie läuft auch auf Akku mit normalen Benutzerrechten. Wenn die Aufgabenplanung nicht verfügbar ist, nutzt Studio den bisherigen Autostart. Windows und Explorer können den sichtbaren Start weiterhin verzögern. Zum Ausschalten nutze den Schalter in Studio.
- **Monitore** und **Wallpaper** bieten bei individuellen Einstellungen den Knopf **Alle**. Wähle einen Monitor, ändere etwa die Symbolgrösse und drücke daneben **Alle**. Nur dieser Wert wird einmalig auf die verbundenen Anzeigen kopiert. **Rückgängig** nimmt die Übertragung zurück.
- **Erweitert → Neu einrichten → Einrichten…** startet nach Bestätigung die Starthilfe erneut. Studio archiviert Einstellungen und Profile im Datenordner unter `Recovery` und lässt die Desktop-Dateien unberührt.
- **Strg + Alt + X** schaltet Dock, obere Leiste und GlassWallpaper dauerhaft aus und stellt Windows wieder her. Öffne Studio erneut, um die gewünschten Funktionen wieder einzuschalten. Bei fehlendem Dock zuerst **Übersicht → Dock aktiv**, den ausgewählten Monitor und die angehefteten Apps prüfen.

Vorhandene Einstellungen und Sicherungskopien überspringen den Assistenten. Wer von Version 1.2.1 oder älter kommt, aktualisiert einmal über den Installer oder die portable Ausgabe. Ab 1.3.0 findest du **Übersicht → Update-Manager → Updates suchen**. Studio fragt standardmässig einmal täglich bei GitHub nach einer neuen stabilen Ausgabe. Die automatische Suche ist abschaltbar. Erst nach Bestätigung wird der Download geprüft und die Aktualisierung gestartet.

**English** · Choose your style, taskbar shortcuts and displays on first launch. Existing profiles skip setup. To upgrade from 1.2.1 or earlier, download the new release once. From 1.3.0, use **General → Update manager → Check for updates**. Automatic checks are optional. Installation requires confirmation.

### Neu in 1.9.15

Studio lässt sich auch dann deinstallieren, wenn die Programmdatei fehlt oder blockiert ist.

### Neu in 1.9.14

Glass Start hat ein neues Aussehen: Kopfbild und Farben aus deinem Wallpaper, leuchtendes Suchfeld, farbige Kacheln und eine eigene Seite mit großen Knöpfen zum Sperren, Energiesparen, Neustarten und Herunterfahren.

### Neu in 1.9.13

Studio startet nach der Anmeldung schneller und braucht im Leerlauf deutlich weniger Prozessorleistung. Ein Standbild des Live-Wallpapers dient als Windows-Hintergrund, damit beim Anmelden kein anderes Bild erscheint. Dein bisheriges Hintergrundbild wird gesichert und beim Beenden wiederhergestellt. Die Einstellungen haben eine neue Optik.

### Neu in 1.9.11

Angeheftete Store-Apps und Dock-Symbole bleiben nach App-Updates erhalten. Sakura Train und Black Hole benötigen weniger Grafikleistung, und das Dock erscheint bei der Anmeldung früher.

### Neu in 1.9.10

Sakura Train kombiniert wieder drei Landschaften. Im individuellen Modus unter **Wallpaper → Landschaft** einzeln auswählen.

### Neu in 1.9.9

Sakura-Panorama mit proportionalem Bildausschnitt und höherer Renderauflösung.

### Neu in 1.9.8

Sakura Train zeigt ein einziges Panorama. Jeder Monitor erhält seinen Ausschnitt proportional zur Bildschirmbreite.

### Neu in 1.9.7

GPU-Ring in der Notch, Argus auf dem angeklickten Bildschirm und Sakura-Panorama mit zwei neuen Landschaften. Synchron und Panorama übernehmen die ausgewählte Szene.

### Neu in 1.9.6

Unter **Wallpaper** lässt sich das FPS-Limit pro Hintergrund und Bildschirm speichern. Bei vollständiger Verdeckung pausiert die Animation automatisch. Details zu adaptiver Bildrate, Auto-Auflösung und Messungen stehen in [GlassWallpaper](edition/GLASSWALLPAPER.md).

### Neu in 1.9.5

Clouds 2 zeigt feinere Wolkenformen, gerichtetes Sonnenlicht und tiefere Schatten. Die mittlere Stufe berechnet bis zu 1,25 Millionen Bildpunkte, die höchste bis zu 2,88 Millionen.

### Neu in 1.9.4

Nach dem Aufwachen fasst Studio schnelle Bildschirmmeldungen zusammen. Bei fehlenden Bildschirmen wartet Studio rund vier Sekunden auf die Rückkehr, bevor es das gespeicherte Layout wechselt.

### Neu in 1.9.3

Liquid Fluid zeichnet feinere Konturen und passt den Tintenkontrast an die Hintergrundfarbe an.

### Neu in 1.9.2

Win + Alt + Leertaste öffnet Glass Start. Unten rechts oder mit Alt + P erreichst du Sperren, Energie sparen, Herunterfahren und Neu starten. Ein orangefarbener Punkt zeigt lokal bekannte Windows-Updates oder einen ausstehenden Update-Neustart an. Der Hinweis öffnet Windows Update. Der lokale Status wird beim Öffnen bis zu zwei Minuten wiederverwendet.

### Neu in 1.9.1

Wallpaper-Regler zeigen den Wert beim Ziehen an. Unter Realistic Earth die Mausinteraktion aktivieren und die Erde mit gedrückter linker Maustaste drehen. Sakura Train hat neues Mondlicht und Spiegelungen.

### Neu in 1.9.0

Öffne **Wallpaper → Bildschirm → Hintergrundtyp**. Für verschiedene Szenen je Bildschirm wählst du unter **Anordnung** die Option **Individuell**. **Rainy Window** unter **Effekte** legt Tropfen über jede der acht Szenen. Die Bilder hier stammen aus dem Renderer.

| Cyber Terrain | Living Circuit Board | Liquid Fluid |
|---|---|---|
| ![Gelände](assets/wallpapers/thumb3.jpg) | ![Platine](assets/wallpapers/thumb4.jpg) | ![Tinte](assets/wallpapers/thumb5.jpg) |

| Realistic Earth | Sakura Train |
|---|---|
| ![Erde](assets/wallpapers/thumb6.jpg) | ![Kirschblüten](assets/wallpapers/thumb7.jpg) |

[Bedienung und Technik](edition/GLASSWALLPAPER.md) · [Messwerte und Fehlerliste](edition/TESTBERICHT.md) · [Quellen](edition/THIRD_PARTY_NOTICES.md)

**Studio 1.9.15** · Öffne die EXE erneut, um die Einstellungen auf dem Bildschirm am Mauszeiger aufzurufen. Der Startknopf nutzt nach Möglichkeit den Monitor des angeklickten Docks.

Black Hole nutzt bei 3440 × 1440 bereits mit «Ausgewogen» die native Auflösung. «Sparsam» senkt den GPU- und Speicherbedarf. Das FPS-Limit bestimmt die Bildrate unabhängig von der Auflösung.

## Glass Start

Der Startknopf im Dock öffnet Glass Start auf seinem Monitor. **Windows + Alt + Leertaste** öffnet es bei neuen Profilen auf dem Bildschirm mit dem Mauszeiger. Mit Tab wechselst du die Kategorie, mit den Pfeiltasten die Auswahl. Enter öffnet den markierten Treffer, Esc schliesst das Menü. Die Windows-Taste behält ihre Funktion.

Unter **Startmenü** kannst du das Dock wieder auf Windows Start umstellen und die Tastenkombination separat ändern oder abschalten. Dort findest du auch die Vorschau, Farbton, Deckkraft, Weichzeichnung, Rundung, Breite, Dock-Favoriten und Dateisuche. Änderungen gelten beim nächsten Öffnen.

Beim Öffnen von Apps aus dem unteren Dock und von Apps oder Dateien aus Glass Start übergibt Studio den Bildschirm des angeklickten Docks oder Suchfensters an Windows. Ein bereits laufendes Fenster lässt sich per Dock-Klick auf diese Anzeige holen. Sind mehrere Fenster geöffnet, bevorzugt Studio eines auf dem gewählten Bildschirm. Wenn eine App ihre alte Fensterposition wiederherstellt, versucht Studio kurz, das zugehörige Fenster auf die gewünschte Anzeige zu verschieben. Das gilt auch für angeheftete Apps im Startmenü. Apps mit erhöhten Rechten, Vollbildfenster oder Programme, die nur einen Tab in einem bestehenden Fenster öffnen, können ihre Position behalten. Dateien werden mit der normalen Windows-Zuordnung geöffnet.

Unter **Alle** stehen passende Apps vor Dateien und Direktzugriffen. „power“ bevorzugt PowerShell. Der Filter **Dateien** zeigt weiterhin nur Dateisystemtreffer. Bestehende Kürzel kannst du unter **Startmenü → Tastenkürzel** ändern.

Die App-Liste verwendet den Windows-Apps-Ordner und Startmenü-Verknüpfungen, für bis zu zwei Minuten zwischengespeichert. „GlassDesk“ und „GlassDesk Studio“ führen zur aktiven Instanz. Ab zwei Zeichen ergänzt die lokale Suche die Treffer des Windows-Index um die oberste Ebene von Desktop, Dokumenten und Downloads. Die Liste zeigt pro Suche höchstens 200 Treffer. Nicht indizierte Unterordner und Dateiinhalte werden nicht durchsucht.

Die Glasoptik portiert Teile des [HyperGlass-Shaders von rustyfiles](https://github.com/gelenmedya/rustyfiles/blob/5e2f4f6ccba7ab5e1e1539a9f7f2509925112908/crates/rf-glass/src/glass.hlsl) nach C# (MIT, siehe LICENSE). Studio verarbeitet den sichtbaren Hintergrund beim Öffnen im Arbeitsspeicher. Die Ansicht bleibt bis zum Schliessen statisch. Der Direct3D-Aufnahmedienst von rustyfiles ist nicht enthalten.

## Animierte Hintergründe

Unter **Wallpaper → Anordnung → Individuell** kannst du pro Monitor einen **Hintergrundtyp** wählen. Schalte GlassWallpaper ein, wähle eine Anzeige und wähle eine der acht Szenen. Wiederhole das für die nächste Anzeige. „Alle“ kopiert die Wahl auf alle verbundenen Monitore. Synchron und Panorama verwenden einen gemeinsamen Stil.

Clouds 2 basiert auf [Vanta.js](https://github.com/tengbao/vanta) und rendert Wolken direkt über OpenGL. Himmel, Wolkenschatten, Sonnenlicht, Geschwindigkeit, Helligkeit und Renderqualität sind einstellbar. Die Vorschau, das FPS-Limit, die Vollbildpause und der Energiesparmodus funktionieren auch für diesen Effekt. Bei fehlender Shader-Unterstützung bleibt Matrix als Ersatz aktiv.

Black Hole basiert auf [glsl-black-hole](https://github.com/sayed1145/glsl-black-hole). Wähle die Farben für Weltraum, Akkretionsscheibe und Lichtring. Die GPU berechnet die Lichtwege beim Aufbau der Ansicht und verwendet sie für die rotierende Scheibe wieder.

**English** · Choose **Wallpaper → Layout → Individual** and pick a monitor and wallpaper type. Each display can use a different effect. The renderer runs locally without a browser.

## WinGet

**Status prüfen** · [Ersteinreichung bei Microsoft](https://github.com/microsoft/winget-pkgs/pull/505230)

Die Paket-ID lautet `TobiasHeri.GlassDeskStudio`. Prüfe zuerst in PowerShell, ob das Paket bereits im Katalog verfügbar ist.

```powershell
winget search --id TobiasHeri.GlassDeskStudio --exact --source winget
```

Falls die Suche noch keinen Treffer liefert, nutze den [Windows-Installer](https://github.com/TobiasHeri/GlassDeskStudio/releases/latest/download/GlassDeskStudio.msi) oder die PowerShell-Anleitung unten. Nach der Freigabe wählst du jeweils **einen** der folgenden Befehle. WinGet verwendet die MSI-Ausgabe für dein Windows-Benutzerkonto. Beende Studio vor dem Update oder der Deinstallation.

**Installieren / Install**

```powershell
winget install --id TobiasHeri.GlassDeskStudio --exact --source winget
```

**Aktualisieren / Upgrade**

```powershell
winget upgrade --id TobiasHeri.GlassDeskStudio --exact --source winget
```

**Deinstallieren / Uninstall**

```powershell
winget uninstall --id TobiasHeri.GlassDeskStudio --exact --source winget
```

Neue stabile GitHub-Releases werden für WinGet eingereicht. Microsoft prüft jede Einreichung. Bis zur Freigabe kann der GitHub-Download neuer sein. WinGet installiert Updates auf deinem PC erst auf Anforderung. Die portable Ausgabe nutzt den Studio-Update-Manager.

**English** · Run the search command first. If the package is not available yet, use the MSI download above. After approval, choose the install, upgrade or uninstall command individually. GitHub releases can precede WinGet approval.

## Installation mit PowerShell

Öffne **PowerShell** über das Windows-Startmenü. Wähle **eine** der beiden Varianten, kopiere den gesamten Codeblock und drücke die Eingabetaste. Beide Varianten laden die neueste veröffentlichte Version ohne GitHub-Konto herunter. Beende eine laufende Studio-Version vor dem Update.

### Windows-Installer (empfohlen)

Der Befehl öffnet den Installer. Starte danach **GlassDesk Studio** über das Startmenü.

```powershell
& {
    $ErrorActionPreference = 'Stop'
    $url = 'https://github.com/TobiasHeri/GlassDeskStudio/releases/latest/download/GlassDeskStudio.msi'
    $file = Join-Path $env:TEMP 'GlassDeskStudio.msi'
    Invoke-WebRequest -Uri $url -OutFile $file -UseBasicParsing
    Start-Process msiexec.exe -ArgumentList "/i `"$file`"" -Wait
}
```

### Portable Version ohne Installation

Dieser Befehl entpackt Studio nach `%USERPROFILE%\GlassDeskStudio` und startet die App direkt. Bei erneutem Ausführen werden die Programmdateien im Zielordner ersetzt.

```powershell
& {
    $ErrorActionPreference = 'Stop'
    $url = 'https://github.com/TobiasHeri/GlassDeskStudio/releases/latest/download/GlassDeskStudio-portable.zip'
    $file = Join-Path $env:TEMP 'GlassDeskStudio.zip'
    $folder = Join-Path $env:USERPROFILE 'GlassDeskStudio'
    Invoke-WebRequest -Uri $url -OutFile $file -UseBasicParsing
    Expand-Archive -LiteralPath $file -DestinationPath $folder -Force
    Start-Process -FilePath (Join-Path $folder 'GlassDeskStudio.exe')
}
```

## Löschen mit PowerShell

Öffne **PowerShell** über das Windows-Startmenü, kopiere den Codeblock für **deine** Variante und drücke die Eingabetaste. Eine laufende Studio-Version wird dabei beendet, die Windows-Taskleiste kommt zurück und der Autostart wird entfernt.

### Installierte Version löschen

Entfernt das Programm und den Eintrag im Startmenü. Deine Einstellungen bleiben für eine spätere Installation erhalten. Der Befehl hilft auch, wenn Windows beim Deinstallieren meldet, dass ein erforderliches Programm nicht ausgeführt werden konnte (Fehler 1721). Falls danach die Taskleiste fehlt, starte den PC neu.

```powershell
& {
    $ErrorActionPreference = 'Stop'
    $root = 'Microsoft\Windows\CurrentVersion\Uninstall\*'
    $app = Get-ItemProperty "HKCU:\Software\$root", "HKLM:\Software\$root", "HKLM:\Software\WOW6432Node\$root" -ErrorAction SilentlyContinue |
        Where-Object { $_.DisplayName -eq 'GlassDesk Studio' -and $_.PSChildName -like '{*}' }
    if (!$app) { Write-Host 'GlassDesk Studio ist nicht installiert. / Not installed.'; return }
    $dir = (Get-ItemProperty 'HKCU:\Software\GlassDesk Studio' -ErrorAction SilentlyContinue).InstallDirectory
    if (!$dir) { $dir = "$env:LOCALAPPDATA\Programs\GlassDesk Studio" }
    $dir = $dir.TrimEnd('\')
    $exe = "$dir\GlassDeskStudio.exe"
    $ok = $false
    if (Test-Path -LiteralPath $exe) { try { $ok = (Start-Process $exe -ArgumentList '--uninstall' -Wait -PassThru).ExitCode -eq 0 } catch { } }
    if (!$ok) {
        # Programmdatei fehlt oder startet nicht: Platzhalter von Windows, damit die Deinstallation durchläuft
        Get-Process GlassDeskStudio -ErrorAction SilentlyContinue | Where-Object { $_.Path -like "$dir\*" } | Stop-Process -Force
        Start-Sleep -Seconds 2
        New-Item -ItemType Directory -Path $dir -Force | Out-Null
        Copy-Item "$env:WINDIR\System32\doskey.exe" $exe -Force
        Get-ScheduledTask -TaskName 'GlassDesk Studio - *' -ErrorAction SilentlyContinue |
            Where-Object { $_.Actions[0].Execute -like "$dir\*" } | Unregister-ScheduledTask -Confirm:$false
    }
    foreach ($item in $app) {
        $code = (Start-Process msiexec.exe -ArgumentList "/x $($item.PSChildName) /passive" -Wait -PassThru).ExitCode
        if ($code -in 0, 3010) { Write-Host 'Gelöscht. / Removed.' } else { Write-Host "Fehler / Error $code" }
    }
}
```

### Portable Version löschen

Löscht den Ordner `%USERPROFILE%\GlassDeskStudio` **endgültig, mit allen Einstellungen darin**. Falls du Studio an einen anderen Ort entpackt hast, passe die Zeile mit `$folder` an.

```powershell
& {
    $ErrorActionPreference = 'Stop'
    $folder = Join-Path $env:USERPROFILE 'GlassDeskStudio'
    $exe = Join-Path $folder 'GlassDeskStudio.exe'
    if (!(Test-Path "$folder\portable.mode") -or !(Test-Path $exe)) { Write-Host 'Keine portable Version gefunden. / Not found.'; return }
    $stop = Start-Process $exe -ArgumentList '--uninstall' -Wait -PassThru
    if ($stop.ExitCode -ne 0) { throw 'Bitte zuerst Studio beenden. / Please exit Studio first.' }
    Start-Sleep -Seconds 2
    Remove-Item -LiteralPath $folder -Recurse -Force
    Write-Host 'Gelöscht. / Removed.'
}
```

### Auch die Einstellungen der installierten Version löschen (optional)

Erst nach dem Löschen des Programms ausführen. Einstellungen, Profile und Notizen sind danach **endgültig weg**.

```powershell
Remove-Item -LiteralPath "$env:LOCALAPPDATA\GlassDesk Studio" -Recurse -Force
```

**English** · Use the first block to remove the installed version (settings are kept), the second to remove the portable folder including its settings. The last command permanently deletes the settings of the installed version.

| Matrix Classic | Neon Purple |
| --- | --- |
| ![Matrix Classic](edition/messdaten/Matrix-Classic.png) | ![Neon Purple](edition/messdaten/Neon-Purple.png) |

## Windows-Edition

GlassDesk Studio 1.9.15 ist eine eigenständige Windows-Edition von GlassDesk 3.0. Sie ergänzt das Liquid-Glass-Dock um monitorbezogene Fenster, eigene Profile und einen unabhängigen Wiederherstellungsprozess für Änderungen an Explorer. Das Release ist eine **Testversion für Windows 11**. Die geprüften Konfigurationen und offenen Hardwaretests stehen im [Testbericht](edition/TESTBERICHT.md).

## Obere Leiste in 1.2.1

Unter **Einstellungen → Obere Leiste → Hintergrund-Apps und Pfeil** schaltest du die App-Symbole und das Menü ein. Der Pfeil nach unten erscheint auch bei wenigen Symbolen, sofern Platz vorhanden ist. Er öffnet die Liste der erkannten laufenden Hintergrund-Apps und bietet Zugriff auf die Studio-Einstellungen und **Studio beenden**. Studio liest die Benachrichtigungseinträge und gleicht sie mit laufenden Prozessen ab. Ausgeblendete Apps kannst du über einen Rechtsklick auf die freie Leiste unter **Anzeigen** wieder einblenden.

Ein Linksklick auf ein App-Symbol holt das Fenster nach vorn. Ohne Fenster versucht Studio, die App über ihre Windows-App-Kennung, das WhatsApp- oder Teams-Protokoll oder ihre ausführbare Datei aufzurufen. Ein Rechtsklick oder das Untermenü im Pfeil bietet **Öffnen**, **Fenster schliessen** und bei geeigneten Apps **Beenden erzwingen…**. Versuche zuerst das normale Schliessen. Erzwingen beendet nach Bestätigung alle passenden Prozesse mit demselben Programmpfad in der Sitzung. Ungespeicherte Arbeit kann verloren gehen. Die Auswahl bildet keine herstellerspezifischen Windows-Traymenüs nach.

Der Schalter mit den beiden Reglern sendet bei jedem Linksklick **Win + A** für die Windows-Schnelleinstellungen. Lasse dazu andere Modifikatortasten los.

## GlassWallpaper

Beende Lively und öffne **Studio → Einstellungen → Wallpaper**. Wähle ein Profil und aktiviere **GlassWallpaper aktivieren**. Für violett-pinken Zeichenregen wähle **Neon Purple**. Der Hintergrund ist standardmässig aus. [Anleitung, Messungen, Lizenzen und offene Windows-Tests](edition/GLASSWALLPAPER.md).

## Starten

| Variante | Verwendung |
|---|---|
| Installer | `GlassDeskStudio.msi` doppelklicken. Die Anwendung erscheint im Startmenü unter **GlassDesk Studio**. Der Standardpfad ist `%LOCALAPPDATA%\Programs\GlassDesk Studio`. |
| Portable | `GlassDeskStudio-portable.zip` vollständig in einen beschreibbaren Ordner entpacken und `GlassDeskStudio.exe` starten. Die mitgelieferte Datei `portable.mode` aktiviert den portablen Betrieb. |
| Einzelne EXE | `GlassDeskStudio.exe` startet ohne Installation. Ohne portable Markierungsdatei verwendet sie das reguläre Benutzerverzeichnis. |

Die Windows-Fassung nutzt das klassische .NET Framework von Windows 11 und läuft mit den Rechten des angemeldeten Benutzers. Die Dateien sind unsigniert. Die Edition hat eine eigene MSI-Identität, einen eigenen Autostarteintrag und einen eigenen Einstellungsordner. Der Updater des Originalprojekts ist entfernt. Früher verwendete GlassDesk-Einstellungen werden nur bei einem bewusst ausgelösten Import eingelesen.

## Zwei Monitore einrichten

1. Studio starten. Ein Klick auf das Symbol im Infobereich oder ein zweiter Start der EXE öffnet die Einstellungen.
2. Unter **Monitore** den Ultrawide anhand von Auflösung und Anzeigename auswählen. Kante, Ausrichtung, Randabstand, Icongrösse, Tönung und Sichtbarkeit einstellen. Die Zahlenwerte für Abmessungen beziehen sich auf logische Pixel bei 96 DPI.
3. Den zweiten Monitor im Auswahlfeld wählen. **Nur lokale Fenster** beschränkt die laufenden Fenster auf diese Anzeige. **Gemeinsame angeheftete Apps** bestimmt, ob Änderungen an Pins zwischen Docks geteilt werden. **Dock auf diesem Monitor** steuert jede Ausgabe einzeln.
4. Bei Bedarf unter **Obere Leiste** die Leiste einschalten. Höhe, Oberfläche und Auto-Hide lassen sich unter **Monitore** übersteuern. Die Leiste lässt sich auch allein verwenden. Der Explorer-Arbeitsbereich wird über eine AppBar reserviert.
5. Den bevorzugten Stand unter **Profile** benennen. **Strg + Alt + P** wechselt zum nächsten Profil. **Erweitert → Layout exportieren** sichert das aktive Layout als Datei.

Standardmässig bleiben Windows-Taskleiste und native Desktop-Icons sichtbar. Unter **Übersicht → Windows und Anmeldung** oder **Dock** kannst du **Windows-Taskleiste vollständig ausblenden** einschalten. Die Einstellung wirkt auf die aktuelle Windows-Sitzung. Ausschalten, Beenden oder **Strg + Alt + X** stellt die vorherige Sichtbarkeit wieder her. Die Windows-Einstellung für automatisches Ausblenden bleibt erhalten.

Die Übersicht bietet direkte Einstiege zu Monitoren, Dock und Darstellung. Unter **Monitore** erscheinen die häufig verwendeten Optionen zuerst. Weitere Monitoroptionen lassen sich aufklappen und bleiben über die Suche erreichbar. **Strg + F** setzt den Fokus in die Suche.

Beim Windows-Autostart wird zuerst das Dock gezeichnet. Danach startet GlassWallpaper ohne feste Wartezeit. Die Desktop-Bereiche und bestimmte Wartungsaufgaben folgen nach etwa sechs Sekunden.

## Dock, Glas und Desktop

- Verknüpfungen über das Dock ziehen, um sie anzuheften. Angeheftete Einträge lassen sich verschieben und per Kontextmenü entfernen. Das Kontextmenü bietet Gruppen, eigene Icons und Befehle für geöffnete Fenster. Ein Klick auf eine App öffnet sie oder steuert vorhandene Fenster. DWM liefert die Vorschau unterstützter Fenster.
- **Dock** steuert laufende Apps, Vorschauen und den optionalen Verlauf der letzten acht über das Dock gestarteten Anwendungen. Der Verlauf ist über das Dockmenü erreichbar.
- **Monitore → Sichtbarkeit** bietet dauerhafte Anzeige, Auslösen am Rand, Überlappung, Maximierung, Vollbild und Inaktivität. Ein- und Ausblendverzögerungen werden pro Dock gespeichert.
- **Darstellung** bietet Liquid Clear, Liquid Dark, Frosted Glass, Tinted Glass, Color Glass, OLED Black, Minimal und Custom. Die Vorschau in den Einstellungen verwendet das aktive Dock. **Leistung** steuert die Hintergrundabtastung und den Gaming-Modus. **Animationen** steuert Hover-Effekt, Geschwindigkeit und Zielbildrate.
- **Desktop** organisiert Verknüpfungen in verschiebbaren Glasbereichen. Regeln und manuelle Zuweisungen steuern die Gruppierung. Jeder Bereich besitzt eigene Icongrössen. Eigene Desktop-Iconpakete sind Ordner mit PNG-Dateien, etwa `Editor.png` für `Editor.lnk`. Die Gestaltung erfolgt in Studio. Explorer kann währenddessen weiter seine normalen Icons anzeigen.
- Das Einstellungsfenster bietet 14 durchsuchbare Kategorien. Änderungen werden gespeichert, Pfeiltasten am Zahlenfeld wirken sofort. Der runde Pfeil setzt eine einzelne Option zurück. **Rückgängig** hält bis zu zehn Layoutstände im geöffneten Fenster. Für einzelne übernommene Verwaltungsfunktionen öffnet Studio den erweiterten Dialog.

## Daten, Beenden und Wiederherstellung

| Zweck | Speicherort oder Bedienung |
|---|---|
| Einstellungen, Profile, Logs | `%LOCALAPPDATA%\GlassDesk Studio\` bzw. portabel `StudioData\` neben der EXE |
| Aktives Layout | `settings.ini` und vorherige Generation `settings.ini.bak` |
| Diagnose | **Diagnose → Ordner öffnen**. `studio.log` enthält Laufzeitfehler und Sitzungsereignisse. `Crashes\` enthält lokale Fehlerberichte. |
| Explorer-Wiederherstellung | `%LOCALAPPDATA%\GlassDesk Studio\Shell\` enthält ausstehende Vorzustände pro Sitzung und Windows-Desktop. Installierte und portable Kopien teilen dieses Journal. |
| Desktop retten | **Strg + Alt + X** oder **Diagnose → Desktop wiederherstellen** beendet die Dock- und Leistenintegration und stellt von Studio geänderte Shell-Zustände zurück. |
| Beenden | Über den Infobereich, **Diagnose → Studio beenden** oder `GlassDeskStudio.exe --exit`. |
| Sicherer Start | Bei geschlossenem Studio mit `GlassDeskStudio.exe --safe` starten. Nach einem unerwarteten Prozessende lädt Studio beim nächsten Start die zuletzt gespeicherten Einstellungen ohne Nachfrage. Nur der manuelle Sicherheitsmodus zeigt den Dialog. |
| Ausstehende Wiederherstellung | Bei geschlossenem Studio führt `GlassDeskStudio.exe --recover` die gespeicherten Rückstellungen aus und beendet sich. |

Bei **Neue Einstellungen** verschiebt der sichere Start die bisherigen Einstellungsdateien in einen Unterordner von `Recovery\`. Nach einem harten Prozessabbruch kann der Bericht nur den Sitzungsabbruch dokumentieren. Bei einer unbehandelten verwalteten Exception enthält er zusätzlich den verfügbaren Stacktrace. Berichte werden lokal gespeichert.

Beim MSI-Update öffnet Studio den Installer und beendet sich. Danach Studio wieder über das Startmenü starten. Bei der portablen und einzeln gestarteten EXE ersetzt Studio nur die Programmdatei, behält die vorherige Version als Sicherung und startet neu. Begleitdokumente der portablen Version bleiben dabei unverändert. Für ein manuelles Update Studio beenden und das aktuelle MSI öffnen. Bei der portablen Ausgabe zuerst den Ordner `StudioData` sichern und beim Ersetzen der Programmdateien beibehalten.

Die MSI-Fassung lässt sich unter **Windows-Einstellungen → Apps → Installierte Apps** entfernen. Die Deinstallation beendet Studio, führt die Shell-Wiederherstellung aus und entfernt Programm, Startmenüeintrag und den eigenen Autostarteintrag. Persönliche Profile, Logs und Einstellungen bleiben für eine spätere Installation erhalten. Die portable Version zuerst beenden und danach ihren eigenen Programmordner entfernen. Separat gewählte Widgets können Internetdienste nutzen, etwa Wetter, GitHub oder Kalender-Feeds.

## Bauen und testen

Der Windows-Quellstand enthält `src\`, `assets\`, `edition\` und `build.bat`. Die aktuelle Fassung liegt auf GitHub.

```powershell
git clone https://github.com/TobiasHeri/GlassDeskStudio.git
cd GlassDeskStudio
.\build.bat
.\edition\test.ps1
.\edition\build.ps1 -TestMain UiChecks -TestFile edition/UiChecks.cs
python .\edition\windows-smoke.py
```

Der Compiler liegt unter `%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe`. Die EXE entsteht in `build\`. Python 3 mit Standardbibliothek wird nur für die Windows-Integrationstests und das Zusammenstellen des Downloadpakets benötigt. Den privaten Desktoptest in einer Sitzung ohne laufendes Studio ausführen. Er schaltet den Eingabedesktop nicht um.

```powershell
.\edition\build.ps1 -TestMain Bench -TestFile edition/Bench.cs
.\build\Bench.exe
python .\edition\windows-smoke.py --observe 600
.\edition\package.ps1 -WixBin C:\Tools\wix314
.\edition\installer-test.ps1
.\edition\installer-test.ps1 -Running
```

Für das MSI werden `candle.exe` und `light.exe` aus WiX 3.14 benötigt. Der Installer-Test verwendet temporäre Programm- und Startmenüverzeichnisse und prüft auch die Deinstallation. Er benötigt ein Benutzerkonto ohne bestehende Studio-Installation oder ausstehende Wiederherstellung. Die Option `-Running` startet die installierte EXE auf einem privaten Testdesktop und prüft den geordneten Exit während der Deinstallation.

Nach erfolgreichem MSI-Build erzeugt `edition/downloads.ps1` die öffentlichen Dateien und SHA-256-Prüfsummen. GitHub Actions testet Änderungen auf `main` und veröffentlicht bei einer neuen Versionsnummer automatisch eine neue Ausgabe. Bestehende Downloads derselben Version bleiben erhalten.

## Quellen und Lizenz

Der Windows-Code, das Anwendungsicon, Logo und die Sprachressourcen stammen aus dem MIT-lizenzierten Projekt von Stapc-svg. Die vier Uhrfotos sind zugeschnittene Budgie-Desktop-Hintergründe unter CC0. Die Laufzeit verwendet Framework- und Windows-Systembibliotheken. Die EXE enthält beide Lizenztexte und den Bildnachweis unter **Diagnose → Lizenzen und Bildnachweise**. MSI und portable Ausgabe legen die Lizenzdateien zusätzlich auf dem Datenträger ab. [Originalquellstand](https://github.com/Stapc-svg/GlassDesk/tree/9d92b19) · [MIT](LICENSE) · [Bildnachweis](assets/scenes/CREDITS.md) · [CC0](assets/scenes/LICENSE-CC0.txt)

[Änderungen](CHANGELOG.md) · [Architektur](edition/ARCHITEKTUR.md) · [Quellcodeanalyse und Prioritäten](edition/AUDIT.md) · [Testbericht](edition/TESTBERICHT.md) · [Bekannte Einschränkungen](edition/EINSCHRAENKUNGEN.md)

