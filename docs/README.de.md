<p align="center">
  <img src="logo.png" width="96" alt="RyzenGuard-Logo">
</p>

<h1 align="center">RyzenGuard</h1>

<p align="center">
  Hält Leistungsgrenzen, Leistungsmodi und Lüfter deines AMD-Ryzen-Laptops so, wie <b>du</b> sie eingestellt hast.<br>
  Für Laptops, deren Firmware ständig alles zurücksetzt und keine manuellen Einstellungen bietet.
</p>

<p align="center">
  <a href="../README.md">English</a> ·
  <a href="README.ru.md">Русский</a> ·
  <a href="README.uk.md">Українська</a> ·
  <a href="README.pl.md">Polski</a> ·
  <a href="README.bg.md">Български</a> ·
  <a href="README.zh-CN.md">简体中文</a> ·
  <a href="README.es.md">Español</a> ·
  <a href="README.pt-BR.md">Português</a> ·
  <b>Deutsch</b>
</p>
<p align="center"><sub>The <a href="../README.md">English README</a> is the main version. Translations may lag behind it.</sub></p>

<p align="center">
  <img src="dashboard.png" width="820" alt="RyzenGuard-Dashboard">
</p>

## Warum

Viele Gaming-Laptops lassen ihre CPU deutlich heißer laufen als nötig. Tools wie RyzenAdj können die Leistungsgrenzen
senken, aber die Firmware setzt stillschweigend ihre eigenen Werte zurück, sobald du den Modus wechselst, das Ladegerät
einsteckst oder den Laptop aus dem Standby holst. Am Ende stellst du die Limits den ganzen Tag von Hand neu ein.

RyzenGuard sitzt im Tray, liest die Limits alle paar Sekunden aus der CPU zurück und stellt deine wieder her, sobald die
Firmware sie zurücksetzt. Darum herum bietet es die Einstellungen, die manche Laptops einfach nicht anbieten:
Leistungsmodi ohne funktionierendes Fn+Q, Lüftersteuerung, GPU-Optionen und ein Ladelimit für den Akku.

## Funktionen

| | Jeder AMD-Ryzen-Laptop | Lenovo Legion / IdeaPad (zusätzlich) |
|---|---|---|
| CPU-Leistungsgrenzen (STAPM, Fast, Slow) und Temperaturlimit, nach jedem Zurücksetzen wiederhergestellt | ✅ | ✅ |
| Drei Profile (Quiet / Balanced / Performance), jedes mit eigenen Limits | ✅ Windows-Energiemodi | ✅ Lenovo-Modi, wie mit Fn+Q |
| Regeln pro App: Modus wechseln, solange ein Spiel oder eine App läuft | ✅ | ✅ + Lüfter auf Maximum |
| CPU-Temperatur und -Leistung live, 2-Minuten-Diagramm | ✅ | ✅ |
| GPU pro App auswählen | ✅ | ✅ |
| NVIDIA-GPU-Werte und Begrenzung des Kerntakts | ✅ mit NVIDIA-GPU | ✅ |
| GPU-Leistungsgrenze (cTGP + Dynamic Boost), MUX-Schalter (Hybrid / nur dedizierte GPU) | | ✅ |
| Lüfterdrehzahlen, Lüfter auf Maximum, Lüfter-Boost bei Hitze | | ✅ |
| Eigene feste Lüfterdrehzahlen und Lüfterkurve | | 🧪 nur Legion 5 15ACH6H, experimentell |
| Akku: Schonmodus, Schnellladen, eigenes Ladelimit (60–100%) | | ✅ |
| Akkuzustand und Ladezyklen | ✅ | ✅ |

RyzenGuard erkennt, was dein Laptop unterstützt, und blendet alles andere aus.

<p align="center">
  <img src="performance.png" width="410" alt="Leistungsmodi">
  <img src="gpu.png" width="410" alt="GPU-Seite">
  <img src="fans.png" width="410" alt="Lüfter-Seite">
  <img src="battery.png" width="410" alt="Akku-Seite">
</p>

## Unterstützte Hardware

