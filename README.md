# AR Sandbox: caixa de areia de realidade aumentada

Montagem e configuração de uma **Augmented Reality Sandbox** feita para uma escola em 2022: uma caixa de areia real onde um sensor Kinect lê o relevo e um projetor desenha em tempo real o mapa de cores de altitude, as curvas de nível e a água simulada.

Os alunos moldam montanhas, vales e lagos com as mãos e veem na hora como aquilo vira um mapa topográfico.

![Relevo com curvas de nível projetadas](docs/img/01-relevo-montanha.jpg)

## O que o projeto envolveu

- Montagem da estrutura física: caixa de areia, haste para projetor e sensor, computador dedicado
- Instalação do **Linux Mint**, do framework **Vrui** e do **SARndbox 2.8**
- Integração do **Kinect** (sensor de profundidade) com o **projetor**
- **Calibração** do sensor e do projetor, a parte mais difícil: cerca de **3 meses** de ajustes até a projeção bater certinho com o relevo da areia
- Ajuste fino de distância, altura e alinhamento entre Kinect, projetor e caixa

O passo a passo da calibração, com os problemas mais comuns e como resolver, está em [docs/calibracao.md](docs/calibracao.md).

## Como funciona

```
 Kinect (lê a altura da areia)
        │
        ▼
 Computador com SARndbox ── calcula relevo, curvas de nível e água
        │
        ▼
 Projetor (desenha o mapa de volta sobre a areia)
```

O Kinect fica acima da caixa medindo a distância até cada ponto da areia. O SARndbox transforma isso num modelo de relevo, pinta por altitude (azul nas partes baixas, verde, amarelo e marrom subindo), desenha as curvas de nível e simula a água escorrendo para as partes mais baixas. O projetor, alinhado com o sensor, joga essa imagem de volta sobre a própria areia.

## Fotos

| | |
|---|---|
| ![Montagem completa](docs/img/02-montagem-completa.jpg) | ![Ilha central com curvas de nível](docs/img/04-ilha-central.jpg) |
| Estrutura completa: caixa, computador e monitor | Ilha no meio da "água" com curvas de nível |
| ![Planalto](docs/img/05-planalto.jpg) | ![Ilhas](docs/img/03-ilhas.jpg) |
| Planalto com transição de altitude | Arquipélago |
| ![Encosta](docs/img/06-encosta-curvas.jpg) | ![Primeiros testes](docs/img/07-primeiros-testes.jpg) |
| Encosta com curvas de nível | Primeiros testes da calibração |

## Hardware

![Estrutura da sandbox em vista lateral](docs/img/estrutura.svg)

| Item | Uso |
|---|---|
| Computador desktop com placa de vídeo NVIDIA GTX 1660 | Roda o SARndbox (a simulação de água exige GPU) |
| Kinect (Xbox 360) + fonte adaptadora | Sensor de profundidade que lê o relevo |
| Projetor Epson | Projeta o mapa sobre a areia |
| Estrutura de 2 metros de altura | Segura projetor e Kinect alinhados acima da caixa, com o Kinect no meio da caixa logo abaixo do projetor |
| Caixa de areia de 1,00 x 0,75 x 0,20 m, a ~1 m do chão | Área de trabalho dos alunos |
| Areia fina, levemente úmida | Úmida ela segura a forma das montanhas |

As medidas seguem o modelo de referência do *Guia para a Sandbox* do Serviço Geológico do Brasil (SGB/CPRM, 2020), usado como base na montagem.

## Software

- **Linux Mint** (64 bits)
- **Vrui**: framework de realidade virtual em que o SARndbox é construído
- **Kinect 3.x**: pacote de drivers e ferramentas do Kinect para o Vrui
- **SARndbox 2.8**: o software da caixa de areia

O SARndbox foi criado por Oliver Kreylos, da UC Davis (Universidade da Califórnia em Davis), como parte de um projeto de ensino de ciências da terra. Este repositório documenta a **minha montagem e configuração**, não o software em si.

## Simulador no navegador

A pasta [`simulador/`](simulador/) tem uma versão da sandbox que roda só no navegador, sem Kinect e sem projetor, feita para demonstrar o funcionamento:

- tela de login (a mesma ideia do painel de 2022)
- areia moldada com o mouse: elevar, cavar e alisar
- mapa de cores por altitude e curvas de nível, como o projetor desenha
- **chuva** onde o cursor passa, como a mão acima do Kinect: a água escorre, empoça nos buracos e transborda
- **erosão**: chuva constante arrasta areia e cava o terreno
- nível do mar ajustável, relevos prontos e desfazer/refazer

Para usar, baixe a pasta e abra o `index.html` no navegador. O login é demonstrativo: qualquer usuário e senha entram.

## Versão para Windows (em desenvolvimento)

A pasta [`windows/`](windows/) tem uma versão nativa em C# que lê o Kinect direto no Windows, sem Linux nem Vrui, com login, painel de controle e projeção em tela cheia. Veja o [README da versão Windows](windows/README.md).

## Próximo passo: painel de operação

Operar a sandbox hoje exige terminal e `sudo`, o que trava professores e monitores. A ideia é um **painel web local**, aberto em tela cheia quando a máquina liga, com botões para:

- iniciar e parar a projeção
- refazer a calibração guiada
- ligar e desligar a água, trocar o mapa de cores
- desligar a máquina com segurança

Os comandos que precisam de permissão ficariam liberados só para esse painel, via regra específica no `sudoers`, sem expor senha nem dar acesso completo ao sistema.

Uma primeira versão de tela de login para isso chegou a rodar na máquina em 2022. A versão nova está planejada.

## Autor

**Daniel Vanderlei Batista**, analista de sistemas. Montei, configurei e calibrei a sandbox enquanto atuava como técnico de TI.
