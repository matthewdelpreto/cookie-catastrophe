# Gameplay artwork

Created with the built-in image generation tool in Codex on November 2, 2026.

- `FoxWalkSheet.png`: animation derivative of the project's original `baker_fox_npc_topdown.png`. Four directions, four stepping frames each. The original file is preserved. `FoxWalk_00` through `FoxWalk_15` are normalized, transparent game frames extracted from this sheet.
- `IngredientSheet.png`: six matching bakery icons. `Ingredient_00` through `Ingredient_05` are flour, sugar, chocolate, berries, chocolate cookie, and berry cookie.
- `SoftShadow.png` and `PickupHalo.png`: simple procedural radial shapes created by the editor setup.
- The bakery floor, walls and furniture remain pieces from the existing bakery asset pack.

## Fox sheet prompt

Create a production game animation sprite sheet based on this exact fox baker character. Preserve orange fox, very large orange bushy tail, cream muzzle with two tiny dark eyes, white tall chef hat, white apron, dark brown pixel outlines, chunky clean pixel art. Output one square transparent PNG sprite sheet, 4 columns x 4 rows, exactly 16 equally spaced cells. No text, no grid lines, no shadows, no floor. Each cell has ONE full character, same scale, feet baseline, centered, generous transparent padding. Rows top to bottom: row 1 walking facing DOWN toward viewer; row 2 walking facing LEFT; row 3 walking facing RIGHT; row 4 walking facing UP away from viewer. Each row is a four-frame looping walk cycle: left foot forward, feet together, right foot forward, feet together. Distinct alternating foot and arm movement, slight tail sway; hat/head remains stable. SAME character size in all 16 cells, no cropping, no additional poses. Low resolution pixel art rendered crisp with uniform pixel size, nearest-neighbor style, ready to slice evenly into 16 animation frames. Maintain character identity of reference; improve leg readability underneath apron for animation. Transparent background must have real alpha, never checker pattern.

## Ingredient sheet prompt

Production pixel art icon sprite sheet for a cozy pink bakery game. Exactly SIX separate icons on transparent alpha in a uniform 3 columns by 2 rows grid, one centered isolated icon per cell, generous equal transparent margins. Top row left to right: (1) small tan paper FLOUR BAG tied at the top with a tiny wheat graphic, no lettering; (2) white SUGAR JAR with pink lid and visible sugar sparkle, no lettering; (3) three dark brown CHOCOLATE CHUNKS. Bottom row left to right: (4) three bright red STRAWBERRIES with green leaves; (5) golden chocolate chip COOKIE; (6) pink berry COOKIE. Chunky crisp 16-bit pixel art with dark brown outlines, warm cream/orange/pink palette matching a cozy fox baker game. Simple readable silhouettes at 40 pixels. No words, no labels, no shadows, no background, no border, no grid lines. All icons equal visual footprint and whole within cells. Output square transparent PNG.


# Absurd cookie art

Generated with the built-in image generation tool, November 4, 2026.

Saved project sheet: `/Users/matthewdelpreto/My project/Assets/Sprites/Bakery/Gameplay/OddIngredientSheet.png`

Unity slices: the same folder, `OddIngredient_00.png` through `OddIngredient_05.png` (sock, soap, bolt, pickle, Bubble-Bolt Crunch cookie, Sock-Pickle Swirl cookie). Original ingredient art remains available.

## Final prompt

Use case: stylized-concept. Asset type: transparent pixel-art game sprite sheet for a cozy pink bakery game. Create exactly 6 separate icons in a precise 3-column by 2-row equal-cell grid, generous transparent empty margins, no labels or text. Read left to right top row: one crumpled purple striped sock, one pink bar of soap with a few bubbles, one large silver hex-head metal bolt. Bottom row: one green bumpy pickle, one round golden cookie with tiny silver bolts sticking out and pink soap bubbles, one round pink cookie with green pickle chunks and a little purple sock cuff sticking out. Whimsical cartoon Task Failed Successfully cooking game. Crisp chunky pixel art, dark plum outlines, warm highlights, readable silhouettes, consistent orthographic icon view, no ground shadows, no background. All 6 objects fully contained within their cells, same visual scale. Actual transparent alpha background.
