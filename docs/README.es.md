<p align="center">
  <img src="logo.png" width="96" alt="Logo de RyzenGuard">
</p>

<h1 align="center">RyzenGuard</h1>

<p align="center">
  Mantiene los límites de potencia, los modos de rendimiento y los ventiladores de tu portátil AMD Ryzen tal como <b>tú</b> los configuraste.<br>
  Para portátiles cuyo firmware lo restablece todo una y otra vez y no te da ningún control manual.
</p>

<p align="center">
  <a href="../README.md">English</a> ·
  <a href="README.ru.md">Русский</a> ·
  <a href="README.uk.md">Українська</a> ·
  <a href="README.pl.md">Polski</a> ·
  <a href="README.bg.md">Български</a> ·
  <a href="README.zh-CN.md">简体中文</a> ·
  <b>Español</b> ·
  <a href="README.pt-BR.md">Português</a> ·
  <a href="README.de.md">Deutsch</a>
</p>
<p align="center"><sub>The <a href="../README.md">English README</a> is the main version. Translations may lag behind it.</sub></p>

<p align="center">
  <img src="dashboard.png" width="820" alt="Panel principal de RyzenGuard">
</p>

## Por qué

Muchos portátiles gaming hacen funcionar la CPU mucho más caliente de lo necesario. Herramientas como RyzenAdj pueden
bajar los límites de potencia, pero el firmware vuelve a poner sus propios valores en silencio cada vez que cambias de
modo, conectas el cargador o despiertas el portátil. Acabas reaplicando los límites a mano todo el día.

RyzenGuard se queda en la bandeja del sistema, lee los límites de la CPU cada pocos segundos y restaura los tuyos en
cuanto el firmware los restablece. Además, añade los controles que algunos portátiles simplemente no ofrecen: modos de
rendimiento sin depender de un Fn+Q que funcione, control de ventiladores, opciones de GPU y un límite de carga de batería.

## Funciones

| | Cualquier portátil AMD Ryzen | Lenovo Legion / IdeaPad (extra) |
|---|---|---|
| Límites de potencia de la CPU (STAPM, Fast, Slow) y límite de temperatura, restaurados tras cada reinicio del firmware | ✅ | ✅ |
| Tres perfiles (Quiet / Balanced / Performance), cada uno con sus propios límites | ✅ Modos de energía de Windows | ✅ Modos de Lenovo, igual que Fn+Q |
| Reglas por aplicación: cambia de modo mientras se ejecuta un juego o una aplicación | ✅ | ✅ + ventiladores al máximo |
| Temperatura y potencia de la CPU en vivo, gráfico de 2 minutos | ✅ | ✅ |
| Elige qué GPU usa cada aplicación | ✅ | ✅ |
| Estadísticas de la GPU NVIDIA y límite de frecuencia del núcleo | ✅ con una GPU NVIDIA | ✅ |
| Límite de potencia de la GPU (cTGP + Dynamic Boost), conmutador MUX (híbrido / solo dedicada) | | ✅ |
| Velocidad de los ventiladores, ventiladores al máximo, más ventilación cuando hace calor | | ✅ |
| Tus propias velocidades fijas y curva de ventiladores | | 🧪 Solo Legion 5 15ACH6H, experimental |
| Batería: modo de conservación, carga rápida, límite de carga personalizado (60–100%) | | ✅ |
| Salud de la batería y ciclos de carga | ✅ | ✅ |

RyzenGuard detecta lo que admite tu portátil y oculta todo lo demás.

<p align="center">
  <img src="performance.png" width="410" alt="Modos de rendimiento">
  <img src="gpu.png" width="410" alt="Página de GPU">
  <img src="fans.png" width="410" alt="Página de ventiladores">
  <img src="battery.png" width="410" alt="Página de batería">
</p>

## Hardware compatible

