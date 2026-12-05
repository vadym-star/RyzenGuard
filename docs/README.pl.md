<p align="center">
  <img src="logo.png" width="96" alt="Logo RyzenGuard">
</p>

<h1 align="center">RyzenGuard</h1>

<p align="center">
  Utrzymuje limity mocy, tryby wydajności i wentylatory twojego laptopa z AMD Ryzen dokładnie tak, jak <b>ty</b> je ustawisz.<br>
  Dla laptopów, których firmware ciągle wszystko resetuje i nie daje żadnych ręcznych ustawień.
</p>

<p align="center">
  <a href="../README.md">English</a> ·
  <a href="README.ru.md">Русский</a> ·
  <a href="README.uk.md">Українська</a> ·
  <b>Polski</b> ·
  <a href="README.bg.md">Български</a> ·
  <a href="README.zh-CN.md">简体中文</a> ·
  <a href="README.es.md">Español</a> ·
  <a href="README.pt-BR.md">Português</a> ·
  <a href="README.de.md">Deutsch</a>
</p>
<p align="center"><sub>The <a href="../README.md">English README</a> is the main version. Translations may lag behind it.</sub></p>

<p align="center">
  <img src="dashboard.png" width="820" alt="Panel główny RyzenGuard">
</p>

## Dlaczego

Wiele laptopów do gier pozwala procesorowi grzać się znacznie bardziej, niż to konieczne. Narzędzia takie jak RyzenAdj
potrafią obniżyć limity mocy, ale firmware po cichu przywraca własne wartości za każdym razem, gdy zmieniasz tryb,
podłączasz ładowarkę albo wybudzasz laptopa. W efekcie przez cały dzień ustawiasz limity od nowa ręcznie.

RyzenGuard siedzi w zasobniku systemowym, co kilka sekund odczytuje limity z procesora i przywraca twoje w chwili, gdy
firmware je zresetuje. Do tego dodaje ustawienia, których niektóre laptopy po prostu nie udostępniają: tryby wydajności
bez działającego Fn+Q, sterowanie wentylatorami, opcje GPU i limit ładowania baterii.

## Funkcje

| | Każdy laptop z AMD Ryzen | Lenovo Legion / IdeaPad (dodatkowo) |
|---|---|---|
| Limity mocy CPU (STAPM, Fast, Slow) i limit temperatury, przywracane po każdym resecie | ✅ | ✅ |
| Trzy profile (Quiet / Balanced / Performance – cichy / zrównoważony / wydajny), każdy z własnymi limitami | ✅ tryby zasilania Windows | ✅ tryby Lenovo, te same co Fn+Q |
| Reguły dla aplikacji: zmiana trybu, gdy działa gra lub aplikacja | ✅ | ✅ + wentylatory na maksimum |
| Temperatura i moc CPU na żywo, wykres z 2 minut | ✅ | ✅ |
| Wybór GPU dla każdej aplikacji | ✅ | ✅ |
| Statystyki GPU NVIDIA i limit taktowania rdzenia | ✅ z GPU NVIDIA | ✅ |
| Limit mocy GPU (cTGP + Dynamic Boost), przełącznik MUX (hybrydowy / tylko dedykowany GPU) | | ✅ |
| Prędkości wentylatorów, wentylatory na maksimum, mocniejsze chłodzenie przy wysokiej temperaturze | | ✅ |
| Własne stałe prędkości wentylatorów i krzywa wentylatorów | | 🧪 tylko Legion 5 15ACH6H, eksperymentalnie |
| Bateria: tryb oszczędzania (conservation), szybkie ładowanie, własny limit ładowania (60–100%) | | ✅ |
| Kondycja baterii i cykle ładowania | ✅ | ✅ |

RyzenGuard wykrywa, co obsługuje twój laptop, i ukrywa całą resztę.

<p align="center">
  <img src="performance.png" width="410" alt="Tryby wydajności">
  <img src="gpu.png" width="410" alt="Strona GPU">
  <img src="fans.png" width="410" alt="Strona wentylatorów">
  <img src="battery.png" width="410" alt="Strona baterii">
</p>

## Obsługiwany sprzęt

