# Monde : scènes, caméra, carte, collisions, portes, zénis

## Cadre et vision du jeu
- Genre : action-RPG 2D vue de dessus, déplacement case par case, univers DBZ.
- Références : Zelda (vue), DBZ: Buu's Fury (GBA).
- Projet perso, solo ; cible **Web (WebGL)** ; langue **français** (échanges, commentaires du code, logs).
- Histoire : arc Saiyans → Dragon Ball Super ; départ avec Goku, autres persos jouables.
- Combat en temps réel sur la carte, sans scène de combat.
- Stats : PV, Ki, niveaux, XP (extensible).
- Techniques : coût en Ki, dégâts, arrêtées par les obstacles, parfois destructrices.
- Critique : dégâts ×2 ; seule l'animation change.
- Transformations (SSJ, SSJ2, SSJ3…) : temporaires, Ki consommé en continu, retour automatique à Ki 0.
- Prévu : téléportation, PNJ, dialogues ; contrôles au clavier seul + remappage.

## Scènes

| Scène | Build | Contenu |
|---|---|---|
| `Overworld` | 1re | monde principal sur **une seule carte** (départ) |
| `OtherWorld` | 2e | Chemin du Serpent + planète de Kaio, tileset `Tiles2` (`Tiles2Palette`) ; `Door Overworld` case (0,2) → `Overworld` |
| `EnmaOffice` | 3e | bureau d'Enma (créée par l'util.) |
| `InsideBuu` | 4e | ventre de Majin Buu ; 62 cases peintes sur `CollisionsSol` ; voir `docs/ennemis.md` (Majin Buu, `BellyExit`) |

### Une scène par lieu
- **Une scène par lieu** : intérieur, carte extérieure, planète, menu, carte du monde. On ne regroupe qu'un tout (étages d'une tour).
- Raisons : limites de caméra automatiques, édition simple, Web léger.
- Autre Monde : `OtherWorld`, `EnmaOffice` ; avion / tour à part s'ils deviennent visitables.

### Réglages communs à toutes les scènes
- Les réglages se font **dans les prefabs** (`Prefabs/Common/CameraRig`, `Player`, `HUD`), jamais en surcharge dans une scène.
- Prefab `CameraRig` : lentille 8,4375 (zoom ×2).
- Prefab `Player` : `flySpeed` 12, `meleeHitTime` 0,1, pauses coup / critique / Ki Blast 0,5, `criticalChance` 0,5, `transformFramesPerSecond` 7, `maxKi` 1000.
- Matériaux de tilemap dans les 4 scènes : `Shaders/TilemapEffects.mat` sur `Background` et `Decor 1-3`, `Shaders/TilemapEffectsForeground.mat` sur `Foreground 1-3` (voir `docs/effets-visuels.md`).
- Les 4 scènes ont les mêmes calques que `Overworld` (`Decor 1-3`, `Foreground 1-3`, `Destructibles` en background/4) et le même ordre dans la Hierarchy.
- HUD : prefab identique partout (voir `docs/ui.md`).

### Créer une nouvelle scène
- Poser les prefabs `Prefabs/Common/` : `Player`, `CameraRig`, `HUD`.
- Ajouter un `Global Light 2D` (un seul par scène) et une `Grid` avec : tilemap **`Background`** (obligatoire : sert aux limites de la caméra), `Decor 1-3`, `Destructibles`, `Foreground 1-3`, calques `CollisionMap` (`CollisionsSol`, `CollisionsHaut`), `Niveaux` si besoin.
- Poser les matériaux `TilemapEffects` / `TilemapEffectsForeground` et brancher `explosionPrefab` du `DestructibleTilemap`.
- Ajouter la scène au build (voir `docs/editeur.md`).

