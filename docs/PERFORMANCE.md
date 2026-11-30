# Performance — Etapa 4

## Como medir
- **No Editor:** `F5` liga o painel do `PerfProbe` (CPU por quadro, lixo de memória por quadro, contagens).
  Os números do Editor incluem o custo do próprio Editor (cerca de 9 KB de lixo por quadro e alguns ms de CPU)
  e servem só para comparar entre si.
- **Na build (o que vale):** `Tools > Hunter vs Dino > Build Windows (Development)` e depois rode:

```powershell
.\Builds\Dev\HunterVsDino.exe -stress -screen-fullscreen 0 -screen-width 1280 -screen-height 720 -logFile stress.log
```

  O jogo pula o menu, roda 2 cenários com o piloto automático e fecha. Os resultados ficam nas linhas `[Stress]` do `stress.log`.

## Resultados (build de desenvolvimento, Windows, VSync desligado)

| Cenário | CPU por quadro | Pico | Lixo de memória por quadro |
|---|---|---|---|
| Horda de 600 dinos (6 espécies) | 3,4–4,4 ms | 15,5 ms | 0,4 KB |
| Fim de partida aos 13 min (6 armas evoluídas, ondas ligadas) | 2,7–3,1 ms | 13,4 ms | 0,4 KB |

O orçamento para 60 FPS é de 16,6 ms por quadro, então há folga grande. Até os picos ficam abaixo do limite.

## O que foi otimizado
- **Object pooling** (`Core/Pooling.cs`, usando o `ObjectPool` da Unity) para inimigos, projéteis, gemas,
  DNA, carne, granadas, bolas, armadilhas e efeitos. Nada é criado ou destruído durante a partida.
  O pool pertence à cena, então reiniciar a partida começa limpo.
- **Gemas de XP:** acima de 300 no chão, o XP novo entra na gema livre mais próxima, que cresce um pouco.
  Nenhum XP se perde, e o número de objetos fica limitado.
- **Interface:** as barras só são aplicadas quando o valor muda. A HUD tem um canvas próprio, então mudanças nela
  não redesenham as outras telas. No Editor, desligar a UI derrubava o quadro de cerca de 6,5 ms para 3,9 ms.
- **Textos de dano:** os números ficam guardados, em vez de criar um texto novo a cada golpe.
- Já existiam antes: partículas por `Emit()` em 3 sistemas compartilhados, textos flutuantes com reserva
  própria, limite de 350 inimigos vivos e buscas em área sem gerar lixo de memória.

## Ideias para depois (não são necessárias hoje)
- Grade espacial para as buscas de "inimigo mais próximo", se o limite de inimigos subir muito acima de 600.
- Atlas de sprites (`manage-sprite-atlas`) para reduzir draw calls, se a GPU virar gargalo em máquinas fracas.
