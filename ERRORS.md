# Erros tratados

Consultar este arquivo antes de investigar um problema relacionado. Acrescentar somente erros não triviais resolvidos, com evidência e prevenção.

## HID: resposta válida rejeitada como incompleta (1.0.0)

- **Sintoma:** o Basilisk V3 Pro 35K conectado era encontrado, mas a consulta retornava bateria indisponível e erro Windows 13 (`ERROR_INVALID_DATA`).
- **Causa:** o buffer contém 91 bytes (report ID zero + payload de 90 bytes), mas alguns drivers HID do Windows retornam `bytesReturned = 90`, sem contar o report ID. A verificação exigia 91.
- **Solução:** aceitar 90 somente quando o report ID é zero, ou 91; continuar validando status, transação, comando, tamanho e checksum do payload. Transferências menores permanecem inválidas.
- **Prova:** diagnóstico físico no dispositivo `1532:00CD`: 100%, charging=0, win32Error=0. Teste de regressão cobre os dois comprimentos e rejeita report ID/comprimentos incompatíveis.
- **Prevenção:** distinguir tamanho do buffer de tamanho reportado pela API. Referência: [HIDAPI Windows, hid_get_report](https://github.com/libusb/hidapi/blob/master/windows/hid.c). Não remover a validação do pacote para contornar diferenças de transporte.

## Instalador: upgrade silencioso cancelado com app aberto (1.0.2)

- **Sintoma:** setup publicado retornava código 1 no upgrade; log mostrava a mensagem de app em execução e `EAbort`, antes da cópia de arquivos.
- **Causa:** Inno Setup verifica `AppMutex` antes de executar `PrepareToInstall`. A rotina de fechamento estava somente nesse evento, tarde demais para a verificação inicial.
- **Solução:** fechar o app em `InitializeSetup`, usando `WM_CLOSE` para a janela oculta, e aguardar até quatro segundos pela liberação do mutex; manter a verificação de instância ativa e o fechamento antes da cópia/desinstalação.
- **Prevenção:** testar instalador com a versão anterior realmente em execução, incluindo modo silencioso e preservação do valor de inicialização. `scripts/test-installer.ps1` executa esse fluxo localmente e no CI antes de publicar.
- **Referência:** [ordem dos eventos no código do Inno Setup](https://github.com/jrsoftware/issrc/blob/main/Projects/Src/Setup.MainFunc.pas), `InitializeSetup` antes de `CheckForMutexes(ExpandedAppMutex)`.

## Script de teste: recriação de chave compartilhada do registro (1.0.2)

- **Sintoma:** após o primeiro smoke test do instalador, a chave Run do usuário perdeu entradas de outros aplicativos.
- **Causa:** `New-Item -Force` sobre uma chave de registro existente recria a chave; ele não tem a mesma semântica de garantir uma pasta existente. A preparação do teste usava essa operação na chave compartilhada.
- **Solução:** criar a chave somente se ela não existe, modificar/remover apenas o valor pertencente ao produto e comparar snapshot de nomes/tipos/valores antes e depois do teste.
- **Prova:** 11 entradas recuperadas de uma captura do provedor WMI de startup, conferidas individualmente; novo teste com versão em execução preservou as 11 entradas e a preferência temporária do produto. Backup local guardado fora do Git.
- **Prevenção:** nunca usar `New-Item -Force` em chaves compartilhadas do registro. Testes de configuração devem preservar valores não relacionados e verificar isso explicitamente antes de publicar. Não versionar backups locais que contenham configurações pessoais.

## Mouse na base de carregamento sem fio: o ícone passa a "?" (1.0.3)

- **Sintoma:** ao encostar o V3 Pro 35K na base sem fio, a base reconhece o mouse, mas o app troca a porcentagem por `?`; antes disso, a carga não se mexia.
- **Evidência (2026-12-24, `1532:00CD`):** leituras cruas a cada 15 s deram `07/80 = 0x40` (25%) e `07/84 = 0` (sem carga) até 12:29:18. A partir de 12:29:33, com o mouse na base, o receptor responde às duas consultas com status `04` (o mouse não respondeu). A base não aparece no USB deste PC.
- **Causa:** o mouse deixa de responder ao receptor enquanto está na base. Ainda não se sabe se ele repousa ou troca de receptor. A conversão e a leitura estão corretas; não há como saber, por esse caminho, se está carregando.
- **Solução:** no módulo do SwissTechKnife, a última carga conhecida continua no ícone, em cinza, com o horário no tooltip e na página. O app nativo continua mostrando `?`.
- **Prevenção:** não tratar status `04` como 0% nem como valor atual. Para saber se carregou, comparar a carga quando o mouse voltar a responder.
- **Pelo cabo USB (mesmo dia, `1532:00CC`):** `07/84 = 1` assim que ligado e a carga subiu de `0x40` (25%) para `0x45` (27%) em cerca de 90 s. Se a porcentagem não sobe na base, a suspeita é a base, não o app.

## CI: executável de teste do módulo não encontrado (1.1.0)

- **Sintoma:** `pack-module.ps1` compila sem erros no CI e falha com `BasiliskBattery.Module.Tests.exe is not recognized`; localmente funciona.
- **Causa:** o ambiente do compilador nativo (vcvars) define a variável `Platform=x64`. O MSBuild a lê como propriedade e grava em `bin/x64/Release/net48`, não em `bin/Release/net48`.
- **Solução:** `-p:Platform=AnyCPU` no `dotnet build` do script.
- **Prevenção:** para reproduzir localmente, apagar `bin` e `obj` do módulo e rodar o script com `$env:Platform = 'x64'`.
