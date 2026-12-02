# AR Sandbox para Windows

Versão nativa da caixa de areia para Windows, escrita do zero em C# (WPF, .NET Framework 4.8), sem o Vrui/SARndbox. Lê o **Kinect do Xbox 360** pelo Kinect for Windows SDK 1.8 e projeta o relevo em tela cheia no projetor.

> Status: **etapa 1 de 4**, em desenvolvimento. Ainda não testado com o hardware.

## Etapas

| # | Etapa | Situação |
|---|---|---|
| 1 | Login, leitura do Kinect (ou modo simulado), cores por altitude, curvas de nível e projeção em tela cheia | ✅ código pronto, falta testar no Kinect |
| 2 | Chuva com a mão, água escorrendo e erosão (como no [simulador](../simulador/)) | Planejada |
| 3 | Assistente de calibração: cantos da caixa e alinhamento com o projetor | Planejada |
| 4 | Instalador `.exe` com atalho e início automático | Planejada |

## Requisitos para usar com o Kinect

1. Kinect do Xbox 360 com a fonte/adaptador USB.
2. [Kinect for Windows SDK 1.8](https://www.microsoft.com/en-us/download/details.aspx?id=40278) instalado. Ele traz o driver.
3. Projetor ligado como segundo monitor (modo "Estender" no Windows).

Sem o Kinect, o app roda em **modo Simulado**, com um relevo de ilhas se mexendo devagar.

## Como compilar

Precisa do [.NET SDK](https://dotnet.microsoft.com/download) (8 ou mais recente) no Windows.

```bat
cd windows\ArSandbox
dotnet build -c Release
bin\Release\net48\ArSandbox.exe
```

Se o Kinect SDK 1.8 estiver instalado, o suporte ao sensor entra na compilação automaticamente. Sem ele, só o modo Simulado fica disponível.

## Como usar

1. **Login**: no primeiro acesso, o usuário e a senha digitados viram o acesso da máquina (a senha fica guardada só como hash).
2. **Painel**: escolha o sensor e o monitor do projetor.
3. Ajuste a **distância até o fundo da caixa** e a **altura útil de areia** até o relevo aparecer com as cores certas.
4. **Iniciar projeção**. `Esc` na tela do projetor para.

As configurações ficam em `%AppData%\ArSandbox\config.ini`.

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