- **CPU:** mobilne procesory AMD Ryzen obsługiwane przez [RyzenAdj 0.19](https://github.com/FlyGoat/RyzenAdj):
  Ryzen 2000/3000 (Raven Ridge, Picasso), 4000 (Renoir), 5000 (Lucienne, Cezanne), 6000 (Rembrandt), 7020
  (Mendocino), 7040 (Phoenix), 8040 (Hawk Point), 7045 (Dragon Range), Ryzen AI 300 (Strix Point, Krackan Point),
  Ryzen AI Max (Strix Halo), 9000HX (Fire Range).
  Procesory Intel nie są obsługiwane.
- **System:** Windows 10 lub 11, 64-bitowy. .NET Framework 4.8 jest już częścią systemu Windows.
- **Funkcje GPU:** dowolny GPU NVIDIA z aktualnym sterownikiem. Z GPU AMD i Intel wybór GPU dla poszczególnych
  aplikacji nadal działa.
- **Funkcje Lenovo:** laptopy Lenovo, które mają interfejsy firmware Legion / IdeaPad (te, z których korzysta Lenovo
  Vantage).

### Przetestowano na

| Laptop | CPU | GPU | Status |
|---|---|---|---|
| Lenovo Legion 5 15ACH6H (82JU), BIOS GKCN65WW | Ryzen 7 5800H | RTX 3060 Laptop | Wszystko, łącznie z eksperymentalnym sterowaniem wentylatorami |

Program działa u ciebie na innym laptopie? Otwórz issue z nazwą modelu i opisem tego, co działa, żeby laptop trafił na
tę listę.

## Instalacja

1. Pobierz najnowszy plik `RyzenGuard-x.y.z.zip` z [Releases](https://github.com/vadym-star/RyzenGuard/releases).
2. Rozpakuj go do folderu, który zostawisz na stałe, na przykład `C:\Tools\RyzenGuard`. Trzymaj wszystkie pliki razem:
   sterowniki muszą leżeć obok `RyzenGuard.exe`.
3. Uruchom `RyzenGuard.exe` i zaakceptuj monit o uprawnienia administratora. RyzenGuard potrzebuje uprawnień
   administratora, żeby komunikować się z procesorem.
4. W **Settings** (Ustawienia) włącz **Launch with Windows** (Uruchamiaj z systemem Windows). Program będzie wtedy
   startował ukryty w zasobniku, z uprawnieniami administratora i bez monitu.

### Pierwsze uruchomienie

Na twoim laptopie nic się nie zmieni, dopóki sam o tym nie zdecydujesz. Przy pierwszym starcie RyzenGuard odczytuje
limity, których twój laptop już używa, i pokazuje je jako wartości początkowe każdego profilu. Zmień je na stronie
**Dashboard** (panel główny) lub w **Performance** (Wydajność) i naciśnij **Apply** (Zastosuj). Od tej chwili program
pilnuje twoich limitów.

Rozsądny punkt wyjścia dla 45-watowego laptopa do gier, który za bardzo się grzeje: **25–30 W** mocy ciągłej, tyle samo
dla boostu i **limit temperatury 83–88 °C**. Mniejsza moc oznacza chłodniejszy i cichszy laptop; powyżej około 35 W
większość laptopów tylko bardziej się nagrzewa, nie stając się szybsza.

## Bezpieczeństwo

- **Limity nie są trwałe.** Wszystko, co ustawia RyzenGuard, znika po restarcie lub po zamknięciu programu. Jeśli coś
  wydaje się nie tak, zamknij RyzenGuard i uruchom laptopa ponownie.
- **Limity temperatury.** AMD dopuszcza dla tych procesorów do 95–105 °C. Ustawienie niższego limitu jest zawsze
  bezpieczne; ustawienie go powyżej wartości fabrycznej twojego laptopa to twoja własna decyzja.
- **Sterownik WinRing0.** RyzenAdj komunikuje się z procesorem przez sterownik WinRing0, który ma znaną podatność
  (CVE-2020-14979). Niektóre programy antywirusowe, w tym na części systemów Microsoft Defender, oznaczają go jako
  narzędzie hakerskie. Ten sam sterownik wykorzystuje wiele narzędzi do tuningu. Przeczytaj
  [THIRD-PARTY-NOTICES.md](../THIRD-PARTY-NOTICES.md), zanim podejmiesz decyzję.
- **Eksperymentalne sterowanie wentylatorami** zapisuje dane bezpośrednio do kontrolera wbudowanego (embedded
  controller) laptopa. Mapa rejestrów jest znana tylko dla Legion 5 15ACH6H, więc na innych modelach ta opcja w ogóle
  się nie pojawia, a na tym modelu jest wyłączona, dopóki nie włączysz jej w Settings. Ręczne tryby wentylatorów mają
  zabezpieczenie przed przegrzaniem: powyżej 92 °C na CPU lub 90 °C na GPU wentylatory przechodzą na maksimum. Na
  laptopie testowym wielokrotna zmiana ustawień wentylatorów i GPU pod pełnym obciążeniem w grze raz spowodowała twardy
  reset. Nie eksperymentuj z ustawieniami wentylatorów w środku gry, na której ci zależy.

## Budowanie ze źródeł

Potrzebujesz [.NET SDK](https://dotnet.microsoft.com/download) (6.0 lub nowszego) w systemie Windows.

```powershell
git clone https://github.com/vadym-star/RyzenGuard.git
cd RyzenGuard
powershell -ExecutionPolicy Bypass -File build.ps1
```

`build.ps1` pobiera RyzenAdj z jego oficjalnego wydania, buduje aplikację i umieszcza gotowy folder oraz archiwum zip
w `dist\`.

Do pracy nad interfejsem bez uprawnień administratora i bez odpowiedniego sprzętu: `dotnet build src -c Preview`, a
potem `src\bin\Preview\net48\RyzenGuard.exe --snapshot <folder>` renderuje każdą stronę do PNG z danymi
demonstracyjnymi (dodaj `--generic` dla laptopa bez funkcji Lenovo).

## Jak to działa

- **Limity CPU** przez `libryzenadj.dll` (P/Invoke). Timer co kilka sekund odczytuje tabelę zasilania (power table) i
  ponownie stosuje twoje wartości, jeśli się różnią; zmiana stanu zasilania (ładowarka, uśpienie) wywołuje
  natychmiastowe sprawdzenie.
- **Tryby Lenovo, wentylatory, moc GPU, MUX** przez klasy WMI Lenovo w `root\WMI` (`LENOVO_GAMEZONE_DATA`,
  `LENOVO_FAN_METHOD`, `LENOVO_GPU_METHOD`). Pełna prędkość wentylatorów i własna moc GPU działają tylko w trybie
  Custom (niestandardowym) Lenovo, więc RyzenGuard w razie potrzeby się na niego przełącza i zachowuje twoje limity CPU.
- **Bateria** przez sterownik Lenovo `\\.\EnergyDrv`. Własny limit to tryb oszczędzania włączany i wyłączany przy
  wybranym przez ciebie procencie.
- **Inne laptopy:** tryby wydajności korzystają z suwaka trybu zasilania Windows, a temperatury pochodzą z CPU i NVML.
- **Interfejs** w WPF na .NET Framework 4.8. Okno jest niszczone, gdy zamykasz je do zasobnika, więc w tle RyzenGuard
  zużywa około 0.3% jednego rdzenia CPU i około 12 MB pamięci.

## Współtworzenie

Pull requesty i forki są mile widziane, zwłaszcza:

- obsługa kolejnych laptopów (inne generacje Lenovo, ASUS, HP, MSI);
- mapy kontrolera wentylatorów dla kolejnych modeli, wraz ze sposobem na ich bezpieczną weryfikację;
- tłumaczenia samej aplikacji.

Jeśli dodajesz obsługę jakiegoś modelu, opisz, jak go testowałeś.

## Licencja

[GPL-3.0](../LICENSE). Komponenty zewnętrzne i podziękowania: [THIRD-PARTY-NOTICES.md](../THIRD-PARTY-NOTICES.md).

RyzenGuard nie jest powiązany z AMD, Lenovo ani NVIDIA. Używasz go na własne ryzyko.
