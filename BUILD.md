# Kompilacja MouseRunner

Projekt to aplikacja Windows Forms w C#, z docelowym frameworkiem `net8.0-windows`.
Do kompilacji potrzebny jest **Windows 10/11** i **.NET SDK w wersji 8 lub nowszej**.

## 1. Pobierz wymagane narzędzia

| Co | Do czego | Link |
|----|----------|------|
| **.NET 8 SDK** (wymagane) | kompilacja | https://dotnet.microsoft.com/download/dotnet/8.0 (kolumna **SDK**, *Windows → Installers → x64*) |
| Git (opcjonalnie) | pobranie kodu z GitHuba | https://git-scm.com/download/win |
| Visual Studio 2022 Community (opcjonalnie) | edycja i debugowanie w IDE | https://visualstudio.microsoft.com/pl/vs/community/ |
| .NET 8 Desktop Runtime (tylko do uruchamiania) | potrzebny na komputerze docelowym dla wersji *framework* | https://dotnet.microsoft.com/download/dotnet/8.0 (kolumna **.NET Desktop Runtime**, *Windows x64*) |

Wszystkie linki wskazują na oficjalne strony Microsoft i Git, zawsze z najnowszą poprawką danej wersji.

### Instalacja z wiersza poleceń (winget, wbudowany w Windows 10/11)

```powershell
winget install Microsoft.DotNet.SDK.8
```
```powershell
winget install Git.Git
```

Visual Studio z pakietem „Programowanie aplikacji klasycznych .NET”:

```powershell
winget install Microsoft.VisualStudio.2022.Community --override "--add Microsoft.VisualStudio.Workload.ManagedDesktop --includeRecommended --passive"
```

### Instalacja bez uprawnień administratora

Oficjalny skrypt Microsoftu instaluje SDK do profilu użytkownika (`%LOCALAPPDATA%\Microsoft\dotnet`):

```powershell
Invoke-WebRequest https://dot.net/v1/dotnet-install.ps1 -OutFile dotnet-install.ps1; .\dotnet-install.ps1 -Channel 8.0
```

Dokumentacja skryptu: https://learn.microsoft.com/dotnet/core/tools/dotnet-install-script

Sprawdzenie instalacji (powinna pojawić się wersja `8.x.x` lub nowsza):

```powershell
dotnet --list-sdks
```

## 2. Pobierz kod

```powershell
git clone https://github.com/aquarius01/MouseRunner.git
```
```powershell
cd MouseRunner
```

## 3. Skompiluj

### Skrypt (zalecane)

Dwuklik na **`build-dotnet.cmd`** albo w PowerShell:

```powershell
.\build-dotnet.ps1
```

Skrypt sprawdza obecność SDK, a jeśli go brakuje, podaje linki do pobrania. Następnie buduje dwie wersje:

| Wersja | Folder | Rozmiar | Wymagania na komputerze docelowym |
|--------|--------|---------|-----------------------------------|
| **framework** | `publish\win-x64-framework\MouseRunner.exe` | ok. 160 KB | zainstalowany .NET 8 Desktop Runtime |
| **selfcontained** | `publish\win-x64-selfcontained\MouseRunner.exe` | ok. 70 MB, 1 plik | brak, działa od razu |

Parametry:

| Parametr | Wartości | Domyślnie |
|----------|----------|-----------|
| `-Mode` | `framework`, `selfcontained`, `both` | `both` |
| `-Configuration` | `Release`, `Debug` | `Release` |
| `-Runtime` | `win-x64`, `win-arm64`, `win-x86` | `win-x64` |
| `-InstallSdk` | przełącznik: jeśli brak SDK, instaluje je przez winget | wyłączony |

Przykłady:

```powershell
.\build-dotnet.ps1 -Mode selfcontained
```
```powershell
.\build-dotnet.ps1 -Mode framework -Runtime win-arm64
```
```powershell
.\build-dotnet.ps1 -InstallSdk
```

Jeśli PowerShell blokuje uruchamianie skryptów, użyj `build-dotnet.cmd` albo:

```powershell
powershell -ExecutionPolicy Bypass -File .\build-dotnet.ps1
```

### Ręcznie, komendami `dotnet`

```powershell
dotnet build -c Release
```
```powershell
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o publish\single
```

### Visual Studio 2022

1. Otwórz `MouseRunner.sln`.
2. Wybierz **Kompilowanie → Kompiluj rozwiązanie** (Ctrl+Shift+B), a do uruchomienia z debugowaniem naciśnij **F5**.
3. Plik wynikowy: `bin\Debug\net8.0-windows\MouseRunner.exe`.

Gotowy plik `.exe` utworzysz przez prawy klik na projekcie → **Opublikuj…** → Folder.

### Bez .NET SDK (awaryjnie)

`build.ps1` kompiluje kod wbudowanym w Windows kompilatorem .NET Framework 4.8 (`csc.exe`).
Nie wymaga instalowania niczego. Wynik: `bin\MouseRunner.exe`.

## Rozwiązywanie problemów

| Objaw | Rozwiązanie |
|-------|-------------|
| `dotnet` nie jest rozpoznawany | zainstaluj SDK i otwórz **nowe** okno terminala (odświeżenie PATH) |
| `NETSDK1045: The current .NET SDK does not support targeting .NET 8.0` | masz za stare SDK; zainstaluj SDK 8 lub nowsze |
| Program po uruchomieniu prosi o zainstalowanie .NET | użyj wersji *selfcontained* albo zainstaluj .NET 8 Desktop Runtime |
| `MouseRunner już działa` przy kompilacji/uruchamianiu | zamknij działającą kopię (prawy klik na ikonie w zasobniku → Zakończ) |
