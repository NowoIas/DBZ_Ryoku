# Effets visuels

Effets de sol (eau, traces brûlées, vent, traces de pas) et effets de transformation.

## Marques de tuiles (alpha de `Tile.color`)

Une tuile est marquée dans son propre fichier (`Tile.color` + `LockColor`) : la marque vaut partout où la tuile est peinte, sans toucher aux scènes. Marque = 255 − alpha. Le shader `TilemapEffects` remet l'alpha à 1. Après marquage : `RefreshAllTiles`. Pas de menu de marquage : Claude marque sur demande.

| Marque | Alpha | Rôle | Tuiles marquées |
|---|---|---|---|
| 1-8 | 247-254 | feuillage qui prend le vent | sapin `Tiles1_193`, `205-207`, `216-218` ; arbre touffu `Tiles1_139-141`, `152-154` ; grand feuillu à tronc bleuté `Tiles3_36`, `48-50`, `58-60` et `D4a_10`, `21-23`, `32-34` ; arbre conique `D4a_1379-1385` |
| 9 | 246 | eau (vagues) | 119 tuiles (62 `Tile`, 57 animées) : eau de `Tiles1` (dont 42 animées), mer / rivages `T0` (dont 15 animées), bassin `T3a_1076…1221` |
| 10 | 245 | neige (traces de pas) | `T1_14`, `T1_15` (planche `Tilesets/DBZOnline/T1`) ; bords `T1_39`, `70`, `71`, `74`, `75`, `77`, `83`, `87`, `132`, `133`, `134`, `148` (avec masque) |
| 11 | 244 | sable clair (traces de pas) | `Tiles1_579` |
| 12 | 243 | sable foncé (traces de pas) | `Tiles1_531` |

- Tuile animée (`RandomStartAnimatedTile`) : la marque est dans son champ `color`, remis par son `GetTileData` (eau seulement ; le vent ne peut pas marquer une tuile animée sans modifier la classe).
- Marques 10-19 réservées aux sols à traces (`Footprints`) ; 10-12 utilisées.
- Plages animées (sable + vagues) : gardent la marque eau 246, leur sol est donné par `GroundMasks.asset` (voir Traces de pas).

## Shader `TilemapEffects`

- Fichier `Assets/Shaders/TilemapEffects.shader` (« DBZ/Tilemap Effects ») : copie du `Sprite-Lit-Default` d'URP 17.6 + blocs « EAU », « VENT », trace brûlée ; à refaire depuis le nouveau Lit si URP change.
- Matériau `Shaders/TilemapEffects.mat` sur `Background` et `Decor 1-3` ; variante `Shaders/TilemapEffectsForeground.mat` (Material Variant, seule surcharge `_ScorchStrength` 0) sur `Foreground 1-3`. Posés dans `Overworld`, `OtherWorld`, `EnmaOffice`, `InsideBuu`.
- Tous les réglages `_…` ci-dessous se font sur le matériau.
- `Scripts/World/WaterRipples.cs` (statique, rien dans la scène) remplit des tableaux globaux du shader, vidés au Play : `_WaterBeams`, `_WaterBeamTimes`, `_WaterBeamExtras` (départ px, distance max px, durée s, nombre d'anneaux ; `x` = vitesse du rayon), `_WaterBeamColors` (rgb = bout de trace, `w` = décalage de la trace).
- **8 places** partagées par rayons, projectiles, vol, anneaux et taches (`WATER_BEAM_COUNT` du shader = `MaxBeams`) ; place la plus ancienne reprise d'abord.
- Repère du sol (vue de trois quarts) : hauteur écran ÷ `_Flatten` 0,7 ; à respecter pour tout nouvel effet au sol.

### Eau : reconnaissance

- Vagues seulement sur une tuile marquée eau (alpha 246) **et** sur les pixels du bleu exact `_WaterColor` (88,168,248). Fenêtres, vitres et autres bleus identiques non marqués : pas de vagues ✅
- 66 710 cases de `Background` + 1 282 de `Decor 1` marquées dans `Overworld`.
- Bleu exact mais pas de l'eau (non marqués) : fenêtres, dômes Capsule, public du tournoi `D8`, glace `T5`, pans bleus sur jaune `T0` / `D7a`, demi-disques `T2a` / `T2b` / `D4a`.
- Nouvelle tuile d'eau (ou eau d'une autre planche) : à marquer par Claude, sinon pas de vagues.

