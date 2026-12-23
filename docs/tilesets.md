# Tilesets et palettes

Planches de tuiles (`Assets/Tilesets/`), tuiles (`Assets/Tiles/`) et palettes de la Tile Palette. Règles d'import : `.claude/rules/unity-assets.md`. Procédures de peinture : voir `docs/editeur.md`.

- Import commun : 32 PPU, Point, sans compression, sans mipmaps ; planches de plus de 4096 px de haut coupées en morceaux ≤ 4096 px (max 4096, pour le Web).
- Sprites : `<planche ou morceau>_N`, numérotés de haut en bas ; cases vides ignorées.
- Tuiles posées dans la palette à (colonne, −rangée) : même disposition que la planche, un bloc entier se peint d'un coup.
- Planches et tuiles `DBZOnline/` et `DBZOnline2/` hors Git (Plastic seul), voir `.claude/rules/git.md`.

## Vue d'ensemble

| Planche | Lieu / contenu | Cases | Tuiles | Palette |
|---|---|---|---|---|
| `Tiles1.png` | Overworld | — | ~1100 `Tiles1_N` | `Tiles1Palette` |
| `Tiles2.png` | Autre Monde (Serpent, Enma, Kaio) | 14×56 | 677 `Tiles2_N` (`Tiles/Tiles2/`) | `Tiles2Palette` |
| `Tiles3.png` | ferme / Red Ribbon / Capsule | 14×34 | 391 `Tiles3_N` (`Tiles/Tiles3/`) | `Tiles3Palette` |
| `Tiles4.png` | falaises / murs / arbres | 14×71 | 567 `Tiles4_N` (`Tiles/Tiles4/`) | `Tiles4Palette` |
| `Pyramide.png` | pyramide à étages | 23×19 | 365 `Pyramide_N` (`Tiles/Pyramide/`) | `PyramidePalette` |
| `PalaisVoyante.png` | palais de la voyante + arène | 13×22 | 222 `PalaisVoyante_N` (`Tiles/PalaisVoyante/`) | `PalaisVoyantePalette` |
| `MuscleTower.png` | Muscle Tower (Ruban Rouge) | 7×10 | 40 `MuscleTower_N` (`Tiles/MuscleTower/`) | `MuscleTowerPalette` |
| `L20/` (`L20a`, `L20b`) | labo Dr Gero, donjon, bâtiments… | 14×172 | 1522 `Tile` (`Tiles/L20/`) | `L20Palette` |
| `L23/` (`L23a`, `L23b`) | vaisseau de Babidi, intérieur de Buu… | 14×170 | 1363 `Tile` (`Tiles/L23/`) | `L23Palette` |
| `DBZOnline/` (`T0…T9`) | ancien DBZ Online | — | ~22 750 `Tile` (`Tiles/DBZOnline/T0…T9/`) | `T0Palette…T9Palette` |
| `DBZOnline2/` (`D4…D13`) | ancien DBZ Online (2) | — | 10 138 `Tile` (`Tiles/DBZOnline2/D4…D13/`) | `D4Palette…D13Palette` |

## Tiles1

- Planche de l'Overworld, fond transparent ; ~1100 tuiles `Tiles1_N` + `Tiles1Palette`.
- Cases ajoutées après découpage : `DBZ > Mettre à jour la palette`, voir `docs/editeur.md`.

## Tiles2

- Autre Monde (Chemin du Serpent, Enma, planète de Kaio) ; 14×56 cases ; vert (0,255,0) rendu transparent.
- 677 `Tiles2_N` + `Tiles2Palette`.

## Tiles3

- Ferme / Red Ribbon / Capsule ; 14×34 cases ; 391 sprites `Tiles3_N`.
- Fond vert (0,200,0) **démélangé** : fond → transparent ; verts purs plus foncés reliés au fond (ombres) → noir semi-transparent (0,140,0) = 30 % ; halos (r,200,b) → lumière semi-transparente.
- Fenêtres (lumières jaunes) et fumées (blanches) démélangées aussi (zones fixes, alpha minimal).
- Bords anticrénelés des tentes / logos RR (zone y 640-830) : couleur du voisin du dessin + alpha.
- (0,120,0) et verts du maïs gardés opaques.
- Planche d'origine gardée : `Tiles3_original.png`.
- `Tiles3Palette` : copie vidée de `Tiles2Palette`.