- **CPU:** procesadores móviles AMD Ryzen compatibles con [RyzenAdj 0.19](https://github.com/FlyGoat/RyzenAdj):
  Ryzen 2000/3000 (Raven Ridge, Picasso), 4000 (Renoir), 5000 (Lucienne, Cezanne), 6000 (Rembrandt), 7020
  (Mendocino), 7040 (Phoenix), 8040 (Hawk Point), 7045 (Dragon Range), Ryzen AI 300 (Strix Point, Krackan Point),
  Ryzen AI Max (Strix Halo), 9000HX (Fire Range).
  Las CPU Intel no son compatibles.
- **Sistema operativo:** Windows 10 u 11, 64 bits. .NET Framework 4.8 ya viene incluido en Windows.
- **Funciones de GPU:** cualquier GPU NVIDIA con un controlador actualizado. Las GPU AMD e Intel siguen funcionando para
  elegir la GPU por aplicación.
- **Funciones de Lenovo:** portátiles Lenovo que tienen las interfaces de firmware de Legion / IdeaPad (las que usa
  Lenovo Vantage).

### Probado en

| Portátil | CPU | GPU | Estado |
|---|---|---|---|
| Lenovo Legion 5 15ACH6H (82JU), BIOS GKCN65WW | Ryzen 7 5800H | RTX 3060 Laptop | Todo, incluido el control experimental de ventiladores |

¿Lo tienes funcionando en otro portátil? Abre un issue con tu modelo y lo que funciona, para poder añadirlo a esta lista.

## Instalación

1. Descarga el último `RyzenGuard-x.y.z.zip` desde [Releases](https://github.com/vadym-star/RyzenGuard/releases).
2. Descomprímelo en una carpeta que vayas a conservar, por ejemplo `C:\Tools\RyzenGuard`. Mantén todos los archivos
   juntos: los controladores deben estar junto a `RyzenGuard.exe`.
3. Ejecuta `RyzenGuard.exe` y acepta la solicitud de administrador. RyzenGuard necesita permisos de administrador para
   comunicarse con la CPU.
4. En **Settings** (Ajustes), activa **Launch with Windows** (Iniciar con Windows). Se iniciará oculto en la bandeja, con
   permisos de administrador y sin ninguna solicitud.

### Primer inicio

Nada cambia en tu portátil hasta que tú lo decidas. En el primer inicio, RyzenGuard lee los límites que tu portátil ya
usa y los muestra como valores iniciales de cada perfil. Cámbialos en el Dashboard (panel principal) o en Performance
(Rendimiento) y pulsa **Apply** (Aplicar). A partir de ese momento mantiene tus límites.

Un buen punto de partida para un portátil gaming de 45 W que se calienta demasiado: **25–30 W** sostenidos, lo mismo para
el boost, y un **límite de temperatura de 83–88 °C**. Menos potencia significa un portátil más fresco y silencioso; por
encima de unos 35 W, la mayoría de los portátiles solo se calientan más sin ir más rápido.

## Seguridad

- **Los límites no son permanentes.** Todo lo que configura RyzenGuard desaparece tras reiniciar o al cerrarlo. Si algo
  no va bien, cierra RyzenGuard y reinicia el portátil.
- **Límites de temperatura.** AMD especifica estas CPU para hasta 95–105 °C. Bajar el límite siempre es seguro; subirlo
  por encima del valor de fábrica de tu portátil es decisión tuya.
- **Controlador WinRing0.** RyzenAdj se comunica con la CPU a través del controlador WinRing0, que tiene una
  vulnerabilidad conocida (CVE-2020-14979). Algunos antivirus, incluido Microsoft Defender en algunos sistemas, lo marcan
  como herramienta de hacking. Muchas herramientas de ajuste usan el mismo controlador. Lee
  [THIRD-PARTY-NOTICES.md](../THIRD-PARTY-NOTICES.md) antes de decidir.
- **El control experimental de ventiladores** escribe directamente en el controlador embebido (EC) del portátil. El mapa
  de registros solo se conoce para el Legion 5 15ACH6H, así que la opción ni siquiera aparece en otros modelos, y en ese
  modelo está desactivada hasta que la actives en Settings. Los modos manuales de ventilador tienen una protección contra
  sobrecalentamiento: por encima de 92 °C en la CPU o 90 °C en la GPU, los ventiladores pasan al máximo. En el portátil de
  pruebas, cambiar repetidamente los ajustes de ventiladores y GPU con el juego a plena carga provocó una vez un reinicio
  forzado. No experimentes con los ajustes de ventiladores en mitad de una partida que te importe.

## Compilar desde el código fuente

Necesitas el [.NET SDK](https://dotnet.microsoft.com/download) (6.0 o posterior) en Windows.

```powershell
git clone https://github.com/vadym-star/RyzenGuard.git
cd RyzenGuard
powershell -ExecutionPolicy Bypass -File build.ps1
```

`build.ps1` descarga RyzenAdj desde su release oficial, compila la aplicación y deja una carpeta lista y un zip en `dist\`.

Para trabajar en la interfaz sin permisos de administrador ni hardware: `dotnet build src -c Preview` y después
`src\bin\Preview\net48\RyzenGuard.exe --snapshot <folder>` renderiza cada página a PNG con datos de demostración
(añade `--generic` para un portátil sin funciones de Lenovo).

## Cómo funciona

- **Límites de la CPU** mediante `libryzenadj.dll` (P/Invoke). Un temporizador lee la tabla de potencia cada pocos
  segundos y vuelve a aplicar tus valores si difieren; un cambio en el estado de energía (cargador, suspensión) provoca
  una comprobación inmediata.
- **Modos de Lenovo, ventiladores, potencia de la GPU y MUX** mediante las clases WMI de Lenovo en `root\WMI`
  (`LENOVO_GAMEZONE_DATA`, `LENOVO_FAN_METHOD`, `LENOVO_GPU_METHOD`). La velocidad máxima de los ventiladores y la
  potencia personalizada de la GPU solo funcionan en el Custom mode (modo personalizado) de Lenovo, así que RyzenGuard
  cambia a él cuando hace falta y mantiene tus límites de CPU.
- **Batería** mediante el controlador `\\.\EnergyDrv` de Lenovo. El límite personalizado es el modo de conservación
  activándose y desactivándose en tu porcentaje.
- **Otros portátiles:** los modos de rendimiento usan el control deslizante de modo de energía de Windows; las
  temperaturas vienen de la CPU y de NVML.
- **Interfaz** en WPF sobre .NET Framework 4.8. La ventana se destruye al cerrarla a la bandeja, así que en segundo plano
  RyzenGuard usa alrededor del 0,3% de un núcleo de CPU y unos 12 MB de memoria.

## Contribuir

Los pull requests y los forks son bienvenidos, sobre todo:

- compatibilidad con más portátiles (otras generaciones de Lenovo, ASUS, HP, MSI);
- mapas del controlador de ventiladores para más modelos, con una forma de verificarlos de manera segura;
- traducciones de la propia aplicación.

Si añades compatibilidad con un modelo, explica cómo lo probaste.

## Licencia

[GPL-3.0](../LICENSE). Componentes de terceros y créditos: [THIRD-PARTY-NOTICES.md](../THIRD-PARTY-NOTICES.md).

RyzenGuard no está afiliado a AMD, Lenovo ni NVIDIA. Úsalo bajo tu propia responsabilidad.
