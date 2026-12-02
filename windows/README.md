# AR Sandbox para Windows

Versão nativa da caixa de areia para Windows, escrita do zero em C# (WPF, .NET Framework 4.8), sem o Vrui/SARndbox. Lê o **Kinect do Xbox 360** pelo Kinect for Windows SDK 1.8 e projeta o relevo em tela cheia no projetor.

> Status: **etapa 1 de 4**, em desenvolvimento. Ainda não testado com o hardware.

## Etapas

| # | Etapa | Situação |
|---|---|---|
| 1 | Login, leitura do Kinect (ou modo simulado), cores por altitude, curvas de nível e projeção em tela cheia | ✅ código pronto, falta testar no Kinect |
| 2 | Simulador interativo (moldar com o mouse, chuva, água e erosão). Chuva com a mão no Kinect fica para depois | ✅ simulador pronto |
| 3 | Assistente de calibração: cantos da caixa e alinhamento com o projetor | Planejada |
| 4 | Instalador `.exe` com atalho, gerado automaticamente pelo GitHub Actions | ✅ pronto |

## Instalar (para quem só vai usar)

1. Baixe o **ArSandbox-Setup.exe** na aba **Releases** do repositório (ou em **Actions → Instalador Windows → Artifacts**).
2. Dê dois cliques e siga o instalador. Ele cria o atalho **AR Sandbox** na área de trabalho.
3. Para usar o sensor, instale o driver [Kinect for Windows Runtime 1.8](https://www.microsoft.com/en-us/download/details.aspx?id=40277). O instalador oferece abrir essa página no final.

Não precisa de .NET SDK, Prompt de Comando nem do SDK do Kinect. O app usa o .NET Framework 4.8, que já vem no Windows 10 e 11.

## Requisitos para usar com o Kinect

1. Kinect do Xbox 360 com a fonte/adaptador USB.
2. Driver [Kinect for Windows Runtime 1.8](https://www.microsoft.com/en-us/download/details.aspx?id=40277) (ou o SDK 1.8, que já inclui o driver).
3. Projetor ligado como segundo monitor (modo "Estender" no Windows).

Sem o Kinect, o app roda em **modo Simulado**, com um relevo de ilhas se mexendo devagar.

## Como compilar

Precisa do [.NET SDK](https://dotnet.microsoft.com/download) (8 ou mais recente) no Windows.

```bat
cd windows\ArSandbox
dotnet build -c Release
bin\Release\net48\ArSandbox.exe
```

O SDK do Kinect não é necessário para compilar: o app carrega o driver do Kinect na hora de usar.

## Como usar

1. **Login**: no primeiro acesso, o usuário e a senha digitados viram o acesso da máquina (a senha fica guardada só como hash).
2. **Painel**: escolha o sensor e o monitor do projetor.
3. Ajuste a **distância até o fundo da caixa** e a **altura útil de areia** até o relevo aparecer com as cores certas.
4. **Iniciar projeção**. `Esc` na tela do projetor para.

As configurações ficam em `%AppData%\ArSandbox\config.ini`.

## Esqueci a senha

1. No primeiro acesso, o app mostra um **código de recuperação** (ex.: `K7QM-4R2X`). Anote em lugar seguro: ele aparece uma vez só.
2. Na tela de login, clique em **Esqueci a senha**, digite o código e crie uma senha nova. O app gera um código novo, porque o antigo deixa de valer.

**Perdeu o código também? (para o técnico)**

O acesso fica salvo por usuário do Windows. Para voltar ao primeiro acesso, feche o app e apague o arquivo de configuração:

1. Aperte `Windows + R`, digite `%AppData%\ArSandbox` e aperte Enter.
2. Apague o arquivo `config.ini`.
3. Abra o app de novo e crie o login. Os ajustes do painel voltam para o padrão.

## Estrutura

```
ArSandbox/
  LoginWindow      tela de login
  MainWindow       painel de controle com prévia
  ProjectionWindow tela cheia no projetor
  Depth/           fontes de profundidade (Kinect e simulada)
  Render/          relevo: suavização, cores, sombra e curvas
  Settings.cs      configurações e usuário
```
