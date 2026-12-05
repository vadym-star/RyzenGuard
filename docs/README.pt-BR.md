<p align="center">
  <img src="logo.png" width="96" alt="Logo do RyzenGuard">
</p>

<h1 align="center">RyzenGuard</h1>

<p align="center">
  Mantém os limites de potência, os modos de desempenho e as ventoinhas do seu notebook AMD Ryzen do jeito que <b>você</b> configurou.<br>
  Para notebooks cujo firmware vive resetando tudo e não oferece nenhum controle manual.
</p>

<p align="center">
  <a href="../README.md">English</a> ·
  <a href="README.ru.md">Русский</a> ·
  <a href="README.uk.md">Українська</a> ·
  <a href="README.pl.md">Polski</a> ·
  <a href="README.bg.md">Български</a> ·
  <a href="README.zh-CN.md">简体中文</a> ·
  <a href="README.es.md">Español</a> ·
  <b>Português</b> ·
  <a href="README.de.md">Deutsch</a>
</p>
<p align="center"><sub>The <a href="../README.md">English README</a> is the main version. Translations may lag behind it.</sub></p>

<p align="center">
  <img src="dashboard.png" width="820" alt="Painel do RyzenGuard">
</p>

## Por quê

Muitos notebooks gamer deixam a CPU bem mais quente do que precisa. Ferramentas como o RyzenAdj conseguem baixar os
limites de potência, mas o firmware recoloca os próprios valores sem avisar toda vez que você troca de modo, liga o
carregador ou tira o notebook da suspensão. No fim, você passa o dia reaplicando os limites na mão.

O RyzenGuard fica na bandeja do sistema, lê os limites da CPU a cada poucos segundos e restaura os seus assim que o
firmware os reseta. Além disso, ele adiciona os controles que alguns notebooks simplesmente não oferecem: modos de
desempenho sem depender de um Fn+Q funcionando, controle das ventoinhas, opções de GPU e limite de carga da bateria.

## Recursos

| | Qualquer notebook AMD Ryzen | Lenovo Legion / IdeaPad (extra) |
|---|---|---|
| Limites de potência da CPU (STAPM, Fast, Slow) e limite de temperatura, restaurados após cada reset | ✅ | ✅ |
| Três perfis (Quiet / Balanced / Performance), cada um com seus próprios limites | ✅ Modos de energia do Windows | ✅ Modos da Lenovo, os mesmos do Fn+Q |
| Regras por aplicativo: troca de modo enquanto um jogo ou app está rodando | ✅ | ✅ + ventoinhas no máximo |
| Temperatura e potência da CPU em tempo real, gráfico de 2 minutos | ✅ | ✅ |
| Escolha qual GPU cada aplicativo usa | ✅ | ✅ |
| Estatísticas da GPU NVIDIA e limite de clock do núcleo | ✅ com uma GPU NVIDIA | ✅ |
| Limite de potência da GPU (cTGP + Dynamic Boost), chave MUX (híbrido / somente dedicada) | | ✅ |
| Velocidade das ventoinhas, ventoinhas no máximo, reforço das ventoinhas quando esquenta | | ✅ |
| Suas próprias velocidades fixas e curva das ventoinhas | | 🧪 Somente Legion 5 15ACH6H, experimental |
| Bateria: modo de conservação, carga rápida, limite de carga personalizado (60–100%) | | ✅ |
| Saúde da bateria e ciclos de carga | ✅ | ✅ |

O RyzenGuard detecta o que o seu notebook suporta e esconde todo o resto.

<p align="center">
  <img src="performance.png" width="410" alt="Modos de desempenho">
  <img src="gpu.png" width="410" alt="Página da GPU">
  <img src="fans.png" width="410" alt="Página das ventoinhas">
  <img src="battery.png" width="410" alt="Página da bateria">
</p>

## Hardware suportado

