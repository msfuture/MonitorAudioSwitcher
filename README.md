# Monitor/Audio Switcher

Kleines WinForms-Tool (.NET 8, Windows 10/11) zum Umschalten zwischen gespeicherten Monitor- und Audio-Setups.

## Bauen

```
dotnet publish -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true
```

Die EXE liegt danach in `bin\Release\net8.0-windows\win-x64\publish\`.

## Benutzung

1. Monitore (an/aus, Anordnung, Auflösung, Hauptbildschirm) und Audioausgabe in Windows wie gewünscht einstellen.
2. Programm starten → **Aktuelles Setup speichern…** → Namen eingeben.
3. Für weitere Setups wiederholen.
4. Zum Wechseln: Programm starten, Profil wählen, **Profil laden** (oder Doppelklick / Enter).
   Das Programm stellt um und beendet sich.

Direkt per Verknüpfung, ohne Auswahlfenster: `MonitorAudioSwitcher.exe "Profilname"`

Profile liegen in `%APPDATA%\MonitorAudioSwitcher\profiles.json`.
