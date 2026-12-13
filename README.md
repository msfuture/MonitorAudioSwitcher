# Monitor/Audio Switcher

Kleines WinForms-Tool (.NET 8, Windows 10/11) zum Umschalten zwischen gespeicherten Monitor- und Audio-Setups.

## Download

Fertige Builds gibt es unter **Releases**:

- `…-self-contained.zip`: läuft ohne installiertes .NET (größer).
- `…-framework-dependent.zip`: klein, benötigt die [.NET 8 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/8.0).

Neues Release: Auf GitHub unter *Releases → Draft a new release* einen Tag wie `v1.2.0` anlegen und veröffentlichen. Der Workflow `.github/workflows/release.yml` baut dann automatisch beide Varianten (Version aus dem Tag) und hängt sie an das Release.

## Bauen

```
dotnet publish -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true
```

Die EXE liegt danach in `bin\Release\net8.0-windows\win-x64\publish\`.

## Benutzung

1. Monitore (an/aus, Anordnung, Auflösung, Hauptbildschirm) und Audioausgabe in Windows wie gewünscht einstellen.
2. Programm starten → **Aktuelles Setup speichern…** → Namen eingeben.
3. Für weitere Setups wiederholen.
4. Zum Wechseln: Programm starten und auf die Kachel des gewünschten Profils klicken.
   Das Programm stellt sofort um und beendet sich.
5. Rechtsklick auf eine Kachel: Profil mit dem aktuellen Setup überschreiben oder löschen.

### Kommandozeile

Profil direkt laden, ohne Auswahlfenster (z.B. für eine Desktop-Verknüpfung oder ein Tastenkürzel):

```
MonitorAudioSwitcher.exe "Profilname"
MonitorAudioSwitcher.exe --profile "Profilname"
```

Groß-/Kleinschreibung spielt keine Rolle. Ist der Name unbekannt, werden die vorhandenen Profile angezeigt.

Profile liegen in `%APPDATA%\MonitorAudioSwitcher\profiles.json`.

## Icon

`Assets/app.ico` enthält alle Windows-Größen (16–256 px) und ist als EXE- und Fenster-Icon hinterlegt. Die Vorlagen liegen als `Assets/icon.svg` (ab 32 px) und `Assets/icon-small.svg` (16–24 px) daneben.
