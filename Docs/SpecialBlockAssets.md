# Special block art

Generated with the built-in image_gen tool using the existing blueberry, green apple and orange sprites as style references.

| PNG in Assets/Resources/SpecialBlocks | Purpose |
| --- | --- |
| stripe_horizontal.png | Three horizontal cream stripes, drawn over an existing colored fruit. |
| stripe_vertical.png | Three vertical cream stripes, drawn over an existing colored fruit. |
| wrapped_overlay.png | Turquoise wrapper and gold ribbon, with a transparent center for the original fruit. |
| color_bomb_cacao.png | Complete chocolate cacao color-bomb sprite with multicolored fruit gems. |

The three overlays are shared by all eight fruit colors. Keep the original fruit renderer beneath the overlay and use a higher sorting order for the overlay. Fit stripe overlays inside the fruit silhouette; for the wrapper, fit the fruit inside its central window. Images have genuine transparent backgrounds. The Editor importer uses Single Sprite, centered pivot, Full Rect mesh, 100 pixels per unit, no mipmaps and uncompressed textures. The four sprites are loaded from `Resources/SpecialBlocks` and wired to the special block types at runtime.

## Configure and place in levels

Select the scene object with `GridManager` to edit the **Special Block Visuals** list in the Inspector. Each type has a sprite, fruit-replacement toggle, scale, local offset, rotation, sorting order and tint. Changes apply to blocks spawned at runtime and to level previews.

Open **Block Blast Level Editor**. In the board palette, choose a fruit color, then click one of the special buttons to paint it into the starting layout. Enable authored spawn layers to use the same special buttons for refill blocks. Save the level as usual. The editor stores these codes in the level data:

| Code range | Type |
| --- | --- |
| 18–25 | Horizontal stripe, fruit colors 1–8 |
| 26–33 | Vertical stripe, fruit colors 1–8 |
| 34–41 | Wrapped, fruit colors 1–8 |
| 42–49 | Color bomb, fruit colors 1–8 |

Four-in-a-row creates a stripe, an L/T match creates a wrapped block, and five-in-a-row creates a color bomb. Matching or swapping special blocks activates them; adjacent specials combine. Blast processing removes fruit blocks only and skips rocket monkey blocks and obstacles.

Gameplay constraint for later integration: explosions clear fruit blocks only and never directly destroy, activate or collect monkeys. Existing gravity and monkey launch rules continue to apply.

## Final generation prompts

### stripe_horizontal

Use case: stylized-concept. Asset type: production 2D Unity match-3 tropical fruit sprite. Input images: the supplied existing blueberry, green apple and orange sprites are STYLE REFERENCES ONLY. Match their bright saturated casual mobile game illustration: soft sculpted 2.5D volume, crisp clean antialiased edges, chunky rounded-square proportions, glossy highlight from upper left, warm simple shading, no dark outline. Primary request: A reusable HORIZONTAL STRIPE OVERLAY sprite, NOT a complete fruit. Exactly three thick parallel horizontal ivory vanilla cream ribbons with warm pale golden shaded lower edges and glossy white top left highlights, gently curved at their ends to suggest the face of a rounded-square fruit tile. Clear left-to-right orientation, no vertical stripe. The three ribbons are separate, with completely transparent gaps revealing the existing fruit beneath. Bounds centered in the middle 74% of the canvas, matching a rounded square icon. NO fruit body, no leaf, no face, no text, no frame, no glow or cast shadow. Composition: single isolated sprite centered on a square canvas with generous transparent padding. Genuine RGBA transparent background, including all spaces between disconnected elements. No checkerboard baked into image, no black or white background, no text, no labels, no watermark. This is one asset, not a sheet.

### stripe_vertical

Use case: stylized-concept. Asset type: production 2D Unity match-3 tropical fruit sprite. Input images: the supplied existing blueberry, green apple and orange sprites are STYLE REFERENCES ONLY. Match their bright saturated casual mobile game illustration: soft sculpted 2.5D volume, crisp clean antialiased edges, chunky rounded-square proportions, glossy highlight from upper left, warm simple shading, no dark outline. Primary request: A reusable VERTICAL STRIPE OVERLAY sprite, NOT a complete fruit. Exactly three thick parallel vertical ivory vanilla cream ribbons with warm pale golden shaded right edges and glossy white top left highlights, gently curved at their ends to suggest the face of a rounded-square fruit tile. Clear bottom-to-top orientation, no horizontal stripe. The three ribbons are separate, with completely transparent gaps revealing the existing fruit beneath. Bounds centered in the middle 74% of the canvas, matching a rounded square icon. NO fruit body, no leaf, no face, no text, no frame, no glow or cast shadow. Composition: single isolated sprite centered on a square canvas with generous transparent padding. Genuine RGBA transparent background, including all spaces between disconnected elements. No checkerboard baked into image, no black or white background, no text, no labels, no watermark. This is one asset, not a sheet.

### wrapped_overlay

Use case: stylized-concept. Asset type: production 2D Unity match-3 tropical fruit sprite. Input images: the supplied existing blueberry, green apple and orange sprites are STYLE REFERENCES ONLY. Match their bright saturated casual mobile game illustration: soft sculpted 2.5D volume, crisp clean antialiased edges, chunky rounded-square proportions, glossy highlight from upper left, warm simple shading, no dark outline. Primary request: A reusable WRAPPED FRUIT OVERLAY sprite, NOT a complete fruit. A glossy translucent turquoise cellophane candy wrapper with small folded twisted wrapper tails on the left and right and a fine warm golden ribbon crossing near its perimeter, designed to sit over a rounded-square fruit tile. Keep the large central rounded-square window COMPLETELY TRANSPARENT so the underlying existing fruit and its original color remain clearly visible. Only draw glossy cyan cellophane folds along the edges and two compact side twists plus a little gold ribbon knot at the upper right. Chunky simple game-ready forms with minimal details, strong silhouette readable at 48 pixels. No fruit body, no writing, no scene, no ground shadow. Composition: single isolated sprite centered on a square canvas with generous transparent padding. Genuine RGBA transparent background, including all spaces between disconnected elements. No checkerboard baked into image, no black or white background, no text, no labels, no watermark. This is one asset, not a sheet.

### color_bomb_cacao

Use case: stylized-concept. Asset type: production 2D Unity match-3 tropical fruit sprite. Input images: the supplied existing blueberry, green apple and orange sprites are STYLE REFERENCES ONLY. Match their bright saturated casual mobile game illustration: soft sculpted 2.5D volume, crisp clean antialiased edges, chunky rounded-square proportions, glossy highlight from upper left, warm simple shading, no dark outline. Primary request: One complete COLOR BOMB special fruit game sprite. A chunky rounded-square dark chocolate cacao truffle with softly rounded corners, covered by a generous scattering of colorful glossy fruit seed gems: lime green, blueberry blue, grape purple, peach pink, orange and bright yellow. A small vivid green tropical cacao leaf and short warm brown stem at top. Dark rich chocolate base makes all six bright gem colors readable. Friendly and delicious, no face. Clear compact silhouette and broad simple highlights, readable at 48 pixels. No fuse, no military bomb, no text, no frame, no background or ground shadow. Composition: single isolated sprite centered on a square canvas with generous transparent padding. Genuine RGBA transparent background, including all spaces between disconnected elements. No checkerboard baked into image, no black or white background, no text, no labels, no watermark. This is one asset, not a sheet.