### Eau : rayons

- `KamehamehaBeam.makesWaterRipples` (coché par défaut, tous les rayons) ; `WaterRipples.SetBeam(rayon, début, fin, cellsPerSecond, couleur, décalage)` chaque image, `EndBeam` au relâchement / à la destruction.
- V qui suit le bout du rayon pendant qu'il avance (instant de passage du bout calculé en chaque point) : `_BeamWakeRange` 40 px, `_BeamWakeDuration` 0,8 s (0 = pas de V), départ `_WaveStart` ✅
- Derrière, vagues parallèles au rayon tenu : traits clairs `_CrestColor` (144,200,248), au pixel, qui s'éloignent : `_WaveSpeed` 32 px/s, `_WaveLength` 12, `_WaveRange` 48, `_WaveDash` 6, `_WaveStart` 6 ; éteintes ~1,5 s après la fin ✅
- Un rayon à moins de 1,5 case de l'eau la fait aussi onduler.
- Rayons horizontaux : vagues à 70 % de l'écartement (repère du sol).

### Eau : projectiles

- `Projectile.makesWaterRipples` (coché par défaut : Ki Blast, Burning Blast, Volleyball, tirs ennemis) ; `WaterRipples.SetProjectile(projectile, départ, position[, startPixels, rangePixels, duration])` chaque image, `EndProjectile` à la destruction ; 0 = réglages du matériau.
- Sillage en V : une vague par côté partie de chaque point au passage, écartement rapide puis ralenti : `_WakeRange` 28 px, `_WakeDuration` 0,6 s, `_WakeStart` 3 px ; pas d'anneau à l'impact ✅

| Source | Sillage | Anneaux à l'explosion |
|---|---|---|
| `BigBangBall` | depuis le bord de la boule : `wakeStartPixelsSmall` 10 / `wakeStartPixelsFull` 28, `wakeSpreadPixels` 30, `wakeDuration` 1,2 s | 2, `ringMaxPixels` 80 (petite boule 70 %), `ringDuration` 1,2 s ; rien en bout de portée ni pendant la charge |
| `GenkidamaBall` (Genkidama, Masenko) | rien pendant le vol | `ringCount` 3, `ringStartPixels` 24, `ringMaxPixels` 128, `ringDuration` 1,5 s |
| `DragonFist` | tête à l'aller (de Gogeta jusqu'au bout, fini au début de l'impact) : `wakeStartPixels` 12, `wakeRangePixels` 32, `wakeDuration` 0,6 s ; rien au retour ni à la morsure | — |

- Anneaux : `WaterRipples.AddRing(centre, départ px, max px, durée, anneaux)`, écart `_RingSpacing` 10 px, traits fixes autour du centre, ellipses (repère du sol).
- Case `makesWaterRipples` sur chaque prefab. Big Bang, Genkidama, Masenko ⏳ ; Poing du dragon ✅

### Eau : vol

- `Scripts/Player/FlightWaterWake.cs` sur le prefab `Player` : sillage en V sous le joueur en vol ; chaque ligne droite = un `SetProjectile`, fini à chaque arrêt / virage ; sur place : rien ; fantôme de Gotenks (`PlayerController.IsGhost`) : rien ✅
- Réglages : `wakeStartPixels` 6, `wakeRangePixels` 32, `wakeDuration` 0,8 s, case `makesWaterRipples`.

### Eau : relief (vue de trois quarts)