## Tiles4

- Planche de l'utilisateur 448×2272 = 14×71 cases (falaises, murs, arbres).
- Bandeau « Haut2 » retiré, noir pur → transparent.
- 567 sprites `Tiles4_N`, max 4096 ; `Tiles4Palette`, tuiles à (colonne, −rangée).

## Pyramide

- `Pyramide.png` : 736×608 = 23×19 cases, fond transparent : pyramide à étages complète, assemblée depuis les tuiles pyramide de `Tiles4` (rangées 26-31) + dessus / côtés / arrière / escalier dessinés.
- Vue de trois quarts du sud, plan carré 23×23, profondeur écrasée de moitié : retrait de 2 cases sur les côtés, 1 rangée avant / arrière.
- 365 `Pyramide_N` + `PyramidePalette` (même disposition que la planche : sélectionner tout le bloc et peindre d'un coup).

## Palais de la voyante

- `PalaisVoyante.png` : **planche unique du lieu**, 416×704 = 13×22 cases, fond transparent ; import mesh Full Rect.
- Rangées 0-9 : palais à dômes violets (PixelLab `create_image_pro`, style `Tiles3`, échelle maison `Tiles3` + Goku : porte 1,5×2 cases, mur 2 cases ; décalé de 16 px pour que le passage de la porte soit la colonne 6).
- Rangées 10-21, col. 0-10 : arène ronde sur l'eau, dalles 16 px (240,232,224) / (248,248,248) / (184,184,184), 11 cases de diamètre, rebord avant, fond transparent à poser sur l'eau.
- Col. 12, rangées 10-11 : porte ouverte (2 tuiles à poser sur la porte, colonne 6 rangées 6-7 du palais, via `TileSwitch`).
- 222 `PalaisVoyante_N` + `PalaisVoyantePalette` (même disposition que la planche : palais + arène + porte ouverte). ⏳

## Muscle Tower

- `MuscleTower.png` : **planche unique du lieu**, 224×320 = 7×10 cases, fond transparent ; import Full Rect.
- Tour de l'armée du Ruban Rouge (PixelLab `create_image_pro` 192×344, style = silo + tente RR de `Tiles3`, échelle Goku) ; neige du pied retirée (bas de tour en arc net, briques prolongées), neige des rebords / du toit gardée.
- Tour = col. 0-3 × rangées 0-9 (frontière de cases au milieu de la porte).
- **Porte fermée** = `MuscleTower_35` / `_36` (rangée 9, col. 1-2, dans la tour) ; **porte ouverte** = `MuscleTower_38` / `_39` (col. 5-6, rangée 9 : battants rabattus, intérieur sombre).
- 40 `MuscleTower_N` + `MuscleTowerPalette` (même disposition que la planche, copie vidée de `PalaisVoyantePalette`). ⏳

## L20

- Planche de l'utilisateur `Desktop/Game Data PNG/M/l20.png` : 448×5504, 14×172 cases, sections titrées (labo Dr Gero, donjon, bâtiments, véhicules, Hoho, maison, désert, statues, sol).
- Fond bleu (175,225,253) → transparent ; quadrillage blanc / gris des cases vides retiré (aussi sur les cases à moitié dessinées) ; 9 rangées de bandeaux de titre vidées (gardées en séparateurs) ; noir pur gardé (contours).
- Coupée à 4096 px : `L20a` (rangées 0-127), `L20b` (128-171) ; import mesh Full Rect ; sprites `L20a_N` / `L20b_N` (1151 + 371).
- 1522 `Tile` + `L20Palette` (morceaux empilés = disposition de la planche, copie vidée de `D4Palette`), dans Git. ⏳

## L23

- Planche de l'utilisateur `Desktop/Game Data PNG/M/l23.png` : 448×5440, 14×170 cases (vaisseau de Babidi, planète des Dieux, donjon Bandits, intérieur de Buu, maison de Buu).
- Fond turquoise (51,204,204) → transparent ; quadrillage noir des cases vides retiré (traits noirs du bord touchant le turquoise) ; 5 rangées de bandeaux vidées ; noir des dessins gardé (fond noir du tentacule).
- `L23a` (rangées 0-127, 1076 sprites), `L23b` (128-169, 287) ; mêmes réglages que `L20`.
- 1363 `Tile` + `L23Palette` (même principe que `L20Palette`). ⏳

## DBZOnline (T0…T9)

- Planches `t0…t9` de l'ancien DBZ Online (tiles de Ludo, source `Desktop/03 Personnel/Projets/NewDbzet&/DBZ_Online_src`) ; `t10` non reprise (choix de l'utilisateur).
- Noir pur (0,0,0) → transparent ; coupées à 4096 px (128 rangées) : `T0`, `T1`, `T2a-c`, `T3a-c`, `T4`, `T5`, `T6a-b`, `T7`, `T8a-d`, `T9a-d` (`t9` : 12 col., 2 px du bas perdus).
- Sprites `<morceau>_N` (cases vides ignorées).
- ~22 750 `Tile` dans `Tiles/DBZOnline/T0…T9/` + `T0Palette…T9Palette` : une palette par planche, morceaux empilés dans l'ordre = disposition de la planche d'origine ; copies vidées de `Tiles2Palette` ; doublons gardés.
- `T1_14` / `T1_15` (neige) et bords de neige `T1` : marqués pour les traces de pas, voir `docs/monde.md`.

