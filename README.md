# MouseRunner 🐭

Mały program dla Windows (C#, .NET 8, WinForms), który działa w tle w zasobniku systemowym i utrzymuje status
**„Dostępny”** w MS Teams, Slacku i podobnych aplikacjach.

Gdy przez ustalony czas nie ruszasz myszką ani nie piszesz na klawiaturze, program przesuwa kursor o 1 piksel
i od razu z powrotem. Tego ruchu nie widać, ale Windows (a za nim Teams) rejestruje aktywność.
Dopóki sam pracujesz, program nic nie robi.

## Funkcje
- Ikona w zasobniku w formie **biegnącej myszki** (animowana, gdy program jest aktywny; szara, gdy wstrzymany)
- Ruch tylko przy bezczynności, z progiem do wyboru: 30 s / 1 min / 2 min / 4 min
- Opcjonalna blokada wygaszacza ekranu i uśpienia systemu
- Autostart z Windows (bez uprawnień administratora, wpis w `HKCU\...\Run`)
- Zapamiętywanie ustawień (`HKCU\Software\MouseRunner`)
- Ochrona przed uruchomieniem drugiej kopii programu
- Brak zależności zewnętrznych, mały plik wykonywalny

## Obsługa
- **Lewy klik** na ikonie: włącz / wstrzymaj
- **Prawy klik**: menu z ustawieniami i opcją „Zakończ”

## Jak to działa
- `GetLastInputInfo` sprawdza, jak długo w systemie nie było aktywności użytkownika
- `SendInput` wysyła względny ruch myszy o +1 px i −1 px, co zeruje licznik bezczynności
- `SetThreadExecutionState` zapobiega uśpieniu komputera i wygaszaniu ekranu

## Budowanie
Wymagany Windows i [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0).

```powershell
dotnet publish -c Release -o publish\net8
```

Lub w **Visual Studio 2022**: otwórz `MouseRunner.sln` i wybierz Kompilowanie → Kompiluj rozwiązanie (Ctrl+Shift+B).

Bez SDK, wbudowanym w Windows kompilatorem .NET Framework 4.8:

```powershell
.\build.ps1
```

## Struktura
| Plik | Opis |
|------|------|
| `Program.cs` | punkt wejścia, ochrona przed drugą kopią programu |
| `TrayContext.cs` | ikona w zasobniku, menu, zegary, ustawienia, autostart |
| `Native.cs` | wywołania WinAPI: bezczynność, ruch myszy, blokada uśpienia |
| `IconFactory.cs` | rysowanie animowanej ikony myszki i eksport `app.ico` |

## Uwaga
Przed użyciem sprawdź, czy zasady w Twojej firmie dopuszczają takie narzędzia.
