# Visual Scorecard — Etapa 3 (done gate)

Avaliação segundo o `visual-scorecard` do guia `craft-game-floors`, com o conjunto de critérios 2D.
Capturas em `docs/scorecard/` (antes/depois: jogo normal, close do personagem, momento de UI mais cheio).

## Varreduras automáticas (cenas Game e Menu)
- Renderers com `Default-Material`: 0
- Imagens de UI neutras (preto/cinza/branco padrão): 13 → 0
- ParticleSystems com cor inicial branca padrão: 0
- TMP em configuração padrão: 0
- Sprites provisórios brancos: 0

## Quadro final
```
palette-discipline: 4/5 — varreduras limpas nas duas cenas; sprites, UI e FX saem da paleta do ART_BIBLE
style-uniformity: 3/5 — pixel art com contorno em tudo; ressalva: dinos grandes têm pixels maiores (T-Rex ~10 px/u, raptor ~22 px/u)
lighting-depth (2D: contornos + assentamento): 3/5 — todos os sprites de jogo com contorno, sombras no chão, bloom e vinheta; sem luzes 2D
silhouette: 4/5 — caçador (chapéu + rifle) e cada espécie se distinguem pela forma e pela cor no zoom do jogo
ui-intentionality: 4/5 — HUD, menus, loja e cartas na paleta, texto estilizado, navegação por gamepad
feedback-visibility: 4/5 — números de dano, flash, confete, entrada das cartas, partículas e textos de coleta
```

## Antes da correção
```
palette-discipline: 3/5 — fundos de HUD e telas em preto puro, itens do dropdown cinza padrão
style-uniformity: 2/5 — gemas, projéteis, explosão e golpe com formas lisas de 64 px (fora do estilo pixel art)
lighting-depth: 2/5 — gemas e projéteis sem contorno; personagens "flutuando" sem sombra
silhouette: 4/5
ui-intentionality: 3/5
feedback-visibility: 4/5
```

## O que a correção mudou
- Sprites em pixel art com contorno: gema de XP, frasco de DNA, bala, arpão, explosão e golpe.
- Sombra no chão para o caçador e todos os dinos (mais fraca e mais baixa nos pterodáctilos).
- Fundos de HUD, telas e dropdown trocados de preto ou cinza para a paleta.

## Lacunas conhecidas
- **Densidade de pixel dos dinos grandes:** T-Rex, anquilossauro e triceratops são sprites de 24–32 px
  ampliados. Para igualar à densidade dos raptors, precisariam ser redesenhados com cerca de 40–64 px.
- **Guia 2D incompleto:** o guia ainda não cobre direção de arte 2D (luzes 2D etc.); foram aplicadas
  apenas as regras gerais.
