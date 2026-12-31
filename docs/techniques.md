# Techniques : rayons, Genkidama, projectiles

Moteurs communs des techniques (joueur et ennemis). Réglages propres à chaque perso (décalages, prefabs de rayon, Final Flash, Big Bang, Makankosappo, Masenko…) : voir `docs/personnages.md`. Effets sur l'eau et trace brûlée : voir `docs/effets-visuels.md`. Scripts de base (`Health`, `OneShotEffect`, états) : voir `docs/combat.md`.

## Rayons (`KamehamehaBeam.cs`)

### Fonctionnement

- `maxLength` 10 cases, `cellsPerSecond` 30 depuis la case devant ; `damage` 1,5 (Makankosappo 1,6) / `damageInterval` 0,25 s ; casse les `Destructibles` et continue ; stoppé au 1er SolidObjects (sauf `piercesTargets`).
- Avant chaque case : `CollisionMap.CanTechniquePass` depuis la précédente, au niveau de la case (`Launch(direction, niveau)`, `LevelMap.LevelAfterEntering` recalculé chaque image). Côté bloqué = obstacle (impact case d'avant, ou case devant si collé), sans dégâts.
- `Release` : plus de dégâts, traînée / fermeture.
- Sprites dessinés vers la droite, rayon tourné. Décalages = affichage seul (dégâts au centre des cases).
- Traverse les cibles à 0 PV (`HeightLevel.IsDeadTarget`, voir `docs/combat.md`).
- Rayon ennemi : `firedByEnemy` coché (blesse Goku et les alliés, ne compte pas comme un coup du joueur) ; `kiDrainRatio` (perte de Ki), `candyDuration` (bonbon) : voir `docs/combat.md`.

### Impact collé ✅

- Collé à un ennemi / une cible ou à une case qui arrête les techniques en entier (`plein`, montagne : `CollisionMap.IsTechniqueSolidCell`) → l'impact (2e morceau) recule contre le bord avant du départ (`UpdateImpactAgainstStart`, recul = `startAlong` = décalage du départ dans le sens du tir), bouchage du départ masqué.
- Pas collé : impact sur la dernière case libre, au contact.
- Ennemi à distance : bout avancé de `targetOverlapPixels` dans sa case.
- Murs fins / sens uniques : impact sur la case d'avant.
- Retour arrière possible : versions d'avant dans `.claude/sauvegardes/2026-10-23_impact_rayon/` (`KamehamehaBeam.cs` à recopier ; `CollisionMap.cs` : seule `IsTechniqueSolidCell` est en plus).

### Champs

- `segmentsPerCell` 2 (morceaux de 16 px), `startSprites`, `startSprite`, `impactSprites`, `bodySprites` (= traînée sans `releaseTrailSprite`), `headSprites`, `impactAtTip`, `piercesTargets`, `openDuration`, `closeDuration`, `cooldown`, `targetOverlapPixels`, `tipBehindTargetDirections`, `launch*`.
- `startBehindPlayerDirections` (`CellSides`) : directions où le départ passe derrière le joueur ; Kamehameha haut / gauche / droite.
- **`*OffsetPixels`** : la composante perpendiculaire décale tout le rayon ; celle dans le sens du tir décale le départ seul (bout / impact collés). ✅
- `StartFiller` (morceau de corps) au bord avant du départ, sous le morceau suivant, même épaisseur ; recul de plus d'un morceau → morceaux de corps en plus (`extraStartFillers`, enfants `StartFiller0…`). ✅
- **`targetOverlapPixels`** (`Kamehameha`, `FinalFlash` : 8 ; 0 = off) : stoppé par un objet (pas un mur), dernier morceau avance de N px dans la case cible, par-dessus ; `EndFiller` bouche ; ≤ 1 morceau. Final Flash à 1 case : `TipExtension` (corps raccourci) jusqu'à 8 px dans la cible. ✅

### Ordre d'affichage vs persos ✅

| Direction | Rayon | Joueur |
|---|---|---|
| haut / côtés | rang 1 (départ compris) | rang 2 tant que le rayon existe (`ShooterSortingOffset`, `UpdateBeamSorting` en `LateUpdate`, `sortingBeam` gardé jusqu'à la fin de la traînée) |
| bas (`tipBehindTargetDirections`, défaut Bas) | cible touchée : rang −1 (tout le rayon) ; sinon 1 | −2 |

- Fillers à l'ordre de leurs voisins.
- Limites : haut / côtés, joueur au rang des impacts (tir ennemi possible dessous) ; vers le bas depuis un pont, joueur à 2, sous le `Pont` (3).

### Animation du tireur

- `PlayerController.Kamehameha` : état `Kamehameha` (`kamehameha_*`, 3 img 6 img/s, tag `Attack`) → `KamehamehaFire` (2 img en boucle 8 img/s, **sans sortie**) ; rayon créé à l'entrée de `KamehamehaFire` ; figé jusqu'au relâchement de E ou Ki épuisé ; puis `animator.Play(Idle)`.

### Pente vers la cible ✅

- Tout le rayon tourne d'un petit angle **autour du bord arrière du départ** (les mains ; `*OffsetPixels` inchangés) pour que son bout arrive au point visé de sa cible.
- Point visé : `Health.beamAimPixels` (px depuis le centre de la case) ; (0,14) sur Yakon, Cell, Cell semi, Cell imparfait ; (0,12) sur Dabura ; autres 0 (à remplir pour tout nouveau grand sprite).
- En duel : visée à la hauteur commune des deux rayons (boule). Sans cible (mur, vide) ou collé : droit.
- `KamehamehaBeam.aimSlopePixelsPerCell` 8 (pente max ; 0 = toujours droit).
- Rendu : images d'origine cachées (`forceRenderingOff`, l'`enabled` reste lu par la fermeture), redessinées par des copies tournées (enfants `Slice`, recalculées chaque image, 1 px plus longues pour ne pas laisser de trous, suivent l'épaisseur à la fermeture).
- Départ dessiné par direction (Big Bang Kamehameha de Gogeta) : le rayon tourne autour du **centre de la boule**, qui tourne du même angle sur elle-même (copie, reste dans les mains). ⏳
- Dégâts inchangés (case par case). Trace brûlée et vagues sur l'eau restent droites (choix util.).
- Caméra sans *Upscale Render Texture* : la rotation est rendue à la résolution de l'écran (marches plus fines qu'un pixel du dessin).

## Duel de rayons (`BeamClash`)

### Règles ✅ (provisoire, sûrement à retravailler)

- `Scripts/Combat/BeamClash.cs` (classe simple, pas un composant) + `KamehamehaBeam` (liste statique des rayons tenus, vidée au Play).
- Deux rayons sur la même ligne, en sens inverse, même niveau de départ, qui se touchent → arrêtés au point de contact, aucun dégât ; le gagnant repousse le contact à `clashPushCellsPerSecond` **2 cases/s**.
- Gagnant = `clashPower` le plus fort (**1 partout** pour l'instant) ; égalité → rayon du joueur (`firedByEnemy` décoché).
- Perdant repoussé jusqu'à son tireur → `IsBeaten`, relâché ; le gagnant reprend sa course et touche le tireur.
- Un des deux relâché → l'autre repart ; rayons en angle droit : rien.
- Un ennemi qui tire (`EnemyBeam`) tient son rayon tant que dure le duel ; joueur battu (pas encore possible) : fin du tir (`PlayerController`).
- En duel, le bout de chaque rayon est fait de corps (ni impact ni `StartImpact`), arrêté au morceau le plus proche du point de contact (≤ ½ morceau), caché par la boule ; avance par morceaux de 16 px.

### Boule au point de contact ⏳

- Objet `BeamClashBall` créé par `BeamClash`, détruit à la fin du duel ; rang des impacts ; à mi-hauteur entre les axes des deux rayons (`AxisOffset`) ; avance au pixel près.
- `clashSprites` = `beam_clash_ball` (48×48) sur les 12 prefabs de rayons (11 + `CellKamehameha`), alternées à `clashFramesPerSecond` 8 ; tournée de 90° en duel haut / bas.
- Tremblement : `clashShakePixels` 1 px toutes les `clashShakeInterval` 0,1 s (au hasard sur chaque axe).
- **Petites boules aspirées** (objets `BeamClashOrb`, créés / détruits avec la boule) : `clashOrbSprites` (`beam_clash_orb_medium` 13×13, `beam_clash_orb_small` 6×6), `clashOrbCount` 11 ; apparaissent à `clashOrbStartPixels` 38-50 px (nouvel angle à chaque passage, nombre d'or) et filent **en ligne droite** vers le centre en accélérant (distance × (1 − q²)) en `clashOrbDuration` 0,4 s jusqu'à `clashOrbEndPixels` 10 ; moyenne puis petite à 55 % du trajet (une sur trois toujours petite) ; devant la grosse boule puis derrière les 25 derniers % ; au pixel autour du centre, sans tremblement.
- **Étoile** pâle derrière : `clashStarSprites` = `beam_clash_star` (256×128, 2 img 128×128, 11 pointes ; (255,244,225) alpha 70, cœur alpha ≈ 103), alternées à `clashStarFramesPerSecond` 10, rang des rayons − 2 ; opacité `clashStarAlpha` **0,6** par défaut (tous les rayons).
- Ancienne boule `impact_beam` : planche gardée, plus utilisée.

### Couleurs par rayon ⏳

- Images d'origine = couleurs du Kamehameha ; `clashHue` (degrés, < 0 = d'origine) + `clashSaturation` 2,5 : chaque pixel garde sa clarté, prend la teinte du rayon, saturation × 2,5, blanc gardé (`BeamClashColors`, images en Read/Write, copies teintées en cache).
- Final Flash / Yakon 52°, Makankosappo 320°, `MajinBuuBeam` 330°, les autres (cyan) d'origine ; tout nouveau rayon d'une autre couleur : régler `clashHue`.
- `clashPaleness` (0-1) : mélange vers le blanc après la teinte, boule et petites boules de ce côté (`MajinBuuBeam` 0,5, autres 0).
- Deux rayons de couleurs différentes : moitié de l'image de chaque côté (rayon venu de la gauche / du bas = moitié gauche) avec frontière qui ondule (2 vagues, cycle 1,2 s, fondu en 5 paliers sur 10 px, texture recalculée toutes les 0,05 s) ; petites boules à la couleur du côté d'où elles partent.
- Étoile plus grise sur l'herbe qu'en image (projet en espace linéaire, pixels semi-transparents).

## Genkidama (`GenkidamaBall.cs`)

- Moteur partagé par la Genkidama (Goku) et le Masenko (Gohan, voir `docs/personnages.md`) ; dérive de `ChargedTechnique` (voir `docs/personnages.md`).
- R **tenue** (pas de mémoire d'appui : Ki perdu) ; 7 % de la jauge de Ki (`TryStartGenkidama` / `EndGenkidama`, recharge coupée) ; figé dans la direction de l'appui ; état `Genkidama` (`genkidama_*` = `s3` ; SSJ / SSJ3 : `ssj_genkidama_*` / `ssj3_genkidama_*`). ✅
- Boule **au-dessus de Goku** : `genkidama` à `chargeFramesPerSecond` → `IsReady` → `readyFrames` = `genkidama_charge` à `readyFramesPerSecond` 8. Image manquante : garde l'affichée.
- Cible (enfant `Target`) : `Mathf.PingPong` de `minDistance` 1 à `maxDistance` 5 à `targetCellsPerSecond` (relu), au pixel ; côtés : `horizontalTargetOffsetPixels` (0,−8). Ignore les obstacles ; niveau via `Niveaux`.
- Lancer (si prête) : boule en **cloche** ; `flightFrames` images à 60 img/s (temps réel, toute distance) ; sol à vitesse constante ; hauteur = départ + montée·t − `gravityPixels`/2·t² (départ 32 px au-dessus, montée calculée pour finir à 0).
- Explosion **3×3** (`blastRadius` 1) autour de la case la plus proche de la cible, à son niveau : `damage` 9 (Masenko 6), 1×/cible, casse, murs ignorés, Goku épargné ; `GenkidamaImpact` (6 img 64×64, 30 img/s).
- Pas prête au relâchement → annulée, Ki perdu. Main rendue au relâchement. Mort : `Cancel()`.

| Réglage prefab | Valeur |
|---|---|
| `chargeFramesPerSecond` | 12 |
| `targetCellsPerSecond` | 8 |
| `flightFrames` | 30 |
| `gravityPixels` | 0,3 |

### Affichage ✅

- Boule : `ballBehindForeground` coché = calque `player`, rang 1 du niveau de Goku (comme le Ki Blast, derrière les `Foreground`) ; décoché = foreground/40 ; aussi sur le Masenko. Script d'avant : `.claude/sauvegardes/2026-11-08_genkidama_tri/`.
- Cible : `player` rang 2.
- Onde d'explosion **devant les persos** : calque `player`, rang des impacts (`impactSortingRank` 2) dans la tranche de son niveau.

## Projectiles (`Scripts/Player/Projectile.cs`)

### Fonctionnement

- `Launch(direction, niveau)` ; niveau mis à jour à chaque case ; `Projectile.Direction` / `Level` publics.
- Images `framesUp/Down/Left/Right`, une toutes les `cellsPerFrame` (2) cases, dernière gardée ; `loopFrameCount`, `loopCellsPerFrame`.
- `maxDistance` (disparaît sans impact) ; 0 = durée `lifetime`.
- `KiBlast` : `sa1` 4 img, 8 cases. `FreezerBlast` : 1 img, `maxDistance` 0 (1 s) ; référencé nulle part (inutilisé).
- `CircleCast(All)` contre `hitLayers` (SolidObjects), `damage` 2, même niveau ; traverse les cibles à 0 PV (`HeightLevel.IsDeadTarget`).
- `canDestroyObstacles` (Ki Blast) : dégâts au `DestructibleTilemap` (contact avancé de 0,1). `impactPrefab` au centre de la case.
- À chaque changement de case de l'**avant** (position + `hitRadius`) : `CanTechniquePass` **avant** la physique. Bloqué : sans dégâts ; impact dans la case pleine ou montagne (`CollisionMap.IsTechniqueSolidCell`), ou case d'avant (mur / sens unique) ; collé : case devant le joueur. 🧪
- Autres champs (diagonales, tête chercheuse, `absorbable`, `petrifyDuration`, `kiDrainRatio`, brûlure…) : voir `docs/ennemis.md` et `docs/combat.md`.

### Sillage au sol du Ki Blast ⏳

- `Scripts/Combat/ProjectileGroundTrail.cs` sur `KiBlast`, `EnemyKiBlast` et `BurningBlast` (case `showsTrail` ; `BurningBlast` = réglages et lueur jaune du Ki Blast, 23/12/2026 ✅).
- Un morceau par case parcourue depuis le départ (variante au hasard parmi 3) : poussière beige semi-transparente qui gonfle et s'efface par grains, pointillé de mottes sombres au ras du sol, miettes projetées ; le passage de la boule est dans l'animation (colonnes de l'avant animées plus tard, 10 cases/s) ; 0,45 s par colonne.
- Planche `ki_blast_trail` : 3 rangées × 17 img 32×24, 30 img/s, pivot = ligne du sol à 14 px du haut ; joué par `OneShotEffect.Play(images, vitesse)`.
- Lueur au sol `ki_blast_glow` (14×5, jaune pâle (255,240,150) alpha 140 / 77) qui suit la boule, 2 px en arrière.
- Gauche / droite : posés **14 px sous la ligne du tir** (`groundDropPixels`, comme la trace brûlée des rayons), retournés vers la gauche ; haut / bas : centrés, tournés d'un quart de tour.
- Tous les sols sauf eau / montagne / cases pleines (`CollisionMap.BlocksLanding`), niveau 0 seulement ; affichage background/5 (au-dessus des `Decor` : passe aussi sur le décor peint).
- Suite possible : herbe seulement (tuiles marquées).

## Pistes

- Duel de rayons : vraie notion de puissance (`clashPower` par perso / forme), duel des rayons en angle droit.
- Sillage au sol du Ki Blast : herbe seulement, par tuiles marquées (option B).