## DBZOnline2 (D4…D13)

- Planches `4…13.png` de `Desktop/DBZ Online - Graphismes/tilesets`, déjà transparentes.
- **Ombres = noir semi-transparent dans le PNG** (surtout alpha 77 = 30 %), rendues telles quelles par Unity.
- Coupées à 4096 px : `D4a-b`, `D5`, `D6`, `D7a-b`, `D8a-b`, `D9`, `D10`, `D11a-c`, `D12`, `D13` (384 px, 12 col., halos lumineux).
- `D11` : alpha ≥ 240 → 255 (planche à 99 % d'opacité) ; pixels alpha 0 remis à (0,0,0,0).
- Import **mesh Full Rect** (garde les pixels presque transparents) ; cases gardées dès 1 pixel non transparent (cases d'ombre seule comprises) ; sprites `<morceau>_N`.
- 10 138 `Tile` dans `Tiles/DBZOnline2/D4…D13/` + `D4Palette…D13Palette` (même principe que `DBZOnline/`). ⏳

## Tuiles de collision et de niveau

- `CollisionsPalette` : voir `docs/editeur.md` (disposition) et `docs/monde.md` (effets).
- `Tiles/Collisions/` : 22 `CollisionTile` : `collision_plein`, `collision_mur_*` (4), `collision_coin_*` (4), `collision_sens_unique_*` (4), `collision_eau`, `collision_eau_mur_*` (4), `collision_eau_coin_*` (4).
- `Tiles/Niveaux/` : `niveau_0`, `niveau_1`.
- Tuiles animées (`Tiles/Animated/`, `AnimatedPalette`) : voir `docs/editeur.md`.

## Pistes

- Palais de la voyante : bords du lac à ajouter dans la même planche / palette, même vue et même échelle (référence : maison `Tiles3` + Goku).
- Optimisation Web : le poids = planches **utilisées** par scène (1 tuile peinte → tout le morceau chargé, 448×4096 sans compression ≈ 7 Mo) ; repère < 150-200 Mo de planches par scène ; outil proposé : menu `DBZ` listant planches utilisées + poids par scène ; si trop lourd : regrouper les tuiles utilisées (Sprite Atlas).