### Liaison entre scènes
- Les scènes sont reliées par le prefab `Prefabs/Common/Door` (voir [Portes](#portes)).
- Chaque scène a sa copie des prefabs communs : elle se teste seule.

## Caméra et rendu
- Case : 32×32 px, 32 PPU, filtre Point.
- Pixel Perfect Camera (URP) sur `Main Camera` du prefab `CameraRig` : 32 PPU, résolution de référence 1920×1080 (plafond seulement, laisse tous les zooms possibles).
- **Le zoom se règle par `CM Player Camera` > Lens > Orthographic Size** : la Pixel Perfect Camera prend l'agrandissement entier le plus proche de la lentille.

| Orthographic Size | Zoom | Cases visibles |
|---|---|---|
| 5 | ×3 | 20×11 |
| **8,4375** (réglage actuel, prefab `CameraRig`) | ×2 | 30×17 |
| 16,875 | ×1 | 60×34 |

- Aperçu Game sous ×1 : image réduite par Unity (pixels sautés), pas le vrai rendu.
- À revoir peut-être : portées de détection des ennemis et portées des techniques (8-10 cases) face au champ de vision.
- HUD (`PixelPerfectCanvasScaler`) : même facteur entier que la caméra (×1 : HUD 239×64 px réels). En vue Scene, le HUD (Screen Space Overlay) paraît géant (1 unité par pixel) : normal, on peut le cacher (œil de la Hierarchy).
- Cinemachine 6.6.0 : `CM Player Camera` suit le Player (Position Composer, amorti 0,3, extension Pixel Perfect, Confiner 2D sur `CameraBounds`) ; `CinemachineBrain` sur `Main Camera`.
- `CameraBounds` recalculé au lancement depuis `Background` (`CameraBoundsFromTilemap`) ; même principe pour toute carte.

### Scripts de caméra (`Scripts/Camera/`, namespace `DBZ.CameraSystem`)
- Namespace `DBZ.CameraSystem` et non `DBZ.Camera` (qui masquerait `UnityEngine.Camera`).
- `CameraBoundsFromTilemap` : au `Awake`, `PolygonCollider2D` = rectangle de `Background` (champ vide = tilemap nommé `Background`), puis prévient le Confiner ; clic droit > « Mettre à jour les limites ». `CameraBounds` sur le layer `Default`.
- `CameraFollowPlayer` : au `Awake`, cible = objet de tag `Player`, caméra placée dessus (`PreviousStateIsValid = false`).

## Scène Overworld

### Hiérarchie
```
- CameraRig          (prefab Common/CameraRig)
  - Main Camera      [Camera, AudioListener, UniversalAdditionalCameraData, PixelPerfectCamera, CinemachineBrain]
  - CM Player Camera [CinemachineCamera, CinemachinePositionComposer, CinemachinePixelPerfect, CinemachineConfiner2D, CameraFollowPlayer]
  - CameraBounds     [PolygonCollider2D (trigger), CameraBoundsFromTilemap]
- Global Light 2D    [Light2D]
- Grid               [Grid]
  - Background       [Tilemap, TilemapRenderer, BlockingGround]
  - Decor 1 / 2 / 3  [Tilemap, TilemapRenderer]
  - Destructibles    [Tilemap, TilemapRenderer, TilemapCollider2D, DestructibleTilemap]
  - Foreground 1 / 2 / 3  [Tilemap, TilemapRenderer]
  - CollisionsSol    [Tilemap, TilemapRenderer, TilemapCollider2D, CollisionMap] (Terrain, niveau 0, foreground/10)
  - CollisionsHaut   [Tilemap, TilemapRenderer, TilemapCollider2D, CollisionMap] (Terrain, niveau 1, foreground/11, bleu)
  - Niveaux          [Tilemap, TilemapRenderer, LevelMap] (foreground/12)
  - Pont             [Tilemap, TilemapRenderer] (player/3)
- Player             [SpriteRenderer, PlayerController, Animator, Health, PlayerKi] (prefab Common/Player, tag Player)
- Door OtherWorld    case (313,100) → OtherWorld (provisoire, à côté du départ)
- HUD                (prefab Common/HUD) > PlayerBars, PlayerMenu, Hotbar, Chat, Clock, BossBar, SpeechBubbles…
```
- L'ordre de la Hierarchy (aussi dans les autres scènes) n'influe pas sur l'affichage.
- Arbre détaillé du HUD : voir `docs/ui.md`.
- Punching-balls et ennemis : prefabs à poser (`Prefabs/TrainingDummy`, `AllyDummy`, `Prefabs/Common/Enemies/…`), aucun dans la scène par défaut ; voir `docs/combat.md` et `docs/ennemis.md`.

### Carte du monde ⏳
- 448×320 cases, de (0,0) à (447,319), nord en haut ; d'après la carte du monde de l'util. (1 case ≈ 4,5 px de l'image).
- Ébauche peinte par script (1 lettre par case : W eau, G herbe, F forêt, S sable, M montagne, N neige, V ville), tuile tirée au hasard **fixe par case** (hachage de la position) :

| Terrain | Tuiles `Tiles1` (rangée, colonne) | Calque |
|---|---|---|
| eau | `35,1` (5 % `35,2` / `35,3`) | `Background` |
| herbe | `2,0…5` au hasard | `Background` |
| forêt | herbe + `14,8` | `Background` + `Decor 1` |
| sable | `32,1`, `30,13`, `21,11` | `Background` |
| neige | sable clair `36,12`, `39,11` (pas de neige dans `Tiles1`, choix util.) | `Background` |
| ville | `34,7` (repère) | `Background` |
| montagne | roche `42,0`, `43,1`, `43,2`, `44,2` ; bord sud : falaise `22,7/8` puis `23,7/8` | `Background` |

- La carte est ensuite décorée à la main par l'util. (`Tiles1`, palettes `T0…T9`, `D4…D13`, etc.).
- Départ de Goku : (359.7, 127.2) ; `Door OtherWorld` en (313,100).
- Scène ≈ 40 Mo (sauvegarde ~1,5 s, ouverture ~0,5 s), **hors Git** (sauvegardée par Plastic seul).

### Collisions de la carte (`BlockingGround`) ✅
- Composant `BlockingGround` sur `Background`, niveau 0 seulement (niveau 1 libre : ponts au-dessus des rivières), vol libre, atterrissage refusé sur les deux listes.
- `walkBlockingTiles` (eau `35,1/2/3`, rivières comprises) : marche bloquée (joueur, ennemis, zénis), **techniques passent**.
- `solidTiles` (roche `42,0`, `43,1`, `43,2`, `44,2`, falaise `22,7/8`, `23,7/8`) : marche **et techniques** bloquées comme un mur (impact sur la case d'avant, sans dégâts ; Genkidama en cloche non concernée).
- Aucune case de collision peinte pour ça (+0 Mo). Ajouter une tuile = l'ajouter à la bonne liste dans l'Inspector ; ces tuiles bloquent partout où elles sont peintes.

### Calques de tilemap

| Calque | Sorting | Rôle |
|---|---|---|
| `Background` | — | sol ; limites de la caméra et du vol |
| `Decor 1` / `2` / `3` | background/1 / 2 / 3 | décor au sol, bas des obstacles ; 3 calques pour empiler, le 3 au-dessus |
| `Destructibles` | background/4 | toujours au-dessus des `Decor 1-3` ; layer `SolidObjects` ; cassables par les techniques ; dessin + collision ensemble ; pas de prefabs destructibles (choix util.) |
| `Foreground 1` / `2` / `3` | foreground/0 / 1 / 2 | feuillage (Goku passe derrière) ; arbres « les uns devant les autres », le 3 devant |
| `CollisionsSol` / `CollisionsHaut` | foreground/10 / 11 | logique de collision niveau 0 / 1, cachée en jeu (`hideInPlayMode`) |
| `Niveaux` | foreground/12 | changement de niveau à l'arrivée |
| `Pont` | player/3 | on passe dessous au sol, dessus au niveau 1 |

- Sorting layers : `Default`, `background`, `player`, `foreground`.
- Exemple d'arbre : tronc sur `Decor`, `plein` sur `CollisionsSol`, feuillage sur `Foreground`.

### Tuiles de collision (`Tiles/Collisions/`, palette `CollisionsPalette`)

| Tuile | Effet |
|---|---|
| `plein` | infranchissable ; seule avec collider (layer `Terrain`) |
| `mur_*` / `coin_*` | côtés infranchissables dans les 2 sens (clôture, falaise, côtés de pont) |
| `sens_unique_*` | sortie possible par ce côté, entrée impossible (rebord) |
| `eau` | carré **jaune** (240,200,30) (cadre 2 px, intérieur pâle) ; `blocksWalking` : marche (joueur, ennemis, zénis) et atterrissage refusés, **techniques passent**, pas de collider ; bloque à la main en plus de `BlockingGround` ⏳ |
| `eau_mur_*` / `eau_coin_*` | jaunes, même dessin que les rouges ; `walkWalls` : côtés infranchissables **à pied** dans les 2 sens, techniques passent, atterrissage permis ⏳ |

- Peindre les collisions : voir `docs/editeur.md`.

### Layers physiques

| Layer | N° | Contenu |
|---|---|---|
| `SolidObjects` | 6 | `Destructibles`, cibles, ennemis : bloquent, arrêtent les tirs, reçoivent les coups |
| `Terrain` | 7 | cases `plein` ; testé par aucun script (les techniques ont `hitLayers` = `SolidObjects` seul) ; gardé |
| `Player` | 8 | enfant `Cell` du Player (tirs ennemis) |

### Niveaux de hauteur
- Joueur : 0 = sol, 1 = haut. Case `Niveaux` peinte = niveau pris **à l'arrivée** ; case vide = niveau inchangé.
- Peindre : escaliers / rampes (1) + leur pied (0) ; arrivée d'un rebord (0).
- Non vérifié : une case `Niveaux` sur le calque du niveau **de départ**.
- Techniques : même règle qu'un pas (un sens unique bloque dans un seul sens : un tir descend un rebord, ne le remonte pas), sur le calque **de leur niveau**, suivent `Niveaux` case par case. Sous un pont, un tir horizontal passe ; dessus, il passe au-dessus du sol.
- Cibles, ennemis, Goku, `Destructibles` : touchés **au même niveau seulement** (`HeightLevel`).
- Vol : niveau `HeightLevel.Air` (100), voir `docs/combat.md`.

### Ordres d'affichage (sorting layer `player`)
- Ordre = niveau × `LevelMap.SortingOrdersPerLevel` (4) + rang.

| Rang | Élément | Niveau 0 | Niveau 1 | Niveau 2 (futur) |
|---|---|---|---|---|
| 0 | joueur (`sortingOrderPerLevel` {0, 4}) | 0 | 4 | 8 |
| 1 | techniques (`KiBlast` 1, `Kamehameha.sortingOrder` 1) | 1 | 5 | 9 |
| 2 | impacts (`KiBlastImpact` 2) | 2 | 6 | 10 |
| 3 | pont | 3 (`Pont`) | 7 (pont 1-2) | — |

- Les prefabs sont réglés à l'ordre du niveau 0 et décalés par code.

## Scripts du monde (`Scripts/World/`, namespace `DBZ.World`)

| Script | Rôle |
|---|---|
| `CollisionTile` (*Create > DBZ > Collision Tile*) | `isSolid`, `walls`, `oneWayExits` (`CellSides` combinables), `blocksWalking` (eau), `walkWalls` (bords d'eau, lus à pied seulement : `CanMove(..., walking)`) ; collider `Grid` si `isSolid` |
| `CollisionMap` | `level` ; `CanMove(depuis, dir)` : bloqué si mur au départ côté franchi, ou arrivée pleine / mur / sens unique côté d'entrée ; cache son renderer ; liste statique (`OnEnable` / `OnDisable`, vide en édition) : `CanMoveOnLevel` (calques + `BlockingGround`), `CanTechniquePass` (calques seuls), `IsSolidCell(position, niveau)`, `IsTechniqueSolidCell` (plein ou montagne), `IsWalkBlockingCell` (`blocksWalking`, lu par `CanMoveOnLevel` et `BlocksLanding`, pas par `CanTechniquePass`), `BlocksLanding` (plein, eau peinte ou `BlockingGround`) |
| `LevelTile` (*Create > DBZ > Level Tile*) | `level` |
| `LevelMap` | 1 par scène, statique : `TryGetLevel`, `LevelAfterEntering(position, niveau)`, `SortingOrdersPerLevel` ; cache son renderer |
| `BlockingGround` | sur le sol (`Background`), niveau 0 : `walkBlockingTiles` (ex-`blockingTiles`, `FormerlySerializedAs`) + `solidTiles` → `IsBlocked` (les 2, lu par `CollisionMap.CanMoveOnLevel` et `BlocksLanding`), `BlocksTechniques` (`solidTiles`, lu par `CanTechniquePass`) ; liste statique `OnEnable` / `OnDisable` |
| `HeightLevel` | sur Player / ennemis, mis à jour par `SetLevel` ; **absent = 0** (mettre 1 sur un objet / calque du haut) ; `Of`, `IsOnLevel`, `FirstOnLevel` (parents), `IsDeadTarget` / `FirstTargetOnLevel` (les techniques du joueur traversent les cibles à 0 PV) ; bloque / touche son niveau seul |
| `GridPathfinder` (statique) | parcours en largeur sur (case, niveau), règles d'un pas ; but = voisine de Goku à son niveau sans mur ; `searchRadius` 15, `maxSearchNodes` 1500 ; ~0,13 ms |
| `DestructibleTilemap` | voir ci-dessous |
| `Door`, `SceneTransition`, `PlayerState` | voir [Portes](#portes) |
| `TileSwitch` | porte de décor qui s'ouvre, voir ci-dessous ✅ |
| `GameClock` | horloge du jeu, voir `docs/ui.md` |
| `WaterRipples`, `RandomStartAnimatedTile`, `GroundMaskSet` | effets d'eau, tuiles animées, masques de traces : voir `docs/effets-visuels.md` et `docs/editeur.md` |

### `DestructibleTilemap`
- `defaultHealth` 1, `healthOverrides` (tuile + PV) ; PV gardés, la tuile clignote ; à 0 `SetTile(null)`, sans réapparition ; le corps à corps n'a pas d'effet.
- **Explosion** : `explosionPrefab` = `Prefabs/DestructibleExplosion` (planche `destructible_explo`, `OneShotEffect` 12 img/s) au centre de chaque case détruite, calque `player` au rang `explosionSortingRank` 2 du niveau (impacts) ; plusieurs ensemble si la technique casse plusieurs cases. 🧪
- Tuile et collision retirées tout de suite ; une **copie de la tuile** (objet `DestroyedTile`, ordre du calque, alpha remis à 1) reste `tileHideDelay` 0,083 s puis est cachée par la grosse boule de l'explosion.
- Branché sur `Destructibles` d'`Overworld`, `OtherWorld`, `EnmaOffice` et `InsideBuu` (`DestructibleExplosion`, rang 2, `tileHideDelay` 0,083). ⏳

### `TileSwitch` (porte de décor) ✅
- Objet posé sur la case **devant** la porte ; porte **ouverte** peinte dessous (ex. `Decor 1`), **fermée** au-dessus sur `closedLayer` (vide = calque `Decor 2`).
- `doorCells` : décalages des cases de la porte depuis l'objet (défaut (0,1) = au-dessus ; (0,0) = la case du joueur change aussi).
- Joueur arrivé au sol devant → tuiles fermées retirées (gardées en mémoire), remises quand il n'est plus ni devant ni dans la porte ; ne bloque pas.
- Ni ennemis ni vol : `PlayerArrivedAt(pos, onGround)` appelé par `PlayerController.ArriveOnCell` / `Advance` en vol.
- En jeu seulement (la scène n'est pas modifiée) ; gizmos vert (déclencheur) / orange (porte) ; prefab `Prefabs/Common/TileSwitch`. Pose : voir `docs/editeur.md`.

## Portes
Scripts `Door.cs`, `SceneTransition.cs`, `PlayerState.cs` ; éditeur `DoorEditor` (voir `docs/editeur.md`).

### `Door`
- Objet invisible en jeu, 1 objet = 1 case ; prefab `Prefabs/Common/Door`.
- `targetScene` (scène du build), `linkName` (même nom aux 2 bouts si plusieurs passages), `exitDirection` (Auto = sens de marche, ou forcée).
- Liste statique : `FindAt`, `FindArrival`.
- Vue Scene : case colorée selon la destination, texte « → Scène (lien) », flèche si la sortie est forcée.
- Déclenchement : **arrivée en marchant** sur sa case (franchissable), ou atterrissage dessus (voir `docs/combat.md`, Vol).
- Arrivée = porte de la scène cible dont `targetScene` = scène de départ et même `linkName` ; sortie sur la case suivante dans le sens de marche (ou la direction forcée).
- Même scène (grotte) : ressort par l'autre bout sans recharger (`ArriveInSameScene`, caméra sans glissement).

### `SceneTransition`
- Créé au 1er passage (`DontDestroyOnLoad`, Canvas noir d'ordre 1000) ; `Go(scène, arrivée, fondu, retour, reload)` ; `LoadSceneAsync` ou simple déplacement.
- `doorFadeDuration` 0,15 s, `deathFadeDuration` 0,8 s (prefab `Player`) ; chargement ≈ 0,2 s.
- `IsTransitioning` : bloque le joueur jusqu'au **début** du retour. `IsBusy` : jusqu'à la fin ; refuse une nouvelle transition (la mort attend).
- `Arrival` : scène de départ, `linkName`, case, direction ; `UsePosition` / `Position` = arrivée à une position précise (retour du ventre de Buu, lu par `PlayerController.PlaceAtArrival`) ; sans scène de départ ni case, Goku reste à la place du Player de la scène.

### `PlayerState` (statique)
- Garde PV, Ki par forme, forme, perso, fantôme, fusion entre deux scènes.
- `TryRestore` (`Health.SetCurrent`, `PlayerKi.Restore` / `GetAllStageKi`) ; forme transformée : controller du palier remis sans rejouer l'animation.
- Play lancé directement dans une scène : position de la scène, PV / Ki pleins.

## Zénis (`Scripts/Items/`, namespace `DBZ.Items`)

### `ZeniDrop`
- Au K.O. : somme `minValue`–`maxValue` (réglée par prefab selon niveau et profil : 10 à 116 pour les ennemis classiques, sauf Cell Jr, Mini Yakon et `Enzime`, gardés bas 🧪) en pièces de 1 / 2 / 5 / 10 au hasard.
- Cases atteignables à 1 puis 2 pas (`DropCells`, `CanMoveOnLevel`), mélangées, sans Goku ni objet bloquant ; `dropOnOwnCell` (décoché si l'objet réapparaît sur place).
- ≤ 2 pièces par case si la place suffit, sinon 3 ; surplus perdu. Positions (px) : 1 pièce = (0,6) ; 2 = (±7,6) ; 3 = (±8,−1) + (0,17).

### `ZeniCoin` (prefab `Items/Zeni`)
- 4 images à 5 img/s, `lifetime` 10 s, `blinkDuration` 3 s ; ni Animator ni collider ; `Dictionary` (x, y, niveau) ; **pool**.
- Ramassé par `CollectAt(case)` appelé par `Advance` (pas en vol) ; Goku arrêté sur une pièce posée la ramasse aussitôt.
- Affichage : niveau 0 background/10, niveau n > 0 player/(n × 4).
- **Chute en cloche** : toutes les pièces partent ensemble du centre de l'objet K.O. (`ZeniCoin.Spawn(..., from)`) et sautent jusqu'à leur place (`flightDuration` 0,35 s, `arcHeightPixels` 12, au pixel), puis petit rebond (`bounceHeightPixels` 3, `bounceDuration` 0,1 s ; 0 = sans). ⏳
- En l'air : tournent déjà, au-dessus des persos (calque `player`, rang `flightSortingRank` 2), **pas ramassables**, durée de vie pas entamée.

### `ZeniWallet` (statique)
- `Total`, `Add`, `Changed` ; gardé entre scènes et à la mort ; remis à 0 au Play.
- Affichage des zénis : onglet Inventaire du menu, voir `docs/ui.md`.

### `BossReward` (boss, `Scripts/Enemies/Bosses/`) 🧪
- Champ `zenis` du prefab, versé dans `ZeniWallet` à la mort + cadre « +975 » au-dessus de Goku (voir `docs/ui.md` « Gains au-dessus de Goku ») ; aucune pièce au sol.
- Branché sur `DisappearOnDeath.DeathConfirmed` (mort définitive), pas sur `Health.Died` : Kid Buu ne paie pas quand il se reforme.
- Montant = 8 × niveau^0,3 × 40 (classeur v13) : Raditz 548, Freezer 657, Dr Gero et C19 361 chacun, C17 et C18 381 chacun, Cell imparfait 798, semi-parfait 830, parfait 870, Dabura 897, Majin Buu 922, Super Buu 953, Kid Buu 975 ; Yakon, mini-boss : moitié d'un boss de niveau 30 = 444.
- Pas encore de demi-somme quand on rebat un boss : le jeu ne retient pas les boss vaincus.

## Butin des ennemis (`Scripts/Items/`) ✅ (rendu)
- Règle du classeur : seules les **élites** lâchent des objets (communs et rares de leur palier) ; légendaires par boss précis (10 %, `BossLoot`), quête ou magasin spécial (pas encore branchés).
- `ItemDrop` (sur l'ennemi) : au K.O., tire dans `LootTable` selon `tier` = niveau de l'ennemi ÷ 10 arrondi ; 1 objet au plus. `isTest` = un objet à chaque K.O., une rareté sur trois, tous paliers.
- `LootTable` (`Assets/Data/LootTable.asset`) : `commonChance` 11 %, `rareChance` 0,8 % (1,2 % trouvé par `docs/local/equilibrage/taux_de_butin.py`, baissé pour que les rares viennent surtout du craft) ; 305 objets d'élite + 17 légendaires, listes refaites par `DBZ > Importer les objets` (chances gardées).
- `LootItem` (prefab `Items/Loot`) : cloche 20 px en 0,45 s + rebond, l'ombre reste au sol ; 60 s au sol, clignote les 5 dernières ; `SortingGroup` background/11 (niveau n > 0 : player/(n × 4)).
- Ombre `butin_ombre` = celle des zénis, étirée (2/3 de la largeur de l'objet, 6 à 18 px) ; lueur `butin_lueur` (3 images en aller-retour, 4 img/s) teintée par `ItemData.RarityColor`.
- Ramassé en arrivant sur la case (`LootItem.CollectAt`, appelé par `PlayerController.ArriveOnCell`) → `Inventory.Add` + cadre au-dessus de Goku avec l'image et le nom (voir `docs/ui.md`).
- `DropCells` : cases libres communes aux zénis et aux objets ; l'objet et les pièces d'un même K.O. ne partagent une case que s'il n'en reste plus de libre, et un objet déjà posé est évité tant qu'il y a de la place.
- Branché : `TrainingDummy` (`isTest` coché) et les 31 élites (sans `isTest`) 🧪 : palier 1 `Wolf3`, `FriezaEliteSoldier`, `TigerBandit2` ; 2 `Thug`, `Taopaipai`, `TriceratopsKing` ; 3 `MetalHulk3`, `Bruiser`, `T_Rex`, `T_Rex2` ; 4 `T_Rex3`, `EliteinFighter`, `EliteShieldSoldier`, `Tiger2` ; 5 `MetalHulk`, `Pterodactyl2` ; 6 `Brute`, `Pharaoh`, `Poltergeist`, `Nosferatu`, `DestroyerOr` ; 7 `NinjaBoss`, `ShadowWarrior`, `Shogun`, `MetalHulk2`, `SuperjinFighter`, `SuperShieldSoldier` ; 8 `PowerMechanoid`, `Worm` ; 9 `SandWorm`, `Fighter3`.
- Vers : chance entière quelle que soit la longueur (choix util.) ; chaque morceau d'un ver coupé tire donc son propre objet.
- Plus de case libre (élite riche, plusieurs K.O. au même instant) : `DropCells.Find` rend en dernier les cases déjà prises pendant l'image → objet et pièces tombent quand même, en se chevauchant 🧪.
- `BossLoot` (`Scripts/Enemies/Bosses/`) 🧪 : objet précis lâché au sol à la mort définitive (`DisappearOnDeath.DeathConfirmed`), `chance` par victoire ; un composant par objet. Kid Buu : Dragon Ball à 4 Étoiles (Gohan), 10 %, niveau requis 70 gardé (choix util.) ; rien quand il se reforme.
- Légendaires des autres boss (Beerus, Jiren, Zamasu fusionné, Moro, Granolah, Gas, Cell Max, Whis) : à brancher de même quand ces boss existeront.

## Pistes

- Overworld : transitions de bords à faire ; roche et sable jugés proches par l'util., à revoir.
- Zénis en cloche : hauteur 12 px à l'essai (16 ou 24 possibles), rebond à garder ou non.
- Cycle jour / nuit : filtre plein écran sans toucher au HUD, heure gardée entre scènes ; lumières de nuit après la carte (mémoire Claude `cycle-jour-nuit`).
- Destructibles : animation / débris.
- Portes larges (largeur réglable) ; porte de retour trouvée dans une scène non sauvegardée.