- Fonction `CrestShade` : bord face à nous (bas) 3 px dont 2 en écume `_FoamColor` (208,232,248), côtés 2 px, dos (haut) 1 px ; 1 px de moins en fin de vie ; côtés défaits en pointillés les premiers, bas le dernier ✅ (modèle : planche `masenko_impact`).

### Trace brûlée des rayons

- Fonction `BeamScorch` (rayons seuls) ; `_ScorchStrength` 0 = coupée ; ni sur l'eau ni sur les `Foreground` ✅
- Bande sous le rayon, repère du sol : `_ScorchWidth` 5 px (largeur irrégulière), sol × `_ScorchColor` (89,71,56) à `_ScorchStrength` 0,8, braises `_EmberColor` qui clignotent au début, effacée par grains (bords d'abord) en `_ScorchDuration` 2 s.
- Rayons gauche / droite : bande descendue de `_ScorchDrop` 14 px d'écran (× |direction x|) ; haut / bas inchangés ✅
- Décalage par rayon : `KamehamehaBeam.scorchDropPixels` (−1 = `_ScorchDrop` ; Final Flash / Yakon 20), envoyé dans `_WaterBeamColors.w` (÷ `_Flatten`).
- Bout teinté discrètement de la couleur du rayon : centre de la bande, `_ScorchTipPixels` 32 px derrière le bout, force `_ScorchTipStrength` 0,35, refroidi en `_ScorchTipCool` 0,35 s ; couleur `KamehamehaBeam.scorchTipColor` : cyan (96,248,248), Final Flash / Yakon (248,208,0), Makankosappo (222,0,140) ⏳
- Poing du dragon (`DragonFist`) : même trace, sous la tête à l'aller seulement, dans la même place que son sillage d'eau (`SetProjectile(…, scorchStartPixels)` → `_WaterBeamExtras.w` > 0) ; champs `scorchesGround`, `scorchStartPixels` 16, `scorchTipColor` or, `scorchDropPixels` −1 ; demande `makesWaterRipples` ⏳
- `_AshColor` présent, sans effet (`ash` à 0).
- Version « sillon » (creusée) sauvegardée dans `.claude/sauvegardes/2026-12-03_sillon_rayons/` : recopier le `.shader` pour y revenir.

### Tache brûlée des explosions

- `WaterRipples.AddScorch(centre, rayon px, durée)` = place de type 4 ; tache ronde en ellipse (repère du sol), bord irrégulier (tirage tous les ~6 px de tour), mêmes couleur / grains / braises que la trace des rayons ; ni eau ni `Foreground` ✅
- Champs par prefab : `scorchesGround`, `scorchRadiusPixels` 40, `scorchDuration` 3 s.
- Genkidama / Masenko (`GenkidamaBall`) : tache descendue de `scorchDropPixels` 12 px sous le centre de l'explosion ⏳
- Big Bang (`BigBangBall`) : seulement s'il explose ; petite boule : rayon ÷ 2 ; pas de décalage.

### Vent dans les feuillages

- Blocs « VENT » du shader ; s'applique aux tuiles marquées 1-8 (voir table des marques), sur tous les calques où le matériau est posé.
- Seules les extrémités bougent : un pixel bouge s'il a du vide à moins de `_WindEdge` 2 px à gauche ou à droite (vide = transparent ou ombre dessinée `_WindShadowColor` (64,64,64)) ; il glisse alors de `_WindPixels` 1 px vers la droite en va-et-vient.
- Rythme : `_WindSpeed` 2,5 (≈ 2,5 s par cycle), `_WindAmount` 0,35 (part du temps décalé).
- Par branche = tranche de `_WindBranch` 6 px de haut × 16 px de large : seule une part `_WindShare` 0,3 bouge (tirage fixe), chacune à son moment (retard fixe tiré au hasard) ; l'intérieur de l'arbre ne bouge pas.
- Le décalage lit le pixel voisin dans la planche (dérivées des UV, tuiles retournées comprises) ; planches en maillage Tight + extrusion 1 px.
- Un pixel de vide ne change que si une pointe vient s'y poser (les ombres des arbres `Tiles3` / `D4a` restent fixes).
- Limite : au bord extérieur, risque d'1 px de la case voisine de la planche si elle est pleine.
- Cases de tronc jamais marquées. Non retenus : palmiers, arbres ronds, buissons, cyprès, maïs.
- Sapin ✅ ; autres arbres ⏳ ; suite prévue : l'herbe.

## Sillage d'air en vol (`FlightWind`)

- Shader `Assets/Shaders/FlightWind.shader` (« DBZ/Flight Wind », tout calculé, aucune image) + `Shaders/FlightWind.mat` ✅
- `Scripts/Player/FlightWindEffect.cs` sur le prefab `Player` : crée au lancement un enfant `FlightWind` (carré `sizeCells` 3, `MeshRenderer`, foreground/51 = devant le joueur en vol) ; envoie chaque image (`MaterialPropertyBlock`) l'image affichée du joueur (`sprite.texture`, `sprite.rect`, pivot), la direction et l'intensité ; case `showsWind`.
- Seulement quand le joueur avance en vol : apparition 0,1 s, disparition 0,15 s ; sur place ou en fantôme : rien.
- Traits d'1 px collés à la silhouette (transparence du sprite lue) : un pixel vide porte un trait s'il longe le corps (corps à 1 px sur le côté) ou s'il est derrière lui à moins de `_TrailLength` 24 px (recherche vers l'avant, 32 px max) ; jamais sur le corps ni devant.
- Réglages : `_LaneShare` 0,5 (part des lignes), `_DashLength` 6, `_DashPeriod` 11, `_Speed` 120 px/s, fondu vers l'arrière en 3 paliers, `_Color` blanc alpha 0,75.
- Pistes non essayées : liseré de vent sur la silhouette (shader du sprite), aura de Ki, traînée de copies.

