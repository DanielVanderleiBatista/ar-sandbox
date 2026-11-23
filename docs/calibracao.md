# Calibração do Kinect e do projetor

Este é o processo que segui para fazer a projeção bater com o relevo da areia, no **SARndbox 2.8**. Foi a parte mais demorada do projeto: cerca de 3 meses entre tentativa, erro e reajuste físico da estrutura.

> Os comandos usam nomes genéricos (`usuario@maquina`). Os caminhos podem variar conforme onde o Vrui e o SARndbox foram instalados.

## Visão geral

A calibração tem duas partes:

1. **Sensor (Kinect):** ensinar o software onde está a "base" da caixa e quais são os limites da área de areia.
2. **Projetor:** fazer o que o Kinect enxerga coincidir com o que o projetor desenha.

Se qualquer peça se mover depois (Kinect, projetor ou caixa), as duas etapas precisam ser refeitas.

## 0. Antes de começar

- Kinect e projetor fixos na haste, **olhando direto para baixo** e o mais centralizados possível sobre a caixa.
- Ambiente na **penumbra**. Luz do sol batendo na areia apaga a projeção e atrapalha o sensor.
- Areia **nivelada e plana** para as medições da base.

## 1. Calibração de fábrica do Kinect

O Kinect (Xbox 360) guarda uma calibração interna. Ela é baixada uma vez:

```bash
usuario@maquina:~$ sudo KinectUtil getCalib 0
```

## 2. Conferir o enquadramento do sensor

```bash
usuario@maquina:~$ RawKinectViewer -compress 0
```

Aparecem duas imagens: profundidade e cor. A caixa inteira precisa estar dentro da imagem de profundidade. Se não estiver, ajusta a altura ou o ângulo do Kinect na haste e confere de novo.

## 3. Medir o plano da base

Ainda no `RawKinectViewer`, com a areia plana:

1. Usar a ferramenta de **média de quadros** para estabilizar a leitura (a leitura crua do Kinect oscila bastante).
2. Usar a ferramenta de **extração de plano** e desenhar um retângulo sobre a areia plana.
3. O programa mostra a equação do plano no terminal.

Essa equação vai na **primeira linha** do arquivo `BoxLayout.txt`, na pasta de configuração do SARndbox:

```bash
usuario@maquina:~$ sudo nano /caminho/do/SARndbox-2.8/etc/SARndbox-2.8/BoxLayout.txt
```

## 4. Medir os cantos da área de areia

Com a ferramenta de **medição de posição 3D**, clicar nos 4 cantos da área útil, nesta ordem:

1. inferior esquerdo
2. inferior direito
3. superior esquerdo
4. superior direito

As 4 coordenadas vão nas linhas seguintes do `BoxLayout.txt`.

## 5. Alinhar o projetor

Antes da calibração fina, o projetor precisa cobrir a caixa por inteiro e sem distorção. Projeta uma grade ou fundo de teste e ajusta posição, zoom e foco até a imagem preencher a área de areia.

## 6. Calibração fina do projetor

```bash
usuario@maquina:~$ CalibrateProjector -s 1024 768
```

O `-s` recebe a **resolução nativa do projetor** (no meu caso, 1024x768). O programa projeta alvos na areia e pede para posicionar um disco sobre cada um, em alturas diferentes, até completar os pontos de amarração. No fim, ele grava a matriz de calibração do projetor.

Dicas que fizeram diferença:
- Disco plano e claro (um CD com papel branco por cima funciona) preso numa haste.
- Variar bem a altura do disco entre os pontos. Pontos todos na mesma altura geram calibração ruim.
- Segurar o disco parado até o programa capturar.

## 7. Rodar a sandbox

```bash
usuario@maquina:~$ SARndbox -uhm -fpv
```

- `-uhm`: usa o mapa de cores por altitude
- `-fpv`: fixa a visão no ponto do projetor calibrado

Se o mapa aparece deslocado em relação ao relevo, alguma etapa anterior precisa ser refeita. Normalmente é a 6.

## Problemas comuns e como resolver

| Problema | Causa | O que resolveu |
|---|---|---|
| Projeção "escorregada" em relação ao relevo | Calibração do projetor com pontos na mesma altura | Refazer a etapa 6 variando bastante a altura do disco |
| Mapa piscando e com ruído | Leitura instável do Kinect | Média de quadros na medição da base e ambiente com menos luz |
| Projeção apagada em parte da caixa | Sol entrando pela janela | Mudar a posição da caixa e escurecer o ambiente |
| Bordas da caixa aparecendo como "montanha" | Cantos medidos fora da área útil | Refazer a etapa 4 clicando dentro da borda |
| Tudo desalinhado de um dia para o outro | Haste ou caixa movida | Fixar a estrutura e recalibrar (etapas 3 a 6) |
| Comandos e arquivos exigindo `sudo` | Configuração instalada em pasta do sistema | Motivo da ideia do painel com permissões específicas (ver README) |

> **A revisar (Daniel):** manter só o que de fato aconteceu na montagem e acrescentar o que faltou. Apagar esta nota depois.

## Referência

O SARndbox e o Vrui são de Oliver Kreylos (UC Davis). A documentação oficial do projeto descreve a instalação completa e todas as opções dos programas.