- **CPU:** AMD-Ryzen-Mobilprozessoren, die von [RyzenAdj 0.19](https://github.com/FlyGoat/RyzenAdj) unterstützt werden:
  Ryzen 2000/3000 (Raven Ridge, Picasso), 4000 (Renoir), 5000 (Lucienne, Cezanne), 6000 (Rembrandt), 7020
  (Mendocino), 7040 (Phoenix), 8040 (Hawk Point), 7045 (Dragon Range), Ryzen AI 300 (Strix Point, Krackan Point),
  Ryzen AI Max (Strix Halo), 9000HX (Fire Range).
  Intel-CPUs werden nicht unterstützt.
- **Betriebssystem:** Windows 10 oder 11, 64-Bit. .NET Framework 4.8 ist bereits Teil von Windows.
- **GPU-Funktionen:** jede NVIDIA-GPU mit aktuellem Treiber. Mit AMD- und Intel-GPUs funktioniert die GPU-Auswahl pro
  App trotzdem.
- **Lenovo-Funktionen:** Lenovo-Laptops mit den Legion-/IdeaPad-Firmware-Schnittstellen (denen, die Lenovo Vantage
  nutzt).

### Getestet auf

| Laptop | CPU | GPU | Status |
|---|---|---|---|
| Lenovo Legion 5 15ACH6H (82JU), BIOS GKCN65WW | Ryzen 7 5800H | RTX 3060 Laptop | Alles, einschließlich der experimentellen Lüftersteuerung |

Läuft es bei dir auf einem anderen Laptop? Bitte eröffne ein Issue mit deinem Modell und dem, was funktioniert, damit
es auf diese Liste kommt.

## Installation

1. Lade die neueste `RyzenGuard-x.y.z.zip` unter [Releases](https://github.com/vadym-star/RyzenGuard/releases) herunter.
2. Entpacke sie in einen Ordner, den du behältst, zum Beispiel `C:\Tools\RyzenGuard`. Lass alle Dateien zusammen: Die
   Treiber müssen neben `RyzenGuard.exe` liegen.
3. Starte `RyzenGuard.exe` und bestätige die Administratorabfrage. RyzenGuard braucht Administratorrechte, um mit der
   CPU zu kommunizieren.
4. Schalte unter **Settings** (Einstellungen) **Launch with Windows** (Mit Windows starten) ein. Das Programm startet
   dann versteckt im Tray, mit Administratorrechten und ohne Abfrage.

### Erster Start

An deinem Laptop ändert sich nichts, bis du es willst. Beim ersten Start liest RyzenGuard die Limits aus, die dein
Laptop bereits verwendet, und zeigt sie als Startwerte jedes Profils an. Ändere sie im **Dashboard** oder unter
**Performance** (Leistung) und drücke **Apply** (Übernehmen). Ab diesem Moment hält RyzenGuard deine Limits.

Ein vernünftiger Startpunkt für einen 45-W-Gaming-Laptop, der zu heiß wird: **25–30 W** Dauerleistung, gleich viel für
den Boost und ein **Temperaturlimit von 83–88 °C**. Weniger Leistung heißt kühlerer, leiserer Laptop; oberhalb von etwa
35 W werden die meisten Laptops nur heißer, aber nicht schneller.

## Sicherheit

- **Limits sind nicht dauerhaft.** Alles, was RyzenGuard einstellt, ist nach einem Neustart oder beim Beenden des
  Programms weg. Wenn sich etwas falsch anfühlt, beende RyzenGuard und starte den Laptop neu.
- **Temperaturlimits.** AMD spezifiziert diese CPUs für bis zu 95–105 °C. Ein niedrigeres Limit ist immer sicher; es
  über den Werkswert deines Laptops zu setzen, ist deine eigene Entscheidung.
- **WinRing0-Treiber.** RyzenAdj spricht über den WinRing0-Treiber mit der CPU, der eine bekannte Sicherheitslücke hat
  (CVE-2020-14979). Manche Virenscanner, auf einigen Systemen auch Microsoft Defender, stufen ihn als Hacktool ein.
  Viele Tuning-Tools verwenden denselben Treiber. Lies [THIRD-PARTY-NOTICES.md](../THIRD-PARTY-NOTICES.md), bevor du
  dich entscheidest.
- **Die experimentelle Lüftersteuerung** schreibt direkt in den Embedded Controller des Laptops. Die Registerbelegung
  ist nur für das Legion 5 15ACH6H bekannt, daher erscheint die Option auf anderen Modellen gar nicht erst, und auf
  diesem Modell bleibt sie aus, bis du sie in Settings einschaltest. Manuelle Lüftermodi haben einen Überhitzungsschutz:
  Über 92 °C an der CPU oder 90 °C an der GPU laufen die Lüfter auf Maximum. Auf dem Testlaptop hat wiederholtes Ändern
  von Lüfter- und GPU-Einstellungen unter voller Spielelast einmal einen harten Reset ausgelöst. Experimentiere nicht
  mitten in einem Spiel, das dir wichtig ist, mit den Lüftereinstellungen.

## Aus dem Quellcode bauen

Du brauchst das [.NET SDK](https://dotnet.microsoft.com/download) (6.0 oder neuer) unter Windows.

```powershell
git clone https://github.com/vadym-star/RyzenGuard.git
cd RyzenGuard
powershell -ExecutionPolicy Bypass -File build.ps1
```

`build.ps1` lädt RyzenAdj aus dem offiziellen Release herunter, baut die App und legt einen fertigen Ordner und eine
Zip-Datei in `dist\` ab.

Für Arbeit an der Oberfläche ohne Administratorrechte oder passende Hardware: `dotnet build src -c Preview`, danach
rendert `src\bin\Preview\net48\RyzenGuard.exe --snapshot <folder>` jede Seite mit Demodaten als PNG
(füge `--generic` hinzu für einen Laptop ohne Lenovo-Funktionen).

## So funktioniert es

- **CPU-Limits** über `libryzenadj.dll` (P/Invoke). Ein Timer liest die Power-Tabelle alle paar Sekunden zurück und
  wendet deine Werte erneut an, wenn sie abweichen; ein Wechsel des Energiezustands (Ladegerät, Standby) löst sofort
  eine Prüfung aus.
- **Lenovo-Modi, Lüfter, GPU-Leistung, MUX** über Lenovos WMI-Klassen in `root\WMI` (`LENOVO_GAMEZONE_DATA`,
  `LENOVO_FAN_METHOD`, `LENOVO_GPU_METHOD`). Volle Lüfterdrehzahl und eigene GPU-Leistung funktionieren nur in Lenovos
  Custom-Modus, daher wechselt RyzenGuard bei Bedarf dorthin und behält deine CPU-Limits bei.
- **Akku** über Lenovos Treiber `\\.\EnergyDrv`. Das eigene Ladelimit ist der Schonmodus, der bei deinem Prozentwert
  umgeschaltet wird.
- **Andere Laptops:** Die Leistungsmodi nutzen den Windows-Energiemodus-Regler, die Temperaturen kommen von der CPU und
  aus NVML.
- **Oberfläche** in WPF auf .NET Framework 4.8. Das Fenster wird beim Schließen in den Tray zerstört, daher braucht
  RyzenGuard im Hintergrund etwa 0.3% eines CPU-Kerns und rund 12 MB Arbeitsspeicher.

## Mitmachen

Pull Requests und Forks sind willkommen, besonders:

- Unterstützung für weitere Laptops (andere Lenovo-Generationen, ASUS, HP, MSI);
- Lüftercontroller-Belegungen für weitere Modelle, mit einer Möglichkeit, sie sicher zu überprüfen;
- Übersetzungen der App selbst.

Wenn du Unterstützung für ein Modell hinzufügst, beschreibe bitte, wie du es getestet hast.

## Lizenz

[GPL-3.0](../LICENSE). Komponenten von Drittanbietern und Danksagungen: [THIRD-PARTY-NOTICES.md](../THIRD-PARTY-NOTICES.md).

RyzenGuard steht in keiner Verbindung zu AMD, Lenovo oder NVIDIA. Nutzung auf eigene Gefahr.