- **CPU:** processadores móveis AMD Ryzen suportados pelo [RyzenAdj 0.19](https://github.com/FlyGoat/RyzenAdj):
  Ryzen 2000/3000 (Raven Ridge, Picasso), 4000 (Renoir), 5000 (Lucienne, Cezanne), 6000 (Rembrandt), 7020
  (Mendocino), 7040 (Phoenix), 8040 (Hawk Point), 7045 (Dragon Range), Ryzen AI 300 (Strix Point, Krackan Point),
  Ryzen AI Max (Strix Halo), 9000HX (Fire Range).
  CPUs Intel não são suportadas.
- **Sistema:** Windows 10 ou 11, 64 bits. O .NET Framework 4.8 já faz parte do Windows.
- **Recursos de GPU:** qualquer GPU NVIDIA com driver atualizado. GPUs AMD e Intel continuam funcionando para a escolha
  de GPU por aplicativo.
- **Recursos da Lenovo:** notebooks Lenovo que têm as interfaces de firmware Legion / IdeaPad (as mesmas que o Lenovo
  Vantage usa).

### Testado em

| Notebook | CPU | GPU | Status |
|---|---|---|---|
| Lenovo Legion 5 15ACH6H (82JU), BIOS GKCN65WW | Ryzen 7 5800H | RTX 3060 Laptop | Tudo, incluindo o controle experimental das ventoinhas |

Conseguiu rodar em outro notebook? Abra uma issue com o seu modelo e o que funciona, para que ele entre nesta lista.

## Instalação

1. Baixe o `RyzenGuard-x.y.z.zip` mais recente em [Releases](https://github.com/vadym-star/RyzenGuard/releases).
2. Descompacte em uma pasta que você vai manter, por exemplo `C:\Tools\RyzenGuard`. Mantenha todos os arquivos juntos:
   os drivers precisam ficar ao lado do `RyzenGuard.exe`.
3. Execute o `RyzenGuard.exe` e aceite o pedido de administrador. O RyzenGuard precisa de permissões de administrador
   para se comunicar com a CPU.
4. Em **Settings** (Configurações), ative **Launch with Windows** (Iniciar com o Windows). Ele passa a iniciar escondido
   na bandeja, com permissões de administrador e sem nenhum pedido.

### Primeira execução

Nada muda no seu notebook até você mandar. Na primeira inicialização, o RyzenGuard lê os limites que o notebook já usa e
os mostra como valores iniciais de cada perfil. Altere-os no Dashboard (Painel) ou em Performance (Desempenho) e clique
em **Apply** (Aplicar). A partir daí, ele mantém os seus limites.

Um bom ponto de partida para um notebook gamer de 45 W que esquenta demais: **25–30 W** sustentados, o mesmo para o
boost, e um **limite de temperatura de 83–88 °C**. Menos potência significa um notebook mais frio e silencioso; acima de
uns 35 W, a maioria dos notebooks só esquenta mais sem ficar mais rápida.

## Segurança

- **Os limites não são permanentes.** Tudo o que o RyzenGuard configura some depois de reiniciar ou quando você fecha o
  programa. Se algo parecer errado, feche o RyzenGuard e reinicie o notebook.
- **Limites de temperatura.** A AMD especifica essas CPUs para até 95–105 °C. Baixar o limite é sempre seguro; subir
  acima do valor de fábrica do seu notebook é decisão sua.
- **Driver WinRing0.** O RyzenAdj se comunica com a CPU pelo driver WinRing0, que tem uma vulnerabilidade conhecida
  (CVE-2020-14979). Alguns antivírus, incluindo o Microsoft Defender em alguns sistemas, o marcam como ferramenta de
  hacking. Muitas ferramentas de ajuste usam o mesmo driver. Leia o [THIRD-PARTY-NOTICES.md](../THIRD-PARTY-NOTICES.md)
  antes de decidir.
- **O controle experimental das ventoinhas** escreve diretamente no controlador embarcado (EC) do notebook. O mapa de
  registradores só é conhecido para o Legion 5 15ACH6H, então a opção nem aparece em outros modelos, e nesse modelo ela
  fica desligada até você ativá-la em Settings. Os modos manuais de ventoinha têm uma proteção contra superaquecimento:
  acima de 92 °C na CPU ou 90 °C na GPU, as ventoinhas vão para o máximo. No notebook de testes, mudar as configurações
  de ventoinha e GPU repetidamente com o jogo em carga total causou uma vez um reset forçado. Não faça experiências com as
  ventoinhas no meio de uma partida que importa para você.

## Compilar a partir do código-fonte

Você precisa do [.NET SDK](https://dotnet.microsoft.com/download) (6.0 ou mais recente) no Windows.

```powershell
git clone https://github.com/vadym-star/RyzenGuard.git
cd RyzenGuard
powershell -ExecutionPolicy Bypass -File build.ps1
```

O `build.ps1` baixa o RyzenAdj da release oficial, compila o app e coloca uma pasta pronta e um zip em `dist\`.

Para trabalhar na interface sem permissões de administrador nem hardware: `dotnet build src -c Preview` e depois
`src\bin\Preview\net48\RyzenGuard.exe --snapshot <folder>` renderiza todas as páginas em PNG com dados de demonstração
(adicione `--generic` para um notebook sem os recursos da Lenovo).

## Como funciona

- **Limites da CPU** via `libryzenadj.dll` (P/Invoke). Um timer lê a tabela de potência a cada poucos segundos e
  reaplica os seus valores se forem diferentes; uma mudança no estado de energia (carregador, suspensão) dispara uma
  verificação imediata.
- **Modos da Lenovo, ventoinhas, potência da GPU e MUX** via classes WMI da Lenovo em `root\WMI`
  (`LENOVO_GAMEZONE_DATA`, `LENOVO_FAN_METHOD`, `LENOVO_GPU_METHOD`). A velocidade máxima das ventoinhas e a potência
  personalizada da GPU só funcionam no Custom mode (modo personalizado) da Lenovo, então o RyzenGuard muda para ele quando
  necessário e mantém os seus limites de CPU.
- **Bateria** via driver `\\.\EnergyDrv` da Lenovo. O limite personalizado é o modo de conservação sendo ligado e
  desligado na porcentagem que você escolheu.
- **Outros notebooks:** os modos de desempenho usam o controle deslizante de modo de energia do Windows; as temperaturas
  vêm da CPU e do NVML.
- **Interface** em WPF sobre o .NET Framework 4.8. A janela é destruída quando você a fecha para a bandeja, então em
  segundo plano o RyzenGuard usa cerca de 0,3% de um núcleo da CPU e uns 12 MB de memória.

## Contribuindo

Pull requests e forks são bem-vindos, principalmente:

- suporte a mais notebooks (outras gerações da Lenovo, ASUS, HP, MSI);
- mapas do controlador de ventoinhas para mais modelos, com uma forma de verificá-los com segurança;
- traduções do próprio app.

Se você adicionar suporte a um modelo, conte como testou.

## Licença

[GPL-3.0](../LICENSE). Componentes de terceiros e créditos: [THIRD-PARTY-NOTICES.md](../THIRD-PARTY-NOTICES.md).

O RyzenGuard não tem nenhuma afiliação com AMD, Lenovo ou NVIDIA. Use por sua conta e risco.
