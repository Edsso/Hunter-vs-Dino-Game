# Hunter vs Dino — Art Bible

> Fonte única do visual. Tudo o que entra no jogo (sprites, cenário, partículas, UI, texto) usa
> esta paleta. As cores existem em código em `Assets/_Game/Scripts/Core/Palette.cs`.

## 1. Estilo
Pixel art de expedição pré-histórica: sprites de 24 px vistos de lado sobre um chão de selva visto
de cima, contorno escuro de 1 px em tudo, filtro Point (nada borrado), 2 quadros de animação.

## 2. Paleta

| Papel | Nome | Hex | Uso |
|---|---|---|---|
| Chão | Solo de selva | `#2A3A26` | fundo da câmera, base do tile de chão |
| Chão (detalhe) | Musgo | `#3A5232` | grama, samambaias, variação do tile |
| Personagem primária | Cáqui | `#8A9A5B` | roupa do caçador, aliados |
| Personagem secundária | Couro safári | `#C9A66B` | chapéu, botas, painéis e botões da UI |
| Ameaça | Raptor | `#C8642E` | dinos, perigo leve, avisos |
| Sombra / contorno | Sombra úmida | `#141C12` | contornos, sombras projetadas, fundo de painéis |
| **Destaque (XP)** | Gema | `#4DD9FF` | XP, barra de XP, brilhos de coleta |

Cores de sistema (fixas, fora da paleta da cena):

| Papel | Hex | Uso |
|---|---|---|
| DNA | `#F27AF2` | DNA, loja de meta-progressão |
| Dano / vida | `#E8413A` | barra de vida, números de dano, flash de dano |
| Ouro | `#F2B134` | títulos, evoluções, recordes |
| Texto | `#F4ECD8` | texto da UI (osso) |
| Aliado | `#5CFF73` | tom dos dinos domados, contador de aliados |

## 3. Clima (história da luz)
Fim de tarde úmido sob a copa das árvores: manchas de sol quente atravessam o verde, a sombra é
verde-azulada e fria — nunca preta pura. Os efeitos (tiros, explosões, gemas) são as únicas coisas
que "brilham" (bloom leve).

## Regras
- Contorno `#141C12` de 1 px em todo sprite.
- Novos sprites saem de `Tools/pixelart/make_sprites.py` usando estas cores.
- Nenhum `Color.gray`, `Color.white` de "cor final" ou cor solta no código novo: use `Palette`.