## Traces de pas (`Footprints`)

### Fonctionnement

- `Scripts/Player/Footprints.cs` sur le prefab `Player` : au sol, hors fantôme, niveau 0 seulement ; ennemis : pas de traces.
- Une empreinte tous les `minStepPixels`-`maxStepPixels` 7-9 px, pied gauche puis droit à ±`footSpacingPixels` 3 px de la ligne de marche, `jitterPixels` 1 au hasard ; pieds `feetBelowCenterPixels` 13 px sous le centre (haut / bas : remontés de `verticalRaisePixels` 3).
- Durée `minLifetime`-`maxLifetime` 1-1,5 s, puis effacée par grains en `fadeDuration` 0,5 s (images de la planche).
- `maxFootprints` 100 (pool, plus ancienne reprise) ; objets sous `Footprints` (racine de scène) ; background/5 (au-dessus des `Decor 1-3` et `Destructibles`, sous les zénis).
- Calques lus `groundLayers` : `Background`, `Decor 1`, `Decor 2`, `Decor 3`, triés du plus haut affiché au plus bas.
- Pointe et talon vérifiés aussi (`footEndPixels` 3 px de part et d'autre du centre, dans le sens de la marche) : empreinte posée seulement si les 3 points sont un sol à traces.
- Neige ✅ ; sable et décor peint par-dessus ⏳

### Sols (`Footprints.groundTypes`)

| Sol | Marque | Planche | Couleurs |
|---|---|---|---|
| Neige | 10 | `footprints` | celle de l'image util. |
| Sable clair | 11 | `footprints_sable` | (232,170,108) / (216,148,88) / (192,124,68) |
| Sable foncé | 12 | `footprints_sable_fonce` | (190,116,64) / (172,100,52) / (148,82,36) |

- Entrée = {`name`, `mark`, `upSprites`, `downSprites`, `leftSprites`, `rightSprites`}, tableaux remplis par Claude.
- Planche `Sprites/Effects/footprints.png` : 48×256, cases 8×8, pivot centré, non tournée ; rangées haut / bas / gauche / droite × 8 empreintes (`g0-3` pied gauche, `d0-3` droit : talon effacé, plus enfoncée, pointe vers l'extérieur) ; colonnes = 6 étapes (0 entière, 1-5 effacées) ; sprites `<planche>_<dir>_<pied><n>_<étape>`. Les planches de sable = même planche recolorée, mêmes découpage et noms.
- Sable plein peint d'`Overworld` : `Tiles1_579` clair (2 438 cases), `Tiles1_531` foncé (911 cases), sur `Background`. Neige : `T1_14` / `T1_15`, 3 296 cases de `Background` (x 131-442, y 224-310).
- Nouvelle tuile de neige / de sable : à marquer ou à ajouter au masque par Claude.

### Masques au pixel (`GroundMasks`)

- `Assets/Tiles/GroundMasks.asset` (`Scripts/World/GroundMaskSet.cs`, ScriptableObject), champ `Footprints.groundMasks` ; par tuile : 32 rangées de bits `groundRows` (sol / vide) + `Entry.mark` (sol de la tuile) ; 487 entrées, 303 Ko.
- Bords de neige `T1` (marqués 10) : masque généré depuis `T1.png` ; neige = pixel opaque avec bleu ≥ 200 et bleu ≥ rouge − 8, vide = transparent, reste = roche.
- Plages animées (sans marque de sol) : bits = pixels de la palette du sable plein sur toutes les images de l'animation, le reste = solide ; clair 11 : `Anim_Tiles1_573`, `575`, `545 1`, `547` ; foncé 12 : `Anim_Tiles1_570`, `572`, `542`, `544`.
- Couvercles = entrées de marque 0 : décor peint sur un sol à traces (herbe…) ; pixel dessiné (alpha ≥ 128) sur au moins une image = pas de trace, vide ou ombre semi-transparente = sol du dessous.
- Lecture, du calque le plus haut au plus bas, au pixel sous le point testé : entrée du masque d'abord (sol → ce sol ; vide → calque du dessous ; solide / roche / couvercle → rien) ; sinon marque de la tuile (marquée sans masque, ex. `T1_14` / `T1_15` → sol partout) ; tuile non marquée → calque du dessous.
- Masque lu sans rotation : tuiles retournées / tournées sur la carte non prises en compte.
- Outil `DBZ > Mettre à jour les masques de traces` (`Scripts/Editor/GroundMaskUpdater.cs`) : ajoute en couvercle chaque tuile des scènes ouvertes posée sur un sol à traces et absente des masques ; à relancer après avoir peint du décor sur du sable / de la neige ; voir `docs/editeur.md`.

### Limites

- Une empreinte peut passer par-dessus un bord de `Decor` peint sur une case de neige.
- Sous une ombre dessinée, l'empreinte s'affiche sans ombre (traces au-dessus des `Decor`).
- Vu dans des captures : traits bleus / orange d'1 px sur le sable et l'eau (rendu 960×540 ×1, probablement l'aperçu seulement) ⏳

## Cailloux de transformation (`TransformationRocks`)

- `Scripts/Player/TransformationRocks.cs` sur le prefab `Player`, lancé par `PlayerController.Transformation()` : `Begin(palier, niveau, durée, rythme)` avant l'animation (durée = `PlayerController.TransformationDuration(framesPerSecond)`, clip `transform` de la forme actuelle), `End()` après ; à la mort, `End()` les fait tomber tout de suite.
- Champ `mode` : **`RiseAndShatter`** (actuel) ; autres modes gardés dans le code : `FloatingRocks`, `ShardsAtEnd`, `ShardsDuring`.
- Réglages des autres modes : `FloatingRocks` = anneau aplati (0,7) 16 px sous le centre, 3 / 5 / 6 / 8 cailloux par palier (16-26 px), départs étalés 0,35 s, image 0 0,08 s puis 1 ↔ 2 toutes les 0,18 s, chutes étalées 0,15 s, image 3 0,1 s ; `ShardsAtEnd` = éclats seuls à la fin (12 img/s) ; `ShardsDuring` = `count` gerbes d'éclats en continu, pause `burstPause` 0,05-0,3 s, premières étalées sur 0,35 s.
- `RiseAndShatter` : toujours 2 cailloux, un de chaque côté, jamais pile devant : places à 180° + / 360° − `riseSideAngleDegrees` 20°, ±`riseAngleJitterDegrees` 5°, à 16-22 px, un peu en avant (devant le perso et son aura) ⏳
- Chaque caillou sort du sol (`transfo_cailloux_rocher_0`, une image de transformation ; sorties étalées sur `riseStartShare` 25 % du début), monte en ralentissant jusqu'à `riseHeightPixels` 8 (`rocher_1` ↔ `rocher_2`, une image de caillou par image de transformation), retombe en `fallDuration` 0,08 s, `rocher_3` pendant `riseLandDuration` 0,05 s, puis éclats `eclat_0…3` à 12 img/s ; chute calée pour que les éclats finissent avec la transformation ; ombre au sol.
- Anneau centré 16 px sous le centre de la case (pieds), aplati 0,7 ; caillou devant le perso (ordre +1) s'il est à moins de 8 px au-dessus du centre de l'anneau, sinon derrière (−1) ; ombre toujours à l'ordre −2 (jamais devant l'aura).
- Aucun caillou sur une case `BlocksLanding` (eau, montagne, plein). Retour, fantôme, fusion : rien.
- Exclusions `CharacterData.stagesWithoutRocks` : Piccolo [1] Noweight, Gohan ado [2] Sayaman, Goku [3] SSJ4, Gogeta [3] SSJ4 (le Blue a des cailloux).
- Planche `transfo_cailloux` : voir `docs/assets.md`.

## Éclairs de transformation (`TransformationLightning`)

### Fonctionnement

- `Scripts/Player/TransformationLightning.cs` sur le prefab `Player` : enfants `TransformLightningBack` / `TransformLightningFront` aux pieds (`feetOffset` −0,5), ordre du joueur ∓1 ; `Begin` par `PlayerController.Transformation()`, images à `framesPerSecond` × vitesse réelle de la transformation ÷ `sourceFramesPerSecond` (reste calé) ; fin jouée seule après l'animation ; `Stop` à la mort.
- Fiche : `CharacterData.transformLightnings`, une case par palier atteint (classe `TransformLightning`, case vide = rien) :

| Champ | Rôle |
|---|---|
| `backFrames` / `frontFrames` | images derrière / devant le perso (`null` = image vide) |
| `framesPerSecond` | rythme des images |
| `sourceFramesPerSecond` | rythme de transformation pour lequel l'effet est calculé (6) |
| `leadTime` | avance de l'effet (s) : la transformation attend, perso immobile tourné vers le bas sur `Idle` ; 0 = sans attente |
| `groundFrames`, `groundFramesPerSecond` (30), `groundDelay` | effet au sol (cratère) posé à `groundDelay` s |

- Effet au sol : objet `TransformGround` (`OneShotEffect`) qui reste sur place, background/5 (`groundSortingLayer` / `groundSortingOrder`), `groundRaisePixels` 2 ; niveau 0 seulement, pas sur une case `BlocksLanding` ; mort avant l'impact : rien.
- Limite connue : l'éclair et ses restes suivent le perso s'il marche avant la fin (≈ 3 s).

### Effets branchés

| Perso / palier | Effet | Réglages | Statut |
|---|---|---|---|
| Goku [2] SSJ3, Vegeta [2] SSJ2, Trunks [2] SSJ2 | éclairs or (pixelfx `lightning/electrified`, sans contour du corps) : arcs qui rampent, étincelles, décharges au sol, 2 secousses, lueur derrière ; planches `goku_ssj3_eclairs_back` / `_front`, `vegeta_ssj2_eclairs_back` / `_front` (identiques ; Trunks = celles de Vegeta) | 12 img/s (16 + 3 de fondu), source 6 | ✅ (or retenu le 23/12/2026 ; bleus dans `.claude/sauvegardes/2026-12-03_eclairs_bleus/`) |
| Goku [3] SSJ4 | rayon de lune : voile noir (4,3,10) à 30 %, ovale 240×264 centré sur Goku ; lune en haut à droite (≈ 2,6 cases à droite, 5 au-dessus) à aura rouge ; rayon en traits pointillés en éventail parti à 0,4 s, touche Goku à 0,72 s (petit éclat pâle) et lance la transformation, rougit jusqu'à l'image 4, puis lune et voile s'éteignent ; tout derrière Goku | `backFrames` 86 images `goku_ssj4_lune_N`, 30 img/s, source 6, `leadTime` 0,72, pas de `frontFrames` ni `groundFrames` | ✅ |
| Gogeta [4] Blue | coup de foudre bleu (pixelfx `lightning/ssj4-strike`, sans flash / fissures / cercle, voile 50 % recentré 16 px au-dessus des pieds) qui frappe Gogeta pendant l'image 4 de `tr1` ; éclair toujours devant | `backFrames` `gogeta_blue_eclair_back_N` (voile compris), `frontFrames` `gogeta_blue_eclair_front_N`, 86 cases, 30 img/s, source 6, `leadTime` 0 ; `groundFrames` `gogeta_blue_cratere_N`, `groundDelay` 0,59 | ✅ (voile recentré ⏳) |

- Planche Blue d'avant le recentrage du voile : `.claude/sauvegardes/2026-12-17_voile_gogeta_blue/`.
- Planches `goku_ssj4_eclair` / `goku_ssj4_cratere` gardées, plus branchées.
- Effets pixelfx : `C:/Users/datat/pixelfx/src/fx/lightning/` (`electrified`, `ssj4-strike` avec options `flash`, `cracks`, `sigil`, `lead`, `veil` (défaut 0,5)).
- Planches et formats : voir `docs/assets.md`.

### Petits éclairs permanents (`FormSparks`)

- `Scripts/Player/FormSparks.cs` sur le prefab `Player` : tant que `PlayerKi.CurrentForm` = `Transformed` et que la fiche a des images pour le palier (`CharacterData.formSparks`, classe `FormSparkSet`, `GetFormSparks(palier)`) ✅
- Salve toutes les `burstInterval` 0,15-0,5 s : 1 éclair (2 avec `doubleChance` 0,33) au hasard sur le corps (±`halfWidthPixels` 7, `heightPixels` 3-26 px au-dessus des pieds), devant le sprite (ordre +1), 2 images de `frameDuration` 1/12 s (vive puis pâle), suit le perso ; 6 éclairs au plus.
- Rien en vol, en fantôme, mort, ni pendant une transformation / un retour (éteints aussitôt).
- Branchés : Goku [2] SSJ3, Vegeta [2] SSJ2, Trunks [2] SSJ2 (planche `form_sparks_or`) ✅. Autres formes (Gohan SSJ2, Gotenks SSJ3…) : remplir `formSparks`.

## Pistes

- Vagues : essai au bassin x 274-280, y 266-272 d'`Overworld` ; suites possibles : autres techniques (toupies, Burning Blast…), vent dans l'herbe, eau des autres planches.
- Traces de pas : autres sols (terre, boue…), traces des ennemis (non demandé).
- Éclairs de transformation : SSJ et SSJ4 restants, arcs discrets permanents en SSJ2 / SSJ3 (shader sur la silhouette), autres persos (Gohan SSJ2, Gotenks SSJ3 : remplir `formSparks`, mêmes scripts sur leur `tr1`).
