<p align="center">
  <img src="assets/logo.png" alt="Logo do Basilisk Battery" width="112" height="112" />
</p>

<h1 align="center">Basilisk Battery</h1>

<p align="center">
  <strong>A bateria do seu Razer Basilisk, ao lado do relógio.</strong><br />
  A porcentagem do V3 Pro e do V3 Pro 35K sempre à vista, sem precisar do Synapse.
</p>

<p align="center">
  <a href="https://github.com/luingry/razer-bzlskv3pro-battery-tracker/releases/latest"><img src="https://img.shields.io/github/v/release/luingry/razer-bzlskv3pro-battery-tracker?style=flat-square&label=release&color=44D62C" alt="Última versão" /></a>
  <img src="https://img.shields.io/badge/SwissTechKnife-m%C3%B3dulo-E8743C?style=flat-square" alt="Também é um módulo do SwissTechKnife" />
  <img src="https://img.shields.io/badge/Windows-10%20%7C%2011-0078D4?style=flat-square&logo=windows&logoColor=white" alt="Windows 10 | 11" />
  <img src="https://img.shields.io/badge/C%2B%2B-Win32-00599C?style=flat-square" alt="C++ e Win32" />
  <img src="https://img.shields.io/badge/idioma-Portugu%C3%AAs-555?style=flat-square" alt="Português" />
  <img src="https://img.shields.io/badge/licen%C3%A7a-MIT-555?style=flat-square" alt="Licença MIT" />
</p>

<p align="center">
  <a href="https://github.com/luingry/razer-bzlskv3pro-battery-tracker/releases/latest"><b>⬇ Baixar para Windows</b></a>
  &nbsp;·&nbsp;
  <a href="#como-usar">Como usar</a>
  &nbsp;·&nbsp;
  <a href="#módulo-do-swisstechknife">Módulo do SwissTechKnife</a>
  &nbsp;·&nbsp;
  <a href="#para-desenvolvedores">Para desenvolvedores</a>
  &nbsp;·&nbsp;
  <a href="README.md">Read in English</a>
</p>

<p align="center">
  <img src="docs/images/icons.png" alt="Os ícones do Basilisk Battery: cinza sem leitura, vermelho abaixo de 25%, amarelo de 25% a 49%, verde a partir de 50%, com um raio ao carregar e um check em 100%" width="720" />
</p>

## Por quê

O mouse sem fio sempre avisa que a bateria acabou no pior momento. E para ver quanto resta, você teria que deixar o Synapse aberto.

O Basilisk Battery faz só isso, e bem: um ícone com o número, na área de notificação.

- **Uma olhada basta.** O ícone é a própria porcentagem, com uma cor para cada nível.
- **Sem Synapse.** Ele lê a bateria direto do mouse e não muda nenhuma configuração.
- **Muito leve.** Um programa pequeno e nativo, sem nada extra para instalar.
- **Privado.** Não acessa a internet.

## Começando

1. Baixe `BasiliskBattery-Setup-<versão>.exe` na [última versão](https://github.com/luingry/razer-bzlskv3pro-battery-tracker/releases/latest) e instale. Não precisa de administrador.
2. Veja o ícone ao lado do relógio. Se ele ficar escondido, abra a setinha `^` e arraste-o para a barra.
3. Clique no ícone e ative **Iniciar com o Windows** para tê-lo todos os dias.

Prefere não instalar? A mesma página tem a versão portátil, `BasiliskBattery-<versão>.exe`.

Os arquivos não têm assinatura digital, então o Windows pode mostrar um aviso: clique em **Mais informações** → **Executar assim mesmo**.

## Como usar

| Ícone | O que significa |
|---|---|
| **Verde** | De 50% a 100% |
| **Amarelo** | De 25% a 49% |
| **Vermelho** | Menos de 25% |
| **Check** | 100% |
| **Raio** | Carregando |
| **Cinza com `?`** | Mouse desligado, desconectado ou sem resposta |

| Você quer… | Faça assim |
|---|---|
| Ver os detalhes | Passe o mouse sobre o ícone |
| Atualizar na hora, ver a versão ou sair | Clique no ícone e escolha no menu |

A leitura é refeita a cada 30 segundos e sempre que o mouse conecta ou o PC volta da suspensão.

## Módulo do SwissTechKnife

O Basilisk Battery também é um módulo do [SwissTechKnife](https://github.com/luingry/SwissTechKnife), o app que reúne pequenas ferramentas para Windows. Abra o SwissTechKnife → **Módulos** → **Basilisk Battery** → **Instalar**.

Além da porcentagem no ícone, a página do módulo mostra se o mouse está carregando e desde quando a carga está no mesmo nível.

O módulo não depende deste app. Se usar o módulo, saia do app e desative **Iniciar com o Windows** nele, para não ficar com dois ícones.

## Mouses compatíveis

| Mouse | Cabo USB | Receptor sem fio 2,4 GHz |
|---|---|---|
| Basilisk V3 Pro | `1532:00AA` | `1532:00AB` |
| Basilisk V3 Pro 35K | `1532:00CC` | `1532:00CD` |

O V3 Pro 35K sem fio foi testado com o mouse em mãos. As outras conexões estão implementadas, mas ainda não foram confirmadas em um mouse real. Se você tem um deles, [conte como foi](https://github.com/luingry/razer-bzlskv3pro-battery-tracker/issues).

Bluetooth e Mouse Dock Pro não são compatíveis.

## Requisitos

Windows 10 ou 11 (64 bits). O módulo precisa do SwissTechKnife 0.7.0 ou mais novo.

## Para desenvolvedores

O app é C++17 com APIs nativas do Windows, sem dependências. O módulo é C#/WPF e fica em `module/`.

```powershell
./scripts/build.ps1 -Installer                                       # Developer PowerShell x64 do Visual Studio + Inno Setup 6
./scripts/build.ps1 -Toolchain D:\Tools\w64devkit\bin -Installer     # alternativa com w64devkit
./scripts/pack-module.ps1                                            # testes e pacote do módulo do SwissTechKnife
./build/BasiliskBattery.exe --diagnose artifacts/battery.json        # uma leitura do mouse, sem ficar aberto
./build/BasiliskBattery.exe --export-icons artifacts/icons           # exporta os ícones
```

O build testa o protocolo e os limiares, confere a versão e gera o instalador com o checksum em `artifacts/`. Um push em `main` com uma `VERSION` ainda não publicada cria a release; só as 3 mais recentes ficam no GitHub.

- [Especificação](docs/SPEC.md), [validação da primeira versão](docs/VALIDATION.md) e [regras do projeto](AGENTS.md)
- Problemas conhecidos e soluções: [ERRORS.md](ERRORS.md)
- [w64devkit](https://github.com/skeeto/w64devkit), o compilador alternativo

## Créditos

Os identificadores e o formato dos relatórios foram conferidos no [OpenRazer](https://github.com/openrazer/openrazer/blob/master/driver/razermouse_driver.c), e o comportamento do HID no Windows, no [HIDAPI](https://github.com/libusb/hidapi/blob/master/windows/hid.c). Nenhum código deles foi incorporado. A logo foi gerada com o ChatGPT ([detalhes](docs/ASSETS.md)).

Projeto independente, sem vínculo com a Razer.

## Licença

[MIT](LICENSE) © luingry
