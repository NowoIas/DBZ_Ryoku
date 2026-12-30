# Ennemis

## Système commun

- Scripts : `Scripts/Enemies/` (namespace `DBZ.Enemies`), propres aux boss dans `Scripts/Enemies/Bosses/`.
- Rangement : `Prefabs/Common/Enemies/`, `Sprites/Enemies/`, `Animation/Enemies/`, chacun en `Bosses/<Nom>/` (boss) et `Common/<Nom>/` (ennemis classiques).
- Racine de `Prefabs/Common/Enemies/` : `EnemyKiBlast` (Ki Blast des ennemis), `BossExplosion`, `EnemyExplosion`, `FreezerBlast` (inutilisé, référencé nulle part).
- Ajouter un ennemi : procédure dans `.claude/skills/nouvel-ennemi/`.
- Systèmes subis par le joueur (pétrification, étourdissement, bonbon, perte de Ki, poison, saignement) : voir `docs/combat.md`.

### `EnemyController` : réglages par défaut

| Comportement | Réglages |
|---|---|
| Promenade | `wanderSteps` 1-3, `wanderSpeed` 2, `wanderPause` 1-3 s, `wanderRadius` 3 autour du départ ; retour par `FindPathTo` |
| Détection | `detectionRange` 5 (sans diagonale, tout niveau, pas en vol) ; `moveSpeed` 3 ; abandon `giveUpRange` 10 |
| Chemin | `GridPathfinder` (`searchRadius` 15, `maxSearchNodes` 1500) ; case occupée → `avoidCells` pendant `avoidDuration` 2 s + recalcul (Goku dessus : attend) ; recalcul si Goku change de case / niveau, chemin fini (≤ 1 / `repathInterval` 0,5 s), pas bloqué par un mur ; case de Goku interdite au même niveau seulement |
| Coup | voisin, même niveau, sans mur : `meleeDamage` 5, `meleeHitTime` 0,5, `attackCooldown` 0,6 ; touché si Goku y est encore ; Goku à 0 PV : arrêt |
| Tir | `projectilePrefab` (vide = aucun) ; même niveau, aligné, de 2 à `rangedRange` 5 cases, `HasClearShot` ; `rangedCooldown` 2 ; anim `RangedAttack`, tir à `rangedHitTime` 0,5 ; `projectileSpawnOffset` 0,75 |

- `IsChasing` + événement `ChaseStarted` : poursuite en cours.
- `DamageMultiplier` / `SpeedMultiplier` (1 par défaut) : bonus posés par d'autres composants (rage, absorption).
- `IsPaused` : ni pas ni attaque (stase, transformation de forme).

### Style de combat

- `combatStyle` = `Melee` (défaut : va au contact) ou `Ranged`. 🧪
- `Ranged` : garde Goku à `preferredRange` 3-5 cases ; va vers la place alignée la plus proche avec ligne dégagée (`maxFiringSpotsTried` 3) et y attend son tir tourné vers Goku. 🧪
- `Ranged`, Goku au contact : recule d'une case, frappe s'il est coincé ; aucune place trouvée : s'approche comme `Melee`. 🧪
- `noMelee` : coincé, il attend son tir tourné vers Goku, sans coup.
- `strikesBeforeRetreat` (décoché par défaut) : `Ranged` qui frappe dès que Goku est au contact et ne recule que pendant sa pause entre deux coups (Gunman, Assassin, Sniper). ✅
- `strikesBeforeRetreat` + `noMelee` : au contact, il tire à bout portant dès que son tir est prêt, sinon il recule (MajinShieldSoldier et variantes) ; sans l'option, rien ne change (Henchman). ✅
- `meleeReach` (1 par défaut) : portée du coup en cases, alignée, ligne dégagée ; touché si Goku est encore dans la direction regardée à ≤ `meleeReach`.
- `alwaysChases` : poursuit Goku dès son apparition, sans limite de distance ni abandon.
- `SideOnly` (propriété en jeu) : places de tir limitées à gauche / droite de Goku, à 1 case, attend sans frapper.
- `HoldsFire` (propriété en jeu) : ni tir, ni attaque spéciale, ni mise en place.

### Cases et collisions

- Case visée **réservée** (liste statique `Active`) : deux ennemis n'entrent jamais dans la même case à la même image.
- Collider : enfant `Cell` (layer `SolidObjects`, 0,9×0,9), placé chaque image sur la case visée.
- Le joueur a aussi un enfant `Cell` (BoxCollider 0,9×0,9, layer `Player`) + `HitFlash`.

### Attaques spéciales (`EnemySpecialAttack`)

- Un composant par attaque, dérivé de `EnemySpecialAttack`, posé sur le prefab. 🧪
- Champs : `cooldown` (6 s par défaut), `range` en cases, diagonales comprises (4), `firstDelay` après le repérage (2 s).
- Mise en place : `firingRange` (0 = aucune) : un ennemi `Melee` dont la spéciale est prête se comporte en `Ranged` jusqu'à la lancer ; `maxRepositionTime` 4 s, puis spéciale remise de `retryDelay` 2 s.
- Lancée en priorité dès qu'elle est prête, Goku à portée et au même niveau.
- Plusieurs composants sur un prefab (`specials`) : celle lancée est tirée au hasard parmi les prêtes et utilisables ; la 1re sert à la mise en place des ennemis de corps à corps.
- `IsSpecialAttacking`, `RunningSpecial`, `Interrupt()` (virtuelle) : pour les composants qui coupent une attaque.
- Animation : état `Special` de `Freezer.controller` (tag `Attack`, blend tree sur les clips de base `freezer_special_*`, sortie vers Idle) ; état `SpecialFire` (tag `Attack`, sans sortie) pour les tirs tenus.

### `Freezer.controller` (base de tous les ennemis)

- Chemin : `Animation/Enemies/Freezer.controller` ; chaque ennemi a son Override Controller.
- Paramètres : `moveX`, `moveY`, `isMoving`, `attack`, trigger `rangedAttack`.
- États : Idle / Walk / Attack / RangedAttack (tag `Attack`, sortie Idle), `Special`, `SpecialFire`.
- Clips de base : idle (col. 0), walk (col. 1-4, 4 img/s), attack (col. 5-6, 4 img/s), ranged (col. 7-8, 4 img/s), `freezer_special_*`, `freezer_special_fire_*`.

### Projectiles côté ennemis

- `Projectile` (voir `docs/combat.md` pour le fonctionnement général) : `Owner` = tireur ignoré (posé par `EnemyController` et `SpinBarrage`).
- `framesEightDirections` : 8 images (ordre bas, bas-droite, droite, haut-droite, haut, haut-gauche, gauche, bas-gauche). 🧪
- Tirs en **diagonale** : refusés si les deux chemins en « L » sont bloqués. 🧪
- **Tête chercheuse** : `HomingTarget` posé au tir ; virage d'un quart de tour au **centre d'une case**, vers la cible quand elle est plus loin sur le côté que devant (jamais de demi-tour), après `homingTurnEveryCells` cases, `homingMaxTurns` virages au plus. 🧪
- À chaque virage, les images repartent de la 1re (rayon qui se rallonge) et le sillage sur l'eau repart ; sans cible : tout droit.
- `homesOnPlayer` : tir de base d'un ennemi (`EnemyController.RangedAttack`) qui suit Goku.

### Boss (`Boss`)

- Boss = prefab avec le composant `Boss` (`Scripts/Enemies/Bosses/Boss.cs` : `displayName`, `badge`, `SetBadge`) ; sans lui = ennemi classique.
- `Boss.Shown` : boss qui ont repéré Goku, dans l'ordre de repérage ; un boss en sort à la fin de la poursuite ou à sa destruction (K.O. : il y reste jusqu'à sa destruction).
- Badges : 31×33, Single, 32 PPU, Point, sans compression.

### Barres de vie des boss (`BossBar`)

- `Scripts/UI/BossBar.cs` sur l'enfant `BossBar` du prefab `HUD`, ancré en haut à droite (−4,−4), pivot haut-droite, **sous l'horloge et le chrono de fusion** (`ClockPanel.ReservedHeight` + `FusionTimer.ReservedHeight`).
- Une barre par boss de `Boss.Shown`, l'une sous l'autre (`barSpacing` 2 px) ; au retrait d'une barre, celles du dessous remontent ; `VisibleHeight` = hauteur totale.
- Images créées au lancement : `Content` > `Back` (`boss_bar_back` 74×11), `Fill` (`boss_bar_fill` 68×6, Filled horizontal, `fillOffset` (3,2)), `Badge` à gauche qui chevauche la barre de `badgeOverlap` 2 px, barre centrée en hauteur.
- Remplissage = PV à chaque image, au pixel entier (≥ 1 px tant qu'il reste des PV). ✅
- K.O. : barre vide aussitôt, gardée pendant toute la mort (animation, explosions, pierre), cachée `hideDelayAfterDeath` 0,1 s après la destruction du boss. 🧪
- Poursuite abandonnée ou Goku K.O. : barre cachée aussitôt.
- Changement de badge (formes) : `Layout` replace le badge.
- **Stase** (`Health.IsInvulnerable`) : remplissage et badge grisés par `stasisMaterial` = `Shaders/UIGrayscale.mat` (shader `Assets/Shaders/UIGrayscale.shader`, « DBZ/UI Grayscale », luminosité × `_Brightness` 0,85). ⏳
- Coup reçu en stase : événement `Health.BlockedHit` → « 0 » en chiffres gris `blocked_digits` (`DamagePopupSpawner.showBlocked`, `DamagePopup.blockedDigitSprites`) ; voir `docs/combat.md`.
- **Tremblement** sur `Health.BlockedHit` seulement : `Content` gauche / droite au pixel, `shakePixels` 2 → 1 px, `shakeDuration` 0,2 s, côté changé toutes les `shakeStepTime` 0,035 s, relancé à chaque coup. ⏳
- **Aura de rage** (boss avec `BossRage`) : image `RageAura` derrière badge + barre, flamme calculée sur le processeur `rageFps` 12 fois / s : `rageRadius` 2 px, `rageUpStretch` 2,2, `rageTongue` 0,9, `rageTongueSize` (3,4), `rageRiseSpeed` 20 px/s ; couleurs `rageRimColor` (214,22,38) contre le bord, `rageEdgeColor` (112,10,22) 1 px dehors ; fondu `rageFadeDuration` 0,2 s. ✅
- Pendant la rage, `Content` tremble d'1 px au hasard (`rageShakePixels` 1, toutes les `rageShakeStepTime` 0,05 s) ; l'aura reste en place, pleine sous badge et barre, épaisseur mini = `rageShakePixels`. ✅
- Rage elle-même (C17 / C18) : voir la fiche du duo C17 / C18.

### Formes de boss (`BossForms`)

- `Scripts/Enemies/Bosses/BossForms.cs` : `forms` (par forme : `controller`, `badge`, `transformFrames` = transformation vers la forme suivante), `healthThresholds` {0,75 ; 0,5 ; 0,25}.
- Au seuil : plancher `Health.MinHealth` (un gros coup s'arrête pile), ennemi immobile (`IsPaused`, attaque en cours coupée) et invulnérable (barre + badge grisés).
- Transformation : Animator coupé, `transformFrames` à `transformFramesPerSecond` 6 ; sans images : pause `pauseWithoutFrames` 0,5 s ; puis controller + badge de la forme suivante, direction regardée gardée.
- PV non remis à neuf ; mêmes attaques dans toutes les formes.
- Forme suivante sans controller = seuil ignoré ; 1re forme sans controller = celui du prefab.
- Après la transformation, l'état d'animation en cours est repris (vu : image de tir).

## Boss

### Freezer (4 formes)

- Prefab `Prefabs/Common/Enemies/Bosses/Freezer/Freezer` : 50 PV, `Ranged` (`preferredRange` 3-5), `moveSpeed` 3, `detectionRange` 10, `giveUpRange` 12, `rangedCooldown` 2, `HitFlash`, `DamagePopupSpawner`, `Boss` « Freezer ». ✅
- Sprite de départ `freezer_bas_0` (Forme1), `Boss.badge` = badge de la Forme1.
- `BossForms` : Forme1 → Forme2 → Forme3 → Finale à 75 / 50 / 25 % des PV ; `tr1` 5 img à 6 img/s (0,83 s) par transformation. ✅
- Mort seulement en Finale : `d0` (6 img/s, couché 0,5 s) + 3 explosions jaunes (`BossExplosion`).
- Tir : `Bosses/Freezer/FreezerBall` (copie d'`EnemyKiBlast` : `p1` 4 img tournées, une toutes les 2 cases, 8 cases, 10 cases/s, 5 dégâts). 🧪
- Spéciale **rayon à tête chercheuse** (`Scripts/Enemies/Bosses/HomingBeam.cs`) : pose `s1` (clips `freezer_special_*` = `s1_<dir>_0/1`, 3 img/s = 0,67 s), tir au début de la 2e image (`fireTime` 0,5) ; `cooldown` 8 s, `range` 5, `firstDelay` 2 s ; Freezer reprend sa fuite pendant que le rayon vit seul. 🧪
- Rayon `Bosses/Freezer/FreezerHomingBeam` : `p2` 3 img tournées toutes les 0,5 case, pivot = bout du rayon, 6 cases/s, 12 cases, 15 dégâts, virage toutes les 2 cases, 3 virages.
- Pas posé dans une scène.

| Forme | Planches (`Sprites/Enemies/Bosses/Freezer/<Forme>/`) | Clips (`Animation/Enemies/Bosses/Freezer/<Forme>/`) |
|---|---|---|
| `Forme1` | `freezer.png`, `s1.png`, `tr1.png`, `badge_freezer.png` | `freezer_forme1_*` (24) + `FreezerForme1.overrideController` |
| `Forme2` | idem, **cases 64×64** (`freezer.png` 576×256, pivot (0.5,0.25)) | `freezer_forme2_*` + `FreezerForme2.overrideController` |
| `Forme3` | idem | `freezer_forme3_*` + `FreezerForme3.overrideController` |
| `Finale` | `freezer.png`, `s1.png`, `badge_freezer.png`, `d0.png` | `freezer_*` ; controller = `Freezer.controller` |

- Communs à la racine de `Freezer/` : `p1.png` (boule), `p2.png` (rayon).
- Détail des planches et découpages : voir `docs/assets.md`.

### Raditz

- Prefab `Prefabs/Common/Enemies/Bosses/Raditz/Raditz` (copie de Freezer) : 100 PV, `Ranged` (`preferredRange` 3-5), `moveSpeed` 4, `detectionRange` 10, `giveUpRange` 12, `Boss` « Raditz ». 🧪
- Tir de base : `EnemyKiBlast` (copie du `KiBlast` des persos : `sa1`, 10 dégâts, 8 cases, touche aussi le joueur, ne casse pas), `rangedCooldown` 1,5.
- Spéciale **toupie** (`Scripts/Enemies/Bosses/SpinBarrage.cs`) : une boule à chaque image, dans la direction regardée sur cette image (départ = direction regardée, +45° par image) ; `cooldown` 6 s, `range` 4, `firstDelay` 2 s, `spawnOffset` 0,75 (≥ 0,72 : naît dans la case voisine). 🧪
- Boule `Bosses/Raditz/RaditzBall` : `p1` (8 directions), 8 dégâts, 6 cases, 8 cases/s.
- `Animation/Enemies/Bosses/Raditz/` : 20 clips (`raditz_*` au rythme de Freezer, `raditz_spin_*` = `s1` 8 img à 12 img/s = 0,67 s) + `Raditz.overrideController`.
- Sprites : `Sprites/Enemies/Bosses/Radditz/` (2 « d », choix util.), badge `badge_radditz.png`.
- Mort : 3 explosions jaunes. Pas posé dans une scène.

### Cell (base)

- Prefab `Prefabs/Common/Enemies/Bosses/Cell/Cell` (copie de Freezer) : 50 PV, `Melee`, `moveSpeed` 3, `detectionRange` 10, `giveUpRange` 12, tir de base `EnemyKiBlast` (`rangedCooldown` 2), `Boss` « Cell ». ✅
- Sprite `cell_bas_0`, 1 case de collision malgré les cases 64×64.
- `Cell.overrideController` : 16 `cell_*` + 8 `cell_special_*` (`cell_special_charge_*` = `s1` 0 ; `cell_special_fire_*` = `s1` 1 ↔ 2 à 8 img/s, inutilisés depuis l'abandon du Kamehameha).
- Badge `Sprites/Enemies/Bosses/Cell/badge_cell.png`.
- Stase, Cell Jr, mort animée, Kamehameha abandonné : voir la suite de ce fichier.

## Boss (fiches)

### Cell : stase et Cell Jr
- Cell (forme parfaite) n'a plus de Kamehameha : `EnemyBeam` retiré de son prefab ; `EnemyBeam`, `CellKamehameha` (`Prefabs/Common/Enemies/Bosses/Cell/CellKamehameha`) et `BeamClash` restent pour d'autres boss. ✅
- `Scripts/Enemies/BossStasis.cs` sur Cell : seuils `healthThresholds` {0,5 ; 0,25} des PV max ; `Health.MinHealth` = plancher (un gros coup s'arrête pile au seuil).
- En stase : `Health.IsInvulnerable` (coups ignorés, ni chiffre ni clignotement), `EnemyController.IsPaused` (ni pas ni attaque, repasse à l'attente).
- Rendu de la stase : Cell translucide (`alpha` 0,6) qui pulse vers `pulseColor` vert (`pulseSpeed` 1,5/s) ; bulle `Sprites/Effects/stasis_bubble` (2 img 64×64, `bubbleFramesPerSecond` 4, `bubbleOffset` (0 ; 0,5625), ordre de Cell + 1).
- Animation de stase : `BossStasis.stasisFrames` = `stase_0…4` (planche `Sprites/Enemies/Bosses/Cell/stase.png`) en boucle à `stasisFramesPerSecond` 6 ; Animator coupé pendant la stase, image posée en `LateUpdate`.
- Champs `stasisFramesOnce` (planche jouée une fois, dernière image gardée) et `reverseFramesOnExit` (sortie : planche à l'envers, toujours invulnérable, puis Animator remis sur `Idle`) : voir Yakon.
- Invocation : `minionCount` 5 `CellJr` sur des cases libres atteignables à pied à `spawnDistance` 2-4 pas (même niveau, pas sur Goku ; manque de place : plus près puis plus loin) ; sorties décalées de `minionStagger` 0,15 s.
- Fin de stase = tous les sbires K.O. (il n'en reste donc jamais en dehors d'une stase). ✅
- `EnemyController` : case visée **réservée** (liste statique `Active`) → deux ennemis n'entrent jamais dans la même case à la même image.

### Cell Jr
- Planche `Sprites/Enemies/Common/CellJr/CellJr.png` (voir la section des planches d'ennemis) ; sprite de départ `celljr_bas_0`.
- Clips `Animation/Enemies/Common/CellJr/` : 12 `celljr_idle/walk/attack_*` (rythme de Cell) + `CellJr.overrideController` (tir / spéciales non remplacés, jamais joués).
- Prefab `Prefabs/Common/Enemies/Common/CellJr` (copie de Cell) : 20 PV, `Melee`, `meleeDamage` 3, `moveSpeed` 4,5, sans tir, `ZeniDrop` 2-4.
- `EnemyController.alwaysChases` : poursuit Goku dès son apparition, sans limite de distance ni abandon.
- **Sortie de terre** `Scripts/Enemies/GroundEmergence.cs` (`Begin(délai)` appelé par `BossStasis`) : sbire en pause, invulnérable, caché jusqu'à la sortie. ✅
- `GroundBurst` (objet indépendant, `GroundBurst.cs`, réglages `GroundBurstSettings` dans `GroundEmergence.burst`) : fissure `Sprites/Effects/fissure` (3 étapes `fissure_0…2` ouvertes depuis le centre, descendue de `fissureDropPixels` 8 px), ouverture `openDuration` 0,4 s + 2 éclats d'annonce.
- Éruption : gerbe de 5 éclats + 3 cailloux (`transfo_cailloux`, ombre séparée via `TransformationRocks.BodyOf` / `ShadowOf`) qui sautent (14 px, 0,45 s) et restent 0,6 s au sol.
- Le sbire monte du sol en 0,4 s (`RiseDelay` 0,1 s après l'éruption, bas du sprite coupé sous le sol, tremblement 1 px) puis devient actif.
- Fissure entière `stayDuration` 2,2 s puis fondu `fadeDuration` 1 s ; affichage au sol background/20 au niveau 0.

### EnemyBeam (rayon tenu des boss)
- `Scripts/Enemies/EnemyBeam.cs` (`EnemySpecialAttack`) : charge `chargeDuration` (état `Special`, clips `*_special_charge_*`), puis tir (état `SpecialFire` de `Freezer.controller`, tag `Attack`, sans sortie ; clips de base `freezer_special_fire_*` jamais joués par Freezer / Raditz).
- Rayon tenu `holdDuration` puis relâché ; coupé si K.O. / ballon / étourdi / détruit ; chien de garde en `LateUpdate` : rayon relâché dès que la boucle de tir ne tourne plus (stase, ballon…).
- Tiré seulement aligné, ligne dégagée, entre `minDistance` et `range` cases ; `firingRange` = mise en place d'un ennemi `Melee` (il recule et s'aligne, puis revient au contact).
- `horizontalShotRowOffset` 0 = tir gauche / droite depuis sa propre rangée (1 = rangée au-dessus, l'ennemi se place alors une rangée sous Goku ; `EnemySpecialAttack.HorizontalRowOffset`, `EnemyController.IsAtFiringSpot` / `HasClearShotFromRow`).
- Pendant le tir, le tireur prend `ShooterSortingOffset` du rayon (devant en haut / côtés, sous lui vers le bas sur une cible).
- « ! » pendant la charge : `alertSprite` (`charge_alert`, vide = rien), `alertOffsetPixels`, `alertBouncePixels` 2 ; caché au tir ou si l'attaque est coupée.
- Clip de charge à garder plus long que `chargeDuration`, sinon l'état `Special` repart vers `Idle` avant le tir (Cell : `cell_special_charge_*` à 2 img/s ; Majin Buu : 1 s).
- Rayon ennemi : `KamehamehaBeam.firedByEnemy` coché = blesse Goku et les alliés sans compter comme un coup du joueur ; mécanique du rayon : voir `docs/combat.md`.
- `CellKamehameha` (inutilisé pour l'instant) : copie de `Kamehameha`, `hitLayers` SolidObjects + Player, 5 dégâts / 0,25 s, 8 cases, ne casse pas ; décalages haut (0,0), bas (1,14), gauche (0,17), droite (0,19).
- `EnemyController.HasClearShot` est public.

### Cell semi-parfait
- Boss seul (le Cell existant = forme parfaite). ✅
- Planches `Sprites/Enemies/Bosses/Cell_semi/` : `Cell_semi.png` 576×256 (disposition de `Cell.png` : 9 col. 64×64, rangées haut / bas / gauche / droite, droite dessinée), `cellsemi_<dir>_<col>`.
- `s1.png` 256×256 = 4 img 64×64 / dir `s1_<dir>_<col>` : 0-1 charge, 1 seule pendant la traversée, 2-3 arrivée ; `d0.png` 3 img `d0_0…2` ; `badge_Cell_semi.png` Single.
- Import : pivot (0.5,0.25), fond (52,188,136) = couleur transparente du PNG, 32 PPU, Point, sans compression, sans mipmaps.
- Clips `Animation/Enemies/Bosses/Cell_semi/cellsemi_idle/walk/attack/ranged_*` (16, rythme de Cell) + `CellSemi.overrideController`.
- Prefab `Prefabs/Common/Enemies/Bosses/Cell_semi/CellSemi` (copie de Cell sans `BossStasis`) : 50 PV, `Melee`, tir `EnemyKiBlast`, détection 10 / abandon 12, mort `d0` + explosions de Cell, `Boss` « Cell semi-parfait » + badge ; sprite de départ `cellsemi_bas_0`.

### Cell semi-parfait : charge (`ChargeDash`)
- `Scripts/Enemies/Bosses/ChargeDash.cs` (`EnemySpecialAttack`) : Goku aligné, même niveau, à `minDistance` 2-`range` 8 cases, chemin libre ; sinon il se place aligné à `firingRange` 3-6 (`maxRepositionTime` 3 s). ✅
- Annonce `chargeDuration` 0,5 s : « ! » `Sprites/Effects/charge_alert.png` (7×13) au-dessus de la tête (`alertOffsetPixels` (0,46), rebond 2 px à l'apparition).
- Chevrons `Sprites/Effects/charge_chevron.png` (16×16) sur chaque case de la trajectoire (jusqu'au 1er obstacle ou `maxDashCells` 8) ; vague de `chevronLitCount` 3 qui court vers la cible à `chevronCellsPerSecond` 12 ; au sol (background/20 au niveau 0).
- Pendant l'annonce : tremblement `shakePixels` 1 (perpendiculaire à la charge), `s1` 0 ↔ 1 (`chargeFramesPerSecond` 8) ; visée suivie jusqu'à `aimLockTime` 0,2 s avant le départ (Goku passé sur l'autre axe → Cell se retourne, chevrons refaits ; `EnemyController.TryGetPlayerDelta`).
- Ruée `s1` 1 à `dashCellsPerSecond` 18, case par case (`EnemyController.CanDashStep`), une seule ligne (`hitHalfWidth` 0).
- Images rémanentes : copie du sprite toutes les `afterimageSpacing` 0,5 case, alpha `afterimageAlpha` 0,5 → 0 en `afterimageFade` 0,15 s, ordre − 1 ; fondu autonome (`AfterimageFade`, voir `docs/combat.md`).
- Touché (Goku sur la case suivante ou qui y entre) : `damage` 20 (× rage), Goku ne bouge pas, Cell s'arrête devant ; raté : arrêt contre l'obstacle ou en bout de portée, sans étourdissement.
- Relance : ruée ratée → Cell se recale sur la ligne de Goku (glisse du plus petit écart, `maxRealignCells` 2 au plus, à la vitesse de la ruée, avec images rémanentes ; déjà aligné : se tourne seulement) puis `followUpCharges` 1 annonce courte `followUpChargeDuration` 0,3 s, si Goku est au même niveau et à ≤ `range`.
- Arrivée `s1` 2 puis 3 (`arrivalFramesPerSecond` 8), seulement à la fin ; l'Animator rendu regarde dans le sens de la dernière ruée.
- `cooldown` 5 s, `firstDelay` 2 s ; Animator coupé pendant l'attaque ; coupée (ballon, étourdi, mort) → tout remis en ordre ; garde corps à corps + Ki Blast.
- `EnemyController` public pour les attaques qui déplacent l'ennemi : `CanDashStep`, `IsPlayerAt`, `HitPlayer`, `MoveDuringSpecial`, `SnapToTargetCell`.
- Trace au sol : effet pixelfx `impacts/dash-trail` (`C:/Users/datat/pixelfx/src/fx/impacts/dash-trail.js`, option `style` a / b / c, style a = sillons) : deux sillons de terre, mottes, 2 bouffées de poussière, net 0,6 s puis effacé par grains (1,3 s). ⏳
- Planches `Sprites/Effects/cellsemi_trail_0…2.png` (3 variantes, 288×240, cases 48×48, 26 img `cellsemi_trail_<v>_<n>`, pivot centré) → prefabs `Prefabs/Common/Enemies/Bosses/Cell_semi/CellSemiTrail_0…2` (`OneShotEffect` 20 img/s).
- `ChargeDash.trailPrefabs` : un morceau tiré au hasard par case traversée (départ compris), posé quand Cell arrive au milieu, tourné (haut / bas) ou retourné (gauche), `trailFeetPixels` 12 px sous le centre pour gauche / droite, au sol (background/20).

### Cell imparfait
- Boss qui arrive avec des NPC et aspire leur énergie. ✅
- Planches `Sprites/Enemies/Bosses/Cell_imparfait/` : `Cell_imparfait.png` (disposition de Cell, `cellimparfait_<dir>_<col>`), `s1.png` 192×256 = 3 img 64×64 / dir `s1_<dir>_<col>` (0 queue levée, 1 coup de queue, 2 queue tendue), `d0` 3 img, badge Single ; pivot (0.5,0.25), 32 PPU, Point, sans compression.
- Clips `Animation/Enemies/Bosses/Cell_imparfait/cellimparfait_*` (16, copies de Cell semi) + `CellImparfait.overrideController`.
- Prefab `Prefabs/Common/Enemies/Bosses/Cell_imparfait/CellImparfait` (copie de `CellSemi` sans `ChargeDash`) : 50 PV, `Melee` + Ki Blast, mort `d0`, `Boss` « Cell imparfait ».
- `NpcEscort` (`Scripts/NPC/`) : au lancement, un NPC par prefab de la liste (les 4) sur une case libre à 1-2 pas ; à la mort de Cell, ceux qui restent disparaissent (fondu 0,5 s).
- `EnergyAbsorb` (`Scripts/Enemies/Bosses/`, `EnemySpecialAttack`, `cooldown` 3 s, `range` 8, `firstDelay` 1 s) : en combat, marche (`approachSpeed` 3,5, 4 s max) jusqu'au NPC libre le plus proche.
- Aspiration : `s1` 0 (0,15 s) → 1 puis 1 ↔ 2 (8 img/s) pendant `absorbDuration` 2 s ; le NPC joue ses images 5 ↔ 6 ; boules `Sprites/Effects/absorb_energy.png` (5×5) du NPC vers le corps de Cell, en courbe.
- Soin progressif : 20 % des PV max en `healTicks` 8 morceaux (un toutes les 0,25 s, un chiffre vert chacun).
- Coup reçu pendant l'aspiration = interrompue (NPC relâché, PV déjà pris gardés, pas de bonus).
- Aspiration finie : NPC perdu définitivement, laisse son t-shirt au sol (`GroundShirt` : 3 s puis effacé par grains en 1 s, background/9) ; Cell prend +15 % dégâts et +10 % vitesse cumulés par NPC (`EnemyController.DamageMultiplier` / `SpeedMultiplier`), éclat vert 0,3 s.
- Les NPC ne paniquent pas (choix util.).

### NPC
- Dossiers `Sprites/NPC/<Nom>/`, `Prefabs/NPC/<Nom>/<Nom>.prefab`, `Scripts/NPC/` (`DBZ.NPC`), `Animation/NPC/` (vide : images posées par script).
- 4 NPC : `HommeBrun`, `HommeBlond`, `FemmeBlonde`, `FemmeRousse`.
- Planche `<nom>.png` 112×128 = cases 16×32, 7 col. (0 attente, 1-4 marche, 5-6 absorption), rangées haut / bas / gauche / droite ; `<nom>_<dir>_<col>`, pivot centré ; fond (52,188,136) = couleur transparente du PNG.
- `tshirt.png` 32×32 Single par NPC (t-shirt laissé après l'absorption).
- `Npc.cs` : case par case ; suit son meneur (rattrape au-delà de 3 cases, promenade à 2 cases autour), reste autour de sa place pendant le combat.
- Bloque sa case (enfant `Cell`, SolidObjects), sans PV : les tirs de Goku s'arrêtent dessus sans effet.
- API : `Npc.All`, `Hold`, `Release`, `BeginAbsorb`, `FinishAbsorb`, `Vanish`. Dialogues : plus tard.

### Dabura
- Boss au crachat pétrifiant, corps à corps, sans Ki Blast. ✅
- Planches `Sprites/Enemies/Bosses/Dabura/` : `Dabura.png` 448×288 = 7 col. de 64×72 (0 attente, 1-4 marche, 5-6 coups, pas de tir), `dabura_<dir>_<col>`.
- `s1.png` 128×128 = crachat de face (`s1_gauche_0/1`, `s1_droite_0/1` : 0 bouche fermée, 1 ouverte) ; `s1_haut.png` (attente de dos, tête −1 / +1 px) `s1_haut_0/1` ; `d0.png` 1 image `d0_0`.
- Toutes en cases 64×72, pivot (0.5, 1/3) (pieds au même endroit qu'en 64×64) ; badge Single ; 32 PPU, Point, sans compression.
- Ombre (ellipse noire 24×10) collée sous chaque image, centrée, derrière les pixels, lignes 57-66 de la case 64×72.
- `p1.png` 48×64 = goutte : rangées haut / bas / gauche / droite × 3 images 16×16 (tête qui s'étire / s'écrase, queue qui ondule, gouttelettes), reflet toujours en haut à gauche (dessinée par direction, pas tournée), `p1_<dir>_<col>`, pivot centré.
- Clips `Animation/Enemies/Bosses/Dabura/dabura_idle/walk/attack_*` (12, copies de C19) + `Dabura.overrideController`.
- Prefab `Prefabs/Common/Enemies/Bosses/Dabura/Dabura` (copie de C19 sans `KiAbsorber`) : 100 PV, `Melee`, `moveSpeed` 4, sans tir, détection 10 / abandon 12, `Boss` « Dabura ».
- Crachat `Scripts/Enemies/Bosses/PetrifySpit.cs` (`EnemySpecialAttack`, images posées par script, Animator coupé) : se place aligné à `firingRange` 3-5, annonce `s1` 0 + tremblement 1 px (`windupDuration` 0,4 s), crache (`s1` 1 gardée 0,3 s) ; vers le bas = images tournées à gauche ; `cooldown` 8 s, `range` 6, `firstDelay` 2 s.
- Projectile `Prefabs/Common/Enemies/Bosses/Dabura/DaburaSpit` (copie d'`EnemyKiBlast`) : `p1` par direction, 3 images en boucle toutes les 0,4 case, 7 cases/s, 8 cases, 5 dégâts, sans impact, décalé de 12 px vers le haut (haut : 8), `Projectile.petrifyDuration` 2 s.
- Champ `Projectile.rotationOffsetDegrees` (inutilisé ici).
- Pétrification de Goku (`Petrification`, shader `Stone`, `StoneSkin`, `StoneShatter`) : voir `docs/combat.md`. Éclats de Dabura à sa mort : 10 + 5.
- Mort en pierre : `DisappearOnDeath.stoneMaterial` + `stoneDuration` 0,6 s, `stoneHoldDuration` 0,5 s, `stoneShatter` : `d0`, pierre qui monte, figé, éclate, détruit, sans explosions ; barre du boss vide dès le K.O., cachée quand il a éclaté.

### Yakon et Mini Yakon
- Boss à stase + sbires (comme Cell) et Final Flash ; tous ses coups retirent du Ki. 🧪
- Planches `Sprites/Enemies/Bosses/Yakon/` : `Yakon.png` 448×256 = 7 col. 64×64 (0 attente, 1-4 marche, 5-6 coups, pas de tir), `yakon_<dir>_<col>`.
- `s1.png` 2 img / dir : `s1_<dir>_0` charge, `_1` tir (bouche ouverte) ; `stase.png` = `d0.png` (identiques, voulu : silhouette noire), 6 img `stase_0…5` / `d0_0…5`.
- Import : pivot (0.5,0.25), badge Single, fonds = couleur transparente du PNG, 32 PPU, Point, sans compression, sans mipmaps.
- Clips `Animation/Enemies/Bosses/Yakon/` : `yakon_idle/walk/attack_*` (copies de C19), `yakon_special_charge_*` (`s1` 0, 2 img/s), `yakon_special_fire_*` (`s1` 1 seule) + `Yakon.overrideController`.
- Prefab `Prefabs/Common/Enemies/Bosses/Yakon/Yakon` (copie de Cell) : 100 PV, `Melee`, sans Ki Blast, détection 10 / abandon 12, mort `d0` 0→5 + explosions de Cell, `Boss` « Yakon », `kiDrainRatio` 1.
- Stase (`BossStasis`, seuils 50 / 25 %) : `stasisFramesOnce` (planche une fois, dernière image gardée), `reverseFramesOnExit` (sortie 5→0, invulnérable, puis `Idle`) ; sans bulle ni pulsation (`alpha` 1, `pulseColor` blanc) ; 5 Mini Yakon sortis de terre.
- Final Flash : `EnemyBeam` (`chargeDuration` 0,25 s, `holdDuration` 1,5 s, `minDistance` 3, `range` 6, `cooldown` 8 s, `firstDelay` 2 s, `firingRange` 3-5, « ! » `alertOffsetPixels` (0,58)). 🧪
- Rayon `Prefabs/Common/Enemies/Bosses/Yakon/YakonFinalFlash` (copie de `FinalFlash`, `firedByEnemy`) : 5 dégâts / 0,25 s, 8 cases, ne casse pas, `kiDrainRatio` 1 ; départ sur la bouche : bas (0,32), gauche / droite (0,16), haut (0,0) (au-delà de 32 px vers le bas : trou entre départ et corps).
- Perte de Ki (`KiDrain`, `kiDrainRatio`, chiffre violet `ki_loss_digits`) : voir `docs/combat.md`.

### Mini Yakon
- Planche `Sprites/Enemies/Common/MiniYakon/MiniYakon.png` 224×128, 7 col. 32×32 (5-6 coup de langue, début de langue dessiné), `miniyakon_<dir>_<col>`, pivot centré.
- `p1.png` 32×128 = suite de la langue `p1_haut/bas/gauche/droite`.
- Clips `Animation/Enemies/Common/MiniYakon/` (copies de Cell Jr) + `MiniYakon.overrideController`.
- Prefab `Prefabs/Common/Enemies/Common/MiniYakon/MiniYakon` (copie de Cell Jr) : 20 PV, sortie de terre, 2-4 zénis, `kiDrainRatio` 1.
- `TongueReach` (`Scripts/Enemies/`) : quand l'image col. 6 est affichée, `p1` posé dans la case devant (enfant `Tongue`, ordre + 1 = par-dessus Goku), décalé de (0,4) px à gauche / droite.
- `EnemyController.meleeReach` (1 par défaut ; Mini Yakon 2) : aligné, ligne dégagée, Goku à 1 ou 2 cases → il s'arrête et frappe sans approcher ; touché si Goku est encore dans la direction regardée à ≤ `meleeReach` à l'impact.

### Majin Buu
- Boss à distance : Ki Blast, bras qui s'allonge, rayon de l'antenne qui change Goku en bonbon, repas du bonbon et voyage dans le ventre. ✅ (rayon) ; reste ⏳
- Planches `Sprites/Enemies/Bosses/MajinBuu/` : `MajinBuu.png` 576×256 = disposition de Cell (9 col. 64×64 : 0 attente, 1-4 marche, 5-6 coups, 7-8 tir ; rangées haut / bas / gauche / droite, droite dessinée), `majinbuu_<dir>_<col>` ; `d0.png` 3 img `d0_0…2` ; `badge_MajinBuu.png` Single.
- Import : pivot (0.5,0.25), fond (71,255,187) = couleur transparente du PNG, 32 PPU, Point, sans compression, sans mipmaps, découpage copié de `Cell_semi`.
- Clips `Animation/Enemies/Bosses/MajinBuu/majinbuu_idle/walk/attack/ranged_*` (16, rythme de Cell semi) + `majinbuu_special_charge_*` (`s2` 0, 1 s) + `majinbuu_special_fire_*` (`s2` 1 ↔ 2, 8 img/s) dans `MajinBuu.overrideController`.
- Prefab `Prefabs/Common/Enemies/Bosses/MajinBuu/MajinBuu` (copie de `CellSemi` sans `ChargeDash`) : 100 PV, `Ranged` (`preferredRange` 3-5, `moveSpeed` 3), Ki Blast `EnemyKiBlast` (`rangedCooldown` 2), détection 10 / abandon 12, mort `d0` + 5 explosions jaunes, `Boss` « Majin Buu » + badge, `beamAimPixels` (0,14).
- `EnemyController.specials` : plusieurs attaques spéciales par ennemi, celle lancée tirée au hasard parmi les prêtes et utilisables ; la 1re sert à la mise en place d'un ennemi de corps à corps ; Buu : `ArmStretch` + `EnemyBeam`.

### Majin Buu : bras qui s'allonge (`ArmStretch`)
- `s1.png` 128×256 = 2 img 64×64 / dir `s1_<dir>_<col>` (0 armé, 1 bras tendu dont le début est dessiné jusqu'au bord de la case), pivot (0.5,0.25).
- `p1.png` 16×16 (dessiné vers le bas) : `p1_gant` (9×16, manchette jaune + poing, pivot bord haut au centre) ; `p1_bras` (tronçon rose, inutilisé) ; fond (71,127,255) = couleur transparente du PNG.
- `Scripts/Enemies/Bosses/ArmStretch.cs` (`EnemySpecialAttack`, images posées par script, Animator coupé) : armé `windupDuration` 0,3 s + tremblement 1 px, image 1 et bras qui s'allonge (`extendDuration` 0,1 s), tenu 0,2 s, rentré 0,15 s. ⏳
- Suite du bras = tranche d'1 px prise au bord de l'image 1 (`edgeSlices`, raccord exact) étirée par code (enfant `StretchArm`) ; gant au bout (enfant `StretchGlove` : bas tel quel, haut retourné, côtés tournés d'un quart de tour).
- Même longueur visible partout : `armPixels` 80, moins la part dessinée `drawnArmPixels` (haut 24, bas 28, côtés 11) → poing en case 4 (haut, côtés) ou 3 (bas) ; arrêté au bord de la dernière case libre (mur, case pleine).
- `damage` 15 une fois si Goku est sur une case couverte ; devant les persos (ordre +1) ; Goku aligné, même niveau, ligne dégagée, à ≤ portée du poing ; `cooldown` 6 s, `range` 4, `firstDelay` 2 s.
- `EnemySpecialAttack.Interrupt()` (virtuelle) : `ArmStretch` rentre le bras et rend l'Animator tout de suite (utilisé par Super Buu).

### Majin Buu : rayon de l'antenne
- `s2.png` 192×256 = 3 img 64×64 / dir `s2_<dir>_<col>` (0 charge, 1-2 tir alternés), pivot (0.5,0.25), fond (71,127,255).
- `p2.png` 40×8 dessiné vers la droite, fond (42,76,150) : `p2_depart` (col. 0-15, étincelle sur l'antenne), `p2_corps` (16-31), `p2_bout` (24-39 = moitié du corps + pointe de 8 px ; sert aussi d'impact), pivot centré.
- `EnemyBeam` : `chargeDuration` 0,5 s, `holdDuration` 1,5 s, `cooldown` 8 s, `range` 6, `minDistance` 3, `firstDelay` 2 s ; « ! » `alertOffsetPixels` (0,46) (au-dessus de l'antenne), `alertBouncePixels` 2. ✅
- Prefab `Prefabs/Common/Enemies/Bosses/MajinBuu/MajinBuuBeam` (copie de `YakonFinalFlash`) : 2 morceaux par case, 5 dégâts / 0,25 s, `kiDrainRatio` 0, `clashHue` 330, `clashPaleness` 0,5, bout de trace rose, `candyDuration` 4 s.
- Centré sur l'antenne (`*OffsetPixels`) : droite (9,20), gauche (−9,21), haut (2,14), bas (−1,30) (centre du dessus du crâne, rayon devant le visage).
- Départ reculé de plus d'un morceau (vers le bas : 30 px) → morceaux de corps en plus (`extraStartFillers`) et rayon en pente vers Goku : voir `docs/combat.md`.
- `candyDuration` > 0 : le rayon ne fait plus de dégâts, le joueur touché devient bonbon (`CandyCurse`, voir `docs/combat.md`) ; durée repartie tant qu'il est touché ; autres cibles : rien.

### Majin Buu : bonbon côté ennemi (`CandyChaser`)
- `Scripts/Enemies/Bosses/CandyChaser.cs` sur le prefab `MajinBuu` : tant que Goku est bonbon, vitesse × `speedMultiplier` 1,3 et `EnemyController.HoldsFire` (ni tir, ni attaque spéciale, ni mise en place). ⏳
- `EnemyController.SideOnly` : places de tir limitées aux côtés à 1 case → Buu va se coller à gauche ou à droite du bonbon et y attend sans frapper.
- Collé : bonbon attrapé aussitôt → `CandyCurse.Swallow()` (Goku caché, immobile, invulnérable, le bonbon ne finit pas).
- Planche `MajinBuu/eat.png` 448×128 : 7 img 64×64, rangée du haut tournée à gauche `eat_gauche_0…6`, du bas à droite `eat_droite_0…6`, pivot (0.5,0.25), fond (52,188,136) ; 0 main tendue, 1 bonbon porté à la bouche, 2-4 il avale de face, 5 ventre, 6 sourire.
- Repas : main tendue 0,3 s (image seule), images 1 à `swallowFrame` 4 (`eatFrameDurations` 0,25 / 0,2 / 0,2 / 0,2 s), puis Goku envoyé dans le ventre (fondu `fadeDuration` 0,3 s vers `bellyScene` `InsideBuu`).
- Scène du ventre absente : fin du repas (images 5-6) et Goku relâché avec le « pouf » ; raté → nouvel essai après `retryDelay` 1 s ; pas d'essai pendant le « pouf » (`CanBeEaten`).
- Coups reçus pendant le repas : pas d'interruption ; Buu tué pendant le repas : Goku relâché.
- `CandyChaser.Start` : au retour du ventre, le Buu de même place de départ reprend sa place et ses PV du repas.

### Majin Buu : ventre (`BellyTrip`, `BellyExit`)
- `Scripts/Enemies/Bosses/BellyTrip.cs` (statique) : scène et case de retour, Buu reconnu par sa place de départ, sa place et ses PV au repas ; `PlayerState.Save` garde PV, Ki et forme. ⏳
- `Scripts/Enemies/Bosses/BellyExit.cs` (objet `BellyExit` de `InsideBuu`) : porte de sortie à `doorCell` (3,6) ; `closedLayer` `Decor 3` (vide = `Decor 2`) ; `blockingTile` = `collision_plein` posée en jeu sur `CollisionsSol` tant qu'elle est fermée.
- Ouverture : tous les ennemis de la scène K.O. (après en avoir vu au moins un ; Blisters et tourelles comptés) → `openDelay` 0,5 s → tuile fermée retirée + case libérée.
- Sortie : Goku arrivé à pied sur la case → fondu 0,3 s → retour dans `BellyTrip.ReturnScene` sur la case de Goku au repas, tourné vers Buu ; scène de retour rechargée (autres ennemis remis à neuf).
- `SceneTransition.Arrival.UsePosition` / `Position`, lus par `PlayerController.PlaceAtArrival` ; arrivée sans scène de départ ni case = Goku reste à la place du Player de la scène.
- Scène lancée directement : retour vers `fallbackScene` `Overworld` ; mort dans le ventre : mort normale.
- ⚠️ `BellyTrip` reconnaît Buu par sa place de départ : ne pas poser Majin Buu et Super Buu au même endroit.

### Scène `InsideBuu`
- `Scenes/InsideBuu.unity`, 4e du build : copie vidée d'`OtherWorld` (portes et `Spline` retirées), lentille 8,4375 (×2), Player en (0.5,0.5), peinte par l'util.
- Porte : fermée `D9_103` sur `Decor 3`, ouverte `D9_102` sur `Decor 2` dessous, mur `D9_203` sur `Decor 1`, case (3,6).
- Collisions : 62 cases peintes sur `CollisionsSol` (murs de la 1re rangée franchissables, voulu).
- Ennemis du ventre : 2 `Blister` ((−3.5,−2.5), (4.5,−2.5)) + 3 `BloodCell` ((−3.5,−0.5), (4.5,−0.5), (0.5,−4.5)), places à ajuster par l'util. ; fiches de ces ennemis : voir la section des ennemis du ventre.

### Super Buu
- Mêmes attaques et fonctionnement que Majin Buu + renvoi des Ki Blast. ✅
- Planches `Sprites/Enemies/Bosses/SuperBuu/` (mêmes tailles et dispositions que `MajinBuu/`, fond (52,188,136) ; `p1` / `p2` = copies exactes de celles de Majin Buu) : `superbuu_<dir>_<col>`, `s1_…`, `s2_…`, `eat_…`, `d0_…`, `p1_gant`, `p2_…`, badge Single.
- `s3.png` 256×256 = 4 img 64×64 / dir `s3_<dir>_0…3` (rangées haut, bas, gauche, droite), pivot (0.5,0.25) : renvoi.
- Clips `Animation/Enemies/Bosses/SuperBuu/superbuu_*` (24, rythme de Majin Buu) + `SuperBuu.overrideController`.
- Prefabs `Prefabs/Common/Enemies/Bosses/SuperBuu/SuperBuu` (copie de `MajinBuu`, `Boss` « Super Buu » + badge) et `SuperBuuBeam` (copie de `MajinBuuBeam`).
- Bras (`ArmStretch`) : `edgeSlices` haut (33,63,5,1), bas (26,0,5,1), gauche (0,35,1,5), droite (63,35,1,5) ; `drawnArmPixels` haut 24, bas 23, côtés 11.
- Rayon (`SuperBuuBeam`) sur le bout de l'antenne : haut (0,27), bas (0,27), gauche (−10,30), droite (10,29).
- Renvoi `Scripts/Enemies/Bosses/KiReflector.cs`, appelé par `Projectile.Hit` (comme `KiAbsorber`) : tout Ki Blast (`Projectile.absorbable`) ne fait aucun dégât à Buu et repart en sens inverse sur sa ligne, au niveau du tir reçu.
- Tir renvoyé : `reflectedPrefab` `EnemyKiBlast` (`damage` 10, `spawnOffset` 0,75, `Owner` = Buu).
- Animation `s3` de la direction tournée vers le tireur (`framesUp/Down/Left/Right`) à 6 img/s (0,67 s), Animator coupé, Buu en pause (`IsPaused`) pendant les 4 images, puis `animator.Play(Idle)` ; jamais relancée si déjà en cours.
- Ki Blast reçu pendant un coup ou un Ki Blast de Buu : cette attaque est coupée et `s3` est joué ; pendant le bras (`KiReflector.interruptibleSpecials` = `ArmStretch`, `EnemySpecialAttack.Interrupt()`) : bras coupé aussi.
- Pendant le rayon et sa charge : renvoi sans `s3`, le rayon continue (`EnemyController.IsAttacking`, `IsSpecialAttacking`, `RunningSpecial`).
- `EnemyController.Freeze` remet à zéro les déclencheurs `attack` / `rangedAttack` (un coup coupé n'est jamais relancé tout seul).
- Limite : un joueur qui tire au bon moment peut empêcher Buu de tirer ses Ki Blast.

### Kid Buu
- Boss de corps à corps qui perd des morceaux de gelée ; les morceaux le soignent et peuvent le reformer à sa mort. ✅
- Planches `Sprites/Enemies/Bosses/KidBuu/` : `KidBuu.png` 288×128 = disposition de Dr Gero (9 col. 32×32 : 0 attente, 1-4 marche, 5-6 coups (6 = coup tournant), 7-8 Ki Blast), `kidbuu_<dir>_<col>`, pivot centré.
- `d0.png` 160×64 = 5 images 32×64 `d0_0…4` (il gonfle, gouttes qui s'envolent, 4 = en miettes), pivot (0.5, 0.25) ; fonds = couleur transparente du PNG ((52,188,136) / (123,148,0)) ; `badge_KidBuu.png` Single ; 32 PPU, Point, sans compression, Full Rect.
- `kidbuu_morceau.png` 256×140, cases 32×20, pivot (0.5, 0.95) : bout de Buu tiré d'une vidéo de l'util., aux couleurs de Kid Buu (≈ 14×11 px) ; rangée `grand_rampe` = 3 poses (à plat, en arche, roulé) × 2, `grand_attente` = pose à plat × 6, `grand_eclat` 6, `bave_grand` 4 ; les images `petit` ne servent plus.
- `kidbuu_reformation.png` 192×64 = 6 images 32×64 `kidbuu_reformation_0…5`, pivot (0.5, 0.25) comme `d0` : boule, deux bosses, colonne, grosse masse (tirées de la vidéo), silhouette en gelée, Kid Buu tout rose (ajoutées).
- Bouts et reformation : propres à Kid Buu, pas aux autres Buu (choix util., 30/12/2026).
- Clips `Animation/Enemies/Bosses/KidBuu/kidbuu_*` (16, copies de Dr Gero) + `KidBuu.overrideController`.
- Prefab `Prefabs/Common/Enemies/Bosses/KidBuu/KidBuu` (copie de C17 sans `KiAbsorber` ni `BossRage`) : 100 PV, `Melee`, `moveSpeed` 4,5, Ki Blast `EnemyKiBlast` (`rangedCooldown` 4), détection 10 / abandon 12, `Boss` « Kid Buu » + badge, `DisappearOnDeath` (`d0` 6 img/s, sans explosions : `explosionPrefab` vide) ; sprite de départ `kidbuu_bas_0`.
- `KidBuuRegen` (`Scripts/Enemies/Bosses/`) : un morceau tous les 10 % des PV max perdus (cumulés, `pieceEveryRatio` 0,1), 8 au plus en même temps, sur une case libre à 1-3 pas (`SpawnCells`) ; morceau qui le touche = +5 % PV (chiffre vert).
- Mort avec des morceaux en vie (`IDeathOverride` de `DisappearOnDeath.cs`, `ContinueDeath(skipAnimation)`) : `d0`, dernière image 0,15 s, il disparaît (barre vide et grisée, `IsInvulnerable`, `EnemyController.IsPaused`), les morceaux rampent vers la case de sa mort.
- Dès qu'un morceau y arrive, la boule (`kidbuu_reformation_0`) apparaît et les suivants s'y fondent : `arrivalGrace` 1,5 s pour les autres, puis reformation (`reformFrames` 0 à 5, 8 img/s) avec 10 % des PV par morceau arrivé, 50 % au plus (`Health.Revive`, chiffre vert) ; pas de limite de résurrections. 🧪
- Aucun morceau arrivé (tous détruits) ou 12 s écoulées = vraie mort (il disparaît en miettes). Morceau qui se fondait dans Kid Buu au moment de sa mort : compte comme arrivé.
- Rien au sol tant qu'aucun morceau n'est arrivé ; un morceau arrivé pendant `d0` montre la boule dès la fin de l'animation ; un morceau arrivé pendant la reformation compte sans la faire repartir (`isGathering`). 🧪
- Sa case reste bloquée pendant toute la mort (collider gardé) ; les morceaux ignorent ses colliders ; les techniques du joueur traversent les cibles à 0 PV (`HeightLevel.IsDeadTarget`, voir `docs/combat.md`).

### Kid Buu : morceaux (`KidBuuPiece`)
- Prefab `Prefabs/Common/Enemies/Bosses/KidBuu/KidBuuPiece` : `Health` 1 PV, `HeightLevel`, enfant `Cell` (SolidObjects 0,9) qui suit le dessin, `HitFlash`, `DamagePopupSpawner` (chiffre à (0 ; 0,25), affiche les PV retirés, donc « 1 »).
- Saut en cloche 0,35 s (18 px, au-dessus des persos), tremble 0,6 s (fenêtre du joueur), puis rampe case par case à 2,2 cases/s (`GridPathfinder`, cases réservées entre morceaux, contourne les cases occupées) en laissant de la bave (background/5, 1,4 s).
- Collé à Kid Buu sans mur : se fond en lui (0,15 s).
- Une attaque du joueur le fait éclater (6 images) après `hitPauseBeforeBurst` 0,1 s (clignotement rouge).
- Les Ki Blast de Kid Buu le traversent (`IOwnedPart`, lu par `Projectile.IsOwner`).

## Ennemis classiques

### Faucon
- Ennemi fuyard toujours touchable qui fonce frapper par moments, en piqué. ✅
- Planche `Sprites/Enemies/Common/Hawk/hawk.png` 256×128 = 8 col. × 4 rangées 32×32 (haut, bas, gauche, droite ; droite = miroir de gauche) : 0-4 vol (même à l'arrêt), 5 annonce / coup, 6 piqué / coup, 7 rebond ; fond (0,255,255) = couleur transparente du PNG.
- `hawk_<dir>_<col>`, pivot centré, 32 PPU, Point, sans compression ; pas de mort dessinée (1 explosion grise).
- Ombre `hawk_shadow.png` (72×8, 3 ellipses `hawk_shadow_0…2`, noir alpha 128 = 50 %).
- Clips `Animation/Enemies/Common/Hawk/hawk_idle/walk_*` (col. 0-4, 10 img/s) + `hawk_attack_*` (col. 5 0,1 s puis col. 6 0,25 s = 0,35 s) + `Hawk.overrideController`.
- Prefab `Prefabs/Common/Enemies/Common/Hawk/Hawk` (copie de `CellJr`) : 20 PV, style `Ranged` sans tir (`preferredRange` 3-5), `meleeDamage` 4 (coincé), `meleeHitTime` 0,3 (touche ~0,1 s après la col. 6), `moveSpeed` 3, détection 6 / abandon 10, 2-4 zénis.
- Ombre : enfant `Shadow` (`hawk_shadow_1`, ellipse 18×6, 16 px sous le centre, background/5), cachée à la mort. ✅
- `Scripts/Enemies/FleeAndStrike.cs` : une fois Goku repéré, alterne fuite (`fleeDuration` 3-4 s, style `Ranged`, recule au contact, × `fleeSpeedMultiplier` 1,3) et attaque (style `Melee`, × `attackSpeedMultiplier` 1,5, `strikesPerAttack` 1 coup de `strikeDamage` 8 via `DamageMultiplier`) ; pas pu frapper en `maxAttackDuration` 3 s → fuite.
- `EnemyController` : `Style` (style changeable en jeu), `MeleeDamage`, événement `MeleeAttackDone` ; un ennemi `Ranged` ne compte plus son propre collider comme obstacle (`BlocksShot`).
- Piqué `Scripts/Enemies/HawkDive.cs` (`EnemySpecialAttack`, seulement en phase d'attaque : `FleeAndStrike.IsAttacking` ; fin → `FleeAndStrike.DiveDone()` = fuite) : se place aligné à `firingRange` 2-5 (`maxRepositionTime` 3 s, `retryDelay` 0,5), `cooldown` 0. ⏳
- Annonce col. 5 `windupDuration` 0,3 s, piqué col. 6 à `diveCellsPerSecond` 10 avec images rémanentes ; touche Goku sur la case suivante (`damage` 8, sans multiplicateur : `EnemyController.HitPlayer(dégâts, applyMultiplier)`), Goku ne bouge pas.
- Touché : rebond de `returnCells` 3 cases en restant tourné vers Goku, image fixe `hawk_<direction du piqué>_7` (`returnColumn` 7 ; −1 = retour en vol col. 0-4 à `flightFramesPerSecond` 10).
- Raté : continue tout droit `overshootCells` 3 cases après la place de Goku (ou jusqu'à l'obstacle) ; Animator coupé pendant l'attaque.
- Traversée de Goku (`passesThrough`, `passThroughCells` 3, `diveSortingBoost` 2) : code gardé, décochée sur le prefab (`passesThrough` faux, `diveSortingBoost` 0) ; recocher pour la réessayer.
- Images rémanentes à fondu autonome (`AfterimageFade`) : voir `docs/combat.md`.
- Un faucon est posé dans `Overworld` près de (299,218).

### Ptérodactyles
- Même fonctionnement que le faucon (`FleeAndStrike` + `HawkDive`, rebond col. 7), gros sprite.
- Planches 512×256 = 8 col. de 64×64 (disposition du faucon : vol 0-4, annonce 5, piqué 6, rebond 7 ; rangées haut / bas / gauche / droite), pivot centré (ailes qui débordent, collision 1 case), fond (71,255,187), 32 PPU, Point, sans compression.
- Ombre `hawk_shadow_2` (24×8, 50 %) à 30 px sous le centre (effet de hauteur). ✅
- Mort : 3 explosions grises (centre (0,0), ±16 px, écart 12, 0,15 s).

| Version | Planche | Clips + Override | Prefab | PV | Piqué | Coup coincé / attaque | Zénis | Statut |
|---|---|---|---|---|---|---|---|---|
| Bleu | `Sprites/Enemies/Common/Pterodactyl/Bleu/Pterodactyl.png`, `pterodactyl_<dir>_<col>` | `Animation/Enemies/Common/Pterodactyl/Bleu/pterodactyl_*` (12) + `Pterodactyl.overrideController` | `Prefabs/Common/Enemies/Common/Pterodactyl/Bleu/Pterodactyl` | 60 | 14 | 8 / 12 | 5-9 | ⏳ |
| Rouge (col. 6 redessinée) | `…/Pterodactyl/Rouge/Pterodactyl2.png`, `pterodactyl2_<dir>_<col>` | `…/Pterodactyl/Rouge/pterodactyl2_*` (12) + `Pterodactyl2.overrideController` | `…/Pterodactyl/Rouge/Pterodactyl2` | 90 | 18 | 10 / 15 | 8-12 | ✅ |

- Coup en phase d'attaque = `FleeAndStrike.strikeDamage`.

### Alligator
- Ennemi classique de corps à corps seul. ✅
- Planche `Sprites/Enemies/Common/Alligator/Alligator.png` 224×128 = disposition de Cell Jr (7 col. 32×32 : 0 attente, 1-4 marche, 5 gueule ouverte, 6 gueule qui se referme ; rangées haut / bas / gauche / droite, droite dessinée), fond (71,255,187).
- `alligator_<dir>_<col>`, pivot centré, 32 PPU, Point, sans compression, sans mipmaps.
- Clips `Animation/Enemies/Common/Alligator/alligator_idle/walk/attack_*` (12, rythme de Cell Jr) + `Alligator.overrideController`.
- Prefab `Prefabs/Common/Enemies/Common/Alligator/Alligator` (copie de `CellJr` sans `GroundEmergence` ni `alwaysChases`) : 30 PV, `Melee`, `meleeDamage` 5, `moveSpeed` 3, détection 6 / abandon 10 (se promène sinon), 2-4 zénis, 1 explosion grise.
- Sert de base aux ennemis classiques suivants (copies de l'Alligator).

### Destroyer
- Ennemi classique grand sprite (64×64, collision 1 case), griffes + lance-flammes, en versions de force croissante.
- Planche `Sprites/Enemies/Common/Destroyer/Rouge/Destroyer.png` 448×256 = disposition de Yakon (7 col. 64×64 : 0 attente, 1-4 marche, 5 coup armé, 6 coup de griffes ; rangées haut / bas / gauche / droite, droite dessinée ; ombre lignes 58-63), fond (71,255,187).
- `destroyer_<dir>_<col>`, pivot (0.5,0.25), 32 PPU, Point, sans compression ; pas de mort ni de tir dessinés.
- `s1.png` 256×256 = 4 img 64×64 / dir `s1_<dir>_<col>` (0 charge, 1-3 tir alternés), pivot (0.5,0.25), dans le dossier de chaque version.
- Flammes communes `Sprites/Enemies/Common/Destroyer/p1.png` 160×32 = `p1_0…4` 32×32 pivot centré (0 petite flamme, 1 grande flamme, 2 flammes à débris dessinée vers le haut, 3 fumée, 4 boule grise ; fond (0,64,51)).
- Clips `Animation/Enemies/Common/Destroyer/Rouge/destroyer_*` (12, copies de l'Alligator) + `Destroyer.overrideController`.
- Prefab `Prefabs/Common/Enemies/Common/Destroyer/Rouge/Destroyer` (copie de l'Alligator) : 60 PV, `meleeDamage` 8, `moveSpeed` 3, détection 6 / abandon 10, 3-6 zénis, `beamAimPixels` (0,14). ✅
- Mort : 3 explosions grises (centre (0,16), ±16 px, écart 12, 0,15 s). ✅
- Un Destroyer est posé dans `Overworld` juste au-dessus du départ de Goku.

### Destroyer : lance-flammes
- `Scripts/Enemies/FlameThrower.cs` (`EnemySpecialAttack`) : charge `s1_0` 0,3 s + « ! » (`charge_alert`, (0,58)), tir `s1_1-3` à 8 img/s pendant `holdDuration` 1 s. ⏳
- Goku aligné, même niveau, à 1-`range` 2 cases, ligne dégagée (`firingRange` 1-2) ; `cooldown` 6 s, `firstDelay` 2 s ; garde ses griffes.
- `Scripts/Enemies/FlameBurst.cs` (objet indépendant `FlameBurst` au bout du canon, `nozzlePixels` haut (−16,44), bas (16,−4), gauche (−30,13), droite (29,11)).
- Déroulé : flamme `p1_1` qui sort (0,07 s), boule `p1_4` qui file jusqu'à 30 px (0,17 s), puis amas accroché au canon qui s'allonge jusqu'à `frontPixels` 44.
- Amas : flammes `p1_0/1` à l'arrière, fumée `p1_3` (rangées tous les 7 px, 2 par rangée), 3 flammes `p1_2` (retournées) au bout ; frémit 15 fois / s (décalages ±2-3 px, retournements au hasard) ; `p1_2` / `p1_4` tournées selon le tir, flammes et fumée toujours droites.
- Bras baissé : l'amas s'arrête sur place et s'éteint en `fadeDuration` 0,4 s (arrière, fumée, puis bout) ; le robot attend l'extinction sur place, en attente. ⏳
- Affichage : ordre +2 (devant le robot et Goku) ; vers le haut, seuls les morceaux à moins de `nearCanonPixels` 12 px du canon restent derrière le robot (ordre −1). ✅
- Dégâts : `damage` 3 toutes les 0,25 s sur les cases 1-2 devant (arrêtées par les murs) tant que l'amas est dense (tir + début de l'extinction) + brûlure `burnDuration` 3 s, 2 dégâts / 0,5 s, icône `burn_anim`.
- Calage du canon vérifié vers le bas seulement ; gauche / droite / haut calés sur la planche. ⏳

### Destroyer vert
- Version plus forte, même fonctionnement (réglages du lance-flammes compris). ✅
- Planches `Sprites/Enemies/Common/Destroyer/Vert/` (`DestroyerVert.png`, `s1.png` ; Destroyer recoloré, 3 rouges → 3 verts), réglages + découpage du Destroyer (`destroyervert_<dir>_<col>`, `s1_<dir>_<col>`) ; flammes = `p1` commun.
- Clips `Animation/Enemies/Common/Destroyer/Vert/destroyervert_*` (12) + `DestroyerVert.overrideController`.
- Prefab `Prefabs/Common/Enemies/Common/Destroyer/Vert/DestroyerVert` : 90 PV, griffes 10, lance-flammes 4 / 0,25 s, brûlure 3 / tic, 5-9 zénis.

## Ennemis classiques (autres familles)

Chemins : `Sprites/Enemies/Common/<Famille>/`, `Animation/Enemies/Common/<Famille>/`, `Prefabs/Common/Enemies/Common/<Famille>/` (une version par sous-dossier si les noms de fichiers se répètent, voir « Rangement des déclinaisons »). Sauf mention : planches de l'util., fond (71,255,187) = couleur transparente du PNG, 32 PPU, Point, sans compression, sans mipmaps ; détection 6 / abandon 10 ; mort = 1 explosion grise (`EnemyExplosion`). Aucun de ces ennemis n'est posé dans une scène.

### Destroyer doré
- 3e version du Destroyer (même fonctionnement, lance-flammes compris ; Destroyer rouge / vert : voir plus haut dans ce fichier) : corps gris → doré / orangé (7 couleurs, touches rouges gardées).
- `Sprites/…/Destroyer/Or/` (`DestroyerOr.png`, `s1.png`), découpage du Destroyer (`destroyeror_<dir>_<col>`) ; flammes = `p1` commun du Destroyer.
- `Animation/…/Destroyer/Or/` : 12 clips `destroyeror_*` + `DestroyerOr.overrideController`.
- Prefab `Prefabs/Common/Enemies/Common/Destroyer/Or/DestroyerOr` (copie du vert) : 120 PV, griffes 12, lance-flammes 5 / 0,25 s, brûlure 4 / tic, 8-12 zénis. ✅

### Eggbot
- Corps à corps sans rien de spécial, même robot recoloré (rouge, bleu, vert, doré).
- Planches 224×128 = disposition de l'Alligator (7 col. 32×32 : 0 attente, 1-4 marche, 5-6 coup avec trait blanc ; rangées haut / bas / gauche / droite, droite dessinée), toutes dans `Eggbot/` (`Eggbot.png` … `Eggbot4.png`), découpage de l'Alligator (`eggbot_<dir>_<col>`, `eggbot2_…`, `eggbot3_…`, `eggbot4_…`).
- `Animation/…/Eggbot/` : 12 clips par version (`eggbot*_idle/walk/attack_*`, rythme de l'Alligator) + `Eggbot…Eggbot4.overrideController`.
- Prefabs `Eggbot/Eggbot…Eggbot4` (copies de l'Alligator). ✅

| Version | PV | Coup | Spécial | Vitesse | Zénis |
|---|---|---|---|---|---|
| `Eggbot` (rouge) | 25 | 4 | — | 3 | 2-4 |
| `Eggbot2` (bleu) | 40 | 6 | — | 3 | 3-5 |
| `Eggbot3` (vert) | 60 | 8 | — | 3,5 | 4-7 |
| `Eggbot4` (doré) | 80 | 10 | — | 3,5 | 6-10 |

### Kuma Mercenary
- Corps à corps (sabre), **coups qui font saigner** (`MeleeBleed`, voir `docs/combat.md`) ; 3 versions (brun, orange-rouge, bleu-vert).
- Planches 224×128 = disposition de l'Alligator (col. 5-6 coup de sabre), dans `KumaMercenary/` (`KumaMercenary.png`, `…2`, `…3`), `kumamercenary_<dir>_<col>`, `kumamercenary2_…`, `kumamercenary3_…`.
- `Animation/…/KumaMercenary/` : 12 clips par version + `KumaMercenary…3.overrideController` ; prefabs `KumaMercenary/KumaMercenary…3` (copies de l'Alligator).
- Saignement : `bleedDuration` 3 s, `bleedInterval` 0,5 s, icône `bleed_icon` / animée `bleed_anim_0…3`. ✅

| Version | PV | Coup | Spécial | Vitesse | Zénis |
|---|---|---|---|---|---|
| `KumaMercenary` (brun) | 35 | 5 | saignement 2 / tic | 3 | 3-5 |
| `KumaMercenary2` (orange-rouge) | 55 | 7 | saignement 3 / tic | 3,5 | 4-7 |
| `KumaMercenary3` (bleu-vert) | 80 | 9 | saignement 4 / tic | 3,5 | 6-10 |

### Samurai / Ronin / Shogun
- Corps à corps (sabre), **coups qui font saigner** comme le Kuma Mercenary (`MeleeBleed` : 3 s, un tic toutes les 0,5 s = 6 tics) ; même silhouette recolorée (rouge, noir, doré). ✅
- `Samurai/` (Sprites / Animation / Prefabs, même niveau) : planches 224×128 = disposition et réglages du Kuma Mercenary, `samurai_`, `ronin_`, `shogun_<dir>_<col>` ; 12 clips + `<Nom>.overrideController` par version ; prefabs copiés de `KumaMercenary`.

| Version | PV | Coup | Spécial | Vitesse | Zénis |
|---|---|---|---|---|---|
| `Samurai` (rouge) | 60 | 7 | saignement 3 / tic | 3,5 | 4-7 |
| `Ronin` (noir) | 90 | 10 | saignement 4 / tic | 4 | 6-10 |
| `Shogun` (doré) | 130 | 13 | saignement 5 / tic | 4 | 8-12 |

### Ladybug
- À distance, une seule attaque (taser qui étourdit Goku) ; 3 versions dans `Ladybug/Rouge|Bleu|Vert/` (Sprites / Animation / Prefabs).
- Planches rouges : `Ladybug.png` 80×128 = **cases 16×32** (insecte qui vole en haut de la case, ombre au sol en bas), 5 col. (vol, ailes qui battent), rangées haut / bas / gauche / droite (droite dessinée), `ladybug_<dir>_<col>` ; `s1.png` 64×128 = 4 col. 16×32 (0 charge, 1-3 tir, lueur rose du dard), `s1_<dir>_<col>` ; pivot centré (ombre aux pieds de Goku), Full Rect.
- Bleue : rouges → bleus, lueur du dard bleu clair (`Ladybug2.png`, `ladybug2_<dir>_<col>`) ; verte : rouges → verts, lueur vert pâle (`Ladybug3.png`, `ladybug3_<dir>_<col>`) ; `s1.png` par version, découpage de la rouge.
- Clips : 12 par version (`ladybug_*`, copies du faucon : vol col. 0-4 en boucle ; coups → images 0-1, jamais joués) + `Ladybug` / `Ladybug2` / `Ladybug3.overrideController`.
- Prefab rouge `Ladybug/Rouge/Ladybug` (copie de l'Alligator) : `Ranged` `preferredRange` 2-3, **`EnemyController.noMelee`** (coincé, il attend son tir tourné vers Goku, sans coup), détection 6 / abandon 10, `beamAimPixels` (0,8) ; bleue / verte copiées de la précédente.
- **Taser** `Scripts/Enemies/TaserShot.cs` (`EnemySpecialAttack`, `range` 3, `firstDelay` 1 s) : Goku aligné, même niveau, à 1-3 cases, ligne dégagée ; charge `s1_0` 0,3 s, puis `s1` 1-3 à 8 img/s.
- Dard + fil électrique en zigzag d'1 px **dessinés par code** (texture créée en jeu, redessinée chaque image : cyan (49,255,255), pixels blancs au hasard 35 %, dard pointe blanche / pinces / contour (0,165,165)), enfant `TaserWire` tourné autour du nez, ordre +2 ; fil cyan sur toutes les versions.
- `nozzlePixels` : haut (−1,15), bas (−1,5), gauche (−6,7), droite (6,7).
- Dard à `cellsPerSecond` 15 jusqu'à 3 cases (murs : `CanTechniquePass`) ; Goku sur une case traversée → planté à `bodyStopPixels` 8 avant le centre de sa case, dégâts + étourdissement, planté 0,2 s ; raté : 0,05 s au bout ; retour 0,15 s ; coupé (mort, ballon…) → tout rendu.
- Étourdissement de Goku (`Stun`, `PlayerController.IsStunned` / `IsImmobilized`) : voir `docs/combat.md`.
- Statuts : rouge 🧪, bleue ✅, verte ⏳.

| Version | PV | Coup | Spécial | Vitesse | Zénis |
|---|---|---|---|---|---|
| `Ladybug` (rouge) | 20 | — | taser 4, étourdit 0,6 s, `cooldown` 2,5 s | 3,5 | 2-4 |
| `Ladybug2` (bleue) | 35 | — | taser 6, étourdit 0,8 s, toutes les 2 s | 3,5 | 4-7 |
| `Ladybug3` (verte) | 50 | — | taser 8, étourdit 1 s, toutes les 1,8 s | 3,5 | 6-10 |

### Taopaipai
- Corps à corps + Ki Blast de temps en temps (comme C17 / C18, sans absorption ni rage, pas un boss).
- `Taopaipai/` : `Taopaipai.png` 224×128 = disposition de l'Alligator (7 col. : attente, marche 1-4, coups 5-6), `taopaipai_<dir>_<col>` ; `s1.png` 64×128 = 2 img 32×32 / dir (armé, bras tendu) `s1_<dir>_<col>`, pivot centré.
- `Animation/…/Taopaipai/` : 12 clips copiés de l'Alligator + `taopaipai_ranged_*` (4, copiés du tir de C17 : `s1` 0 puis 1, 0,5 s) + `Taopaipai.overrideController`.
- Prefab `Taopaipai/Taopaipai` (copie de l'Alligator) : 60 PV, `Melee`, coup 7, vitesse 4, `EnemyKiBlast` (aligné à ≤ 5 cases, `rangedCooldown` 4 s), 4-8 zénis. ✅

### Ninja
- Corps à corps (sabre) + **shuriken** de temps en temps (comme Taopaipai) ; versions bleue et rouge.
- `Sprites/…/Ninja/Bleu/` : `Ninja.png` 224×128 (disposition de l'Alligator, `ninja_<dir>_<col>`), `s1.png` 64×128 (armé / lancer, `s1_<dir>_<col>`) ; réglages / découpage de Taopaipai.
- `Ninja/Rouge/` : bleus du masque / de la ceinture → rouges (`Ninja2.png`, `s1.png`, `ninja2_<dir>_<col>`).
- `p1.png` commun (racine `Ninja/`) : 16×8 = 2 étoiles 8×8 `p1_0` / `p1_1` qui alternent, pivot centré, fond (0,156,159) = couleur transparente du PNG.
- Clips : 16 par version (`ninja_*` / `ninja2_*`, copies de Taopaipai, tir = `s1` 0 → 1) + `Ninja` / `Ninja2.overrideController`.
- Projectile `Ninja/Shuriken` (commun, copie d'`EnemyKiBlast`) : `p1_0` / `p1_1` dans les 4 directions, non tournés, alternés tous les ¼ de case (`cellsPerFrame` / `loopCellsPerFrame` 0,25, `loopFrameCount` 2), 12 cases/s, 6 cases, 6 dégâts, sans impact, sans sillage au sol ni lueur (`ProjectileGroundTrail.showsTrail` décoché, `glowSprite` vide), sillage sur l'eau gardé ; `Ninja/Rouge/Shuriken2` = copie, 8 dégâts.
- Statuts : bleu ✅, rouge ⏳.
- `Ninja/ShadowWarrior/` (noir), `Shinobi/` (rouge), `NinjaBoss/` (bleu-violet) : variantes aux cheveux attachés, traînée du sabre dessinée sur la col. 6 ; planche `<Nom>.png` + `s1.png`, même disposition, découpage du Ninja rouge (`shadowwarrior_`, `shinobi_`, `ninjaboss_<dir>_<col>`) ; 16 clips + `<Nom>.overrideController` ; `<Nom>Shuriken` = copies de `Shuriken2` (même `p1`). ✅
- `NinjaBoss` = ennemi classique malgré son nom, sans composant `Boss` (choix util., 26/12/2026).

| Version | PV | Coup | Spécial | Vitesse | Zénis |
|---|---|---|---|---|---|
| `Ninja/Bleu/Ninja` | 50 | 6 | `Shuriken` 6 dégâts, aligné à ≤ 6 cases, toutes les 3 s au plus | 4,5 | 4-7 |
| `Ninja/Rouge/Ninja2` | 75 | 8 | `Shuriken2` 8 dégâts, toutes les 2,5 s | 4,5 | 6-10 |
| `Ninja/ShadowWarrior/ShadowWarrior` | 100 | 10 | `ShadowWarriorShuriken` 10 dégâts, toutes les 2,3 s | 4,5 | 7-11 |
| `Ninja/Shinobi/Shinobi` | 130 | 12 | `ShinobiShuriken` 12 dégâts, toutes les 2 s | 4,5 | 8-12 |
| `Ninja/NinjaBoss/NinjaBoss` | 170 | 15 | `NinjaBossShuriken` 15 dégâts, toutes les 1,8 s | 5 | 10-15 |

### Tigre
- Corps à corps sans rien de spécial ; blanc = jaune recoloré en gris (6 couleurs).
- Planches 224×128 = disposition de l'Alligator ; `Tiger/Jaune/` et `Tiger/Blanc/` (Sprites / Animation / Prefabs) : `Tiger.png` / `Tiger2.png`, `tiger_<dir>_<col>` / `tiger2_…`, découpage et 12 clips copiés de l'Alligator, `Tiger` / `Tiger2.overrideController`.
- Prefabs `Tiger` / `Tiger2` (copies de l'Alligator). ✅

| Version | PV | Coup | Spécial | Vitesse | Zénis |
|---|---|---|---|---|---|
| `Tiger` (jaune) | 40 | 6 | — | 4 | 3-6 |
| `Tiger2` (blanc) | 65 | 9 | — | 4,5 | 5-9 |

### Scorpion
- Corps à corps, **le coup empoisonne** (`MeleeBleed` réglé en poison, état `StatusEffects.Poison` : voir `docs/combat.md`) ; rouge / blanc = jaune recoloré (7 couleurs).
- Planches 224×128 = disposition de l'Alligator (col. 5-6 coup de queue) ; `Scorpion/Jaune|Rouge|Blanc/` (Sprites / Animation / Prefabs) : `Scorpion.png`, `Scorpion2.png`, `Scorpion3.png`, `scorpion_<dir>_<col>` / `scorpion2_…` / `scorpion3_…`, découpage et 12 clips copiés de l'Alligator, un Override par version.
- Prefabs : copies de l'Alligator + `MeleeBleed` (`effect` Poison, icône animée `Sprites/UI/poison_anim.png` 40×11, 4 img 10×11 `poison_anim_0…3`, découpage de `bleed_anim`) ; poison 5 s, un tic par seconde. ✅

| Version | PV | Coup | Spécial | Vitesse | Zénis |
|---|---|---|---|---|---|
| `Scorpion` (jaune) | 30 | 5 | poison 2 / tic | 3 | 3-5 |
| `Scorpion2` (rouge) | 50 | 7 | poison 3 / tic | 3,5 | 4-7 |
| `Scorpion3` (blanc) | 75 | 9 | poison 4 / tic | 3,5 | 6-10 |

### Serpent
- Même fonctionnement que le scorpion (morsure qui empoisonne 5 s, 1 tic / s) ; même serpent recoloré (5 couleurs).
- Planches 224×128 = disposition de l'Alligator (col. 5-6 morsure) ; `Snake/Vert|Violet|Bleu|Rouge/` (Sprites / Animation / Prefabs) : `Snake.png` … `Snake4.png`, `snake_<dir>_<col>` … `snake4_…`, découpage et 12 clips copiés de l'Alligator, un Override par version.
- Prefabs copiés du scorpion jaune (`MeleeBleed` poison, icône `poison_anim`). ✅

| Version | PV | Coup | Spécial | Vitesse | Zénis |
|---|---|---|---|---|---|
| `Snake` (vert) | 25 | 4 | poison 2 / tic | 3 | 2-4 |
| `Snake2` (violet) | 40 | 6 | poison 3 / tic | 3,5 | 3-6 |
| `Snake3` (bleu) | 60 | 8 | poison 4 / tic | 3,5 | 5-8 |
| `Snake4` (rouge) | 80 | 10 | poison 5 / tic | 4 | 6-10 |

### T-rex
- Corps à corps, **grand sprite** ; même T-rex recoloré (4 couleurs).
- Planches 448×256 = disposition du Destroyer (7 col. 64×64 : attente, marche 1-4, coups 5-6 ; ombre dessinée sous les pieds) ; `T_Rex/Marron|Bleu|Noir/` (Sprites / Animation / Prefabs) : `T_Rex.png` … `T_Rex3.png`, `t_rex_<dir>_<col>` / `t_rex2_…` / `t_rex3_…`, découpage du Destroyer (pivot (0.5,0.25)), 12 clips copiés du Destroyer, un Override par version.
- Prefabs copiés du Destroyer **sans `FlameThrower`** : 3 explosions grises, `beamAimPixels` (0,14), collision 1 case. ✅

| Version | PV | Coup | Spécial | Vitesse | Zénis |
|---|---|---|---|---|---|
| `T_Rex` (marron) | 80 | 10 | — | 3 | 5-9 |
| `T_Rex2` (bleu) | 110 | 13 | — | 3 | 7-11 |
| `T_Rex3` (noir) | 150 | 16 | — | 3,5 | 9-14 |

### TigerBandit
- Corps à corps + **lancer de bombe** ; versions orange, violet, rouge (orange recoloré, 4 couleurs) dans `TigerBandit/Orange|Violet|Rouge/` (Sprites / Animation / Prefabs) ; bombe `p1.png` commune à la racine `TigerBandit/`.
- Orange : `TigerBandit.png` 224×128 (disposition de l'Alligator, `tigerbandit_<dir>_<col>`), `s1.png` 128×128 = 4 img 32×32 / dir `s1_<dir>_<col>` (0 bombe en main, 1 armé, 2 bras levé, 3 lancer) ; violet `TigerBandit2.png` (`tigerbandit2_<dir>_<col>`), rouge `TigerBandit3.png` (`tigerbandit3_<dir>_<col>`), chacun avec son `s1.png`, réglages + découpage de l'orange.
- `p1.png` 64×16 = 4 bombes 16×16 `p1_0…3` (mèche qui crépite), pivot centré, fond (0,64,51) = couleur transparente du PNG.
- Clips : 12 par version (copies de l'Alligator) + `TigerBandit` / `TigerBandit2` / `TigerBandit3.overrideController`.
- **Lancer** `Scripts/Enemies/BombThrow.cs` (`EnemySpecialAttack`, `range` 4, `firingRange` 2-4 → se place aligné face à Goku puis revient au contact, `firstDelay` 2 s) : `s1` 0 → 3 (`frameDurations` 0,25 / 0,12 / 0,12 / 0,25 s), bombe lâchée au début de l'image 3 depuis la main (10 px devant, 6 px haut) vers la case de Goku (dernière case où elle peut se poser si eau / montagne / mur : `BlocksLanding`).
- **Bombe** `Scripts/Enemies/Bomb.cs` (objet indépendant, réglages dans la section « Bombe » de `BombThrow`) : vol en cloche 0,5 s / 20 px, puis 2 rebonds sur place (6 px 0,15 s, 3 px 0,1 s), mèche `p1_0…3` à 12 img/s pendant 1 s ; rang −1 du niveau en vol comme posée (derrière les persos) ✅.
- Ombre légère juste sous la bombe : `hawk_shadow_1` 18×6, `shadowAlpha` 0,6 × 50 %, `shadowOffsetPixels` −9 ; reste au sol pendant le vol, visible pendant la mèche.
- Explosion : une explosion grise (`EnemyExplosion`) au centre, rang 2 ; petit cratère `goku_ssj4_cratere` (72 img, 30 img/s) background/5, 8 px sous le centre, niveau 0 hors eau / montagne ; dégâts si Goku est sur la case ou l'une des 8 autour, à son niveau ; lanceur mort : la bombe explose quand même.
- Statuts : orange ✅, violet ✅, rouge ✅.

| Version | PV | Coup | Spécial | Vitesse | Zénis |
|---|---|---|---|---|---|
| `TigerBandit` (orange) | 60 | 7 | bombe 12 dégâts, `cooldown` 5 s | 4 | 4-8 |
| `TigerBandit2` (violet) | 90 | 9 | bombe 16 dégâts, toutes les 4 s | 4 | 6-10 |
| `TigerBandit3` (rouge) | 120 | 11 | bombe 20 dégâts, toutes les 3,5 s | 4,5 | 8-12 |

### Bomber / MadBomber / Grenadier
- Même fonctionnement que le TigerBandit (corps à corps + `BombThrow`) ; une version par couleur dans `Bomber/Vert|Blanc|Orange/` (Sprites / Animation / Prefabs) 🧪.
- Par version : planche 224×128 (`bomber_`, `madbomber_`, `grenadier_<dir>_<col>`) + `s1.png` 128×128 (`s1_<dir>_<col>`), réglages + découpage du TigerBandit orange ; 12 clips + `<Nom>.overrideController` ; silhouettes identiques, seules les couleurs changent.
- Bombe : image `TigerBandit/p1.png` partagée (ne pas la déplacer ni la supprimer sans les Bomber).

| Version | PV | Coup | Spécial | Vitesse | Zénis |
|---|---|---|---|---|---|
| `Bomber` (vert) | 60 | 7 | bombe 12 dégâts, toutes les 5 s | 4 | 4-8 |
| `MadBomber` (blanc) | 90 | 9 | bombe 16 dégâts, toutes les 4 s | 4 | 6-10 |
| `Grenadier` (orange) | 120 | 11 | bombe 20 dégâts, toutes les 3,5 s | 4,5 | 8-12 |

### Criminal / Hooligan / Rapscallion
- Corps à corps sans rien de spécial ; même silhouette recolorée (crête verte, noire, orange) 🧪.
- `Criminal/` (Sprites / Animation / Prefabs, les 3 au même niveau) : planches 224×128 = disposition de l'Alligator, ses réglages + découpage (`criminal_`, `hooligan_`, `rapscallion_<dir>_<col>`) ; 12 clips + `<Nom>.overrideController` par version ; prefabs copiés de l'Alligator.

| Version | PV | Coup | Spécial | Vitesse | Zénis |
|---|---|---|---|---|---|
| `Criminal` (vert) | 40 | 6 | — | 3,5 | 3-6 |
| `Hooligan` (noir) | 60 | 8 | — | 4 | 4-7 |
| `Rapscallion` (orange) | 85 | 10 | — | 4 | 6-10 |

### Skeleton / Bones / Lich
- Corps à corps (épée), sans effet spécial ; le bouclier est seulement dessiné, il ne bloque rien ; même silhouette recolorée. ✅
- `Skeleton/` (Sprites / Animation / Prefabs, même niveau) : planches 224×128 = disposition et réglages du Criminal, `skeleton_`, `bones_`, `lich_<dir>_<col>` ; 12 clips + `<Nom>.overrideController` par version ; prefabs copiés de `Criminal`.

| Version | PV | Coup | Spécial | Vitesse | Zénis |
|---|---|---|---|---|---|
| `Skeleton` (violet, casque turquoise) | 45 | 6 | — | 3,5 | 3-6 |
| `Bones` (blanc, casque rouge) | 65 | 8 | — | 3,5 | 4-7 |
| `Lich` (rouge, casque noir) | 90 | 11 | — | 4 | 6-10 |

### Cyborg / HyperCyborg
- Corps à corps, **le coup étourdit** (`MeleeStun`, voir `docs/combat.md`) ; HyperCyborg = même silhouette recolorée (orange). ✅
- `Cyborg/` (Sprites / Animation / Prefabs, les 2 au même niveau) : planches 224×128 = disposition de l'Alligator, ses réglages + découpage (`cyborg_`, `hypercyborg_<dir>_<col>`), éclairs dessinés sur la col. 6 ; 12 clips + `<Nom>.overrideController` par version ; prefabs copiés de l'Alligator + `MeleeStun`.
- Seul contre Goku : un coup toutes les ≈ 1,15 s, un sur deux étourdit (immunité de 1 s du composant `Stun`).

| Version | PV | Coup | Spécial | Vitesse | Zénis |
|---|---|---|---|---|---|
| `Cyborg` (vert / rouge) | 60 | 7 | étourdit 0,6 s | 3,5 | 4-8 |
| `HyperCyborg` (orange) | 90 | 10 | étourdit 0,8 s | 4 | 6-10 |

### Fighter
- Corps à corps sans rien de spécial ; 4 versions, même silhouette recolorée. ✅
- `Fighter/` (Sprites / Animation / Prefabs, les 4 au même niveau) : planches 224×128 = disposition de l'Alligator, ses réglages + découpage (`fighter_`, `fighter1_`, `fighter2_`, `fighter3_<dir>_<col>`) ; 12 clips + `<Nom>.overrideController` par version ; prefabs copiés de l'Alligator.

| Version | PV | Coup | Spécial | Vitesse | Zénis |
|---|---|---|---|---|---|
| `Fighter` (cheveux cyan, bleu) | 45 | 6 | — | 4 | 3-6 |
| `Fighter1` (cheveux verts, rouge) | 65 | 8 | — | 4 | 4-7 |
| `Fighter2` (cheveux gris, violet) | 90 | 10 | — | 4,5 | 6-10 |
| `Fighter3` (cheveux orange, vert) | 120 | 12 | — | 4,5 | 8-12 |

### MajinFighter / EliteinFighter / SuperjinFighter
- Corps à corps sans rien de spécial ; même silhouette recolorée. ✅
- `MajinFighter/` (Sprites / Animation / Prefabs, les 3 au même niveau) : planches 224×128 = disposition de l'Alligator, ses réglages + découpage (`majinfighter_`, `eliteinfighter_`, `superjinfighter_<dir>_<col>`) ; 12 clips + `<Nom>.overrideController` par version ; prefabs copiés de l'Alligator.

| Version | PV | Coup | Spécial | Vitesse | Zénis |
|---|---|---|---|---|---|
| `MajinFighter` (pantalon noir) | 60 | 8 | — | 4 | 4-7 |
| `EliteinFighter` (pantalon rouge) | 90 | 10 | — | 4,5 | 6-10 |
| `SuperjinFighter` (peau mauve, pantalon jaune) | 130 | 13 | — | 4,5 | 8-12 |

### Triceratops / TriceratopsKing
- Corps à corps sans rien de spécial.
- `Triceratops/Triceratops.png` 224×128 = disposition de l'Alligator (7 col. 32×32 : attente, marche 1-4, coup de tête 5-6 ; droite dessinée), réglages + découpage de l'Alligator (`triceratops_<dir>_<col>`, pivot centré) ; 12 clips + `Triceratops.overrideController` ; prefab `Triceratops/Triceratops` (copie de l'Alligator). ✅
- `TriceratopsKing/TriceratopsKing.png` 448×256 = disposition du T-rex (7 col. 64×64, ombre dessinée sous les pieds), réglages + découpage du T-rex marron (`triceratopsking_<dir>_<col>`, pivot (0.5,0.25)) ; 12 clips + `TriceratopsKing.overrideController` ; prefab `TriceratopsKing/TriceratopsKing` (copie du T-rex marron) : 3 explosions grises, `beamAimPixels` (0,14), collision 1 case. ✅

| Version | PV | Coup | Spécial | Vitesse | Zénis |
|---|---|---|---|---|---|
| `Triceratops` | 50 | 7 | — | 3 | 3-6 |
| `TriceratopsKing` (grand sprite) | 100 | 10 | — | 3 | 6-10 |

### Thug / Brute / Bruiser
- Corps à corps (clé), sans effet spécial, **grand sprite** 64×64, collision 1 case. ✅
- `Thug/Thug.png` 448×256 = 7 col. 64×64 (attente, marche 1-4, coup 5-6 ; ombre dessinée), réglages du TriceratopsKing, `thug_<dir>_<col>`, pivot (0.5,0.25), fond (198,176,23).
- Piège : rangées = **bas, haut, gauche, droite** ; droite = miroir de gauche ajouté à la planche de l'util. (texte du débardeur à l'envers), originale à 3 rangées dans `.claude/sauvegardes/2026-12-26_thug_droite/`.
- 12 clips + `Thug.overrideController` ; prefab `Thug/Thug` (copie du TriceratopsKing) : 3 explosions grises, `beamAimPixels` (0,14), détection 6 / abandon 10.
- `Brute` et `Bruiser` : `Thug.png` recoloré d'après 2 bases de face de l'util. (`.claude/sauvegardes/2026-12-26_thug_variantes/`), même découpage, `brute_` / `bruiser_<dir>_<col>`, 12 clips + Override chacun, prefabs copiés de `Thug`, dans le même dossier `Thug/`. ✅
- Piège pour recolorer `Thug.png` : les colonnes 2 et 4 ont les mêmes couleurs décalées de 7 au plus (chercher la plus proche) ; la boucle de ceinture partage l'orange des cheveux (248,176,40) → laissée orange.

| Version | PV | Coup | Spécial | Vitesse | Zénis |
|---|---|---|---|---|---|
| `Thug` (grand sprite) | 100 | 11 | — | 3 | 6-10 |
| `Brute` (débardeur rouge, clé dorée) | 140 | 14 | — | 3 | 8-12 |
| `Bruiser` (débardeur noir, cheveux bleus) | 180 | 17 | — | 3,5 | 10-15 |

### Vampire / Nosferatu / Vlad
- Corps à corps (morsure) : **fait saigner** comme le Kuma Mercenary (`MeleeBleed`, 3 s, 6 tics) et **rend des PV au vampire** (`MeleeLifeSteal`, voir `docs/combat.md`) ; même silhouette recolorée. ✅
- `Vampire/` (Sprites / Animation / Prefabs, même niveau) : planches 224×128 = disposition et réglages du Kuma Mercenary, `vampire_`, `nosferatu_`, `vlad_<dir>_<col>` ; 12 clips + `<Nom>.overrideController` par version ; prefabs copiés de `KumaMercenary` + `MeleeLifeSteal`.

| Version | PV | Coup | Spécial | Vitesse | Zénis |
|---|---|---|---|---|---|
| `Vampire` (peau bleue, cape noire) | 55 | 6 | saignement 2 / tic, +4 PV par morsure | 3,5 | 4-7 |
| `Nosferatu` (blanc) | 80 | 8 | saignement 3 / tic, +6 PV | 4 | 6-10 |
| `Vlad` (rouge) | 115 | 11 | saignement 4 / tic, +9 PV | 4 | 8-12 |

### Worm / SandWorm
- Ver fait de boules, 2 par case : tête + 4 corps + bout = 6 boules = 3 cases. La tête est un ennemi normal au corps à corps ; les boules suivent son chemin, virages compris (`WormBody`). ✅
- Coup : pas d'image, la tête bondit de 6 px (même dessin, pivot décalé : `tete_<dir>_1`).
- **Case de la tête** (tête + 1re boule) touchée : dégâts normaux. **Autre case** : 0 dégât, le ver se coupe devant elle et l'arrière devient un nouveau ver (6 → 2 + 4 ou 4 + 2, au plus 3 vers de 2 boules, qui ne se coupent plus).
- Après une coupure : les deux vers intouchables 0,5 s (`splitProtection`). Tête et corps touchés en même temps : seule la tête compte.
- PV restants et zénis partagés selon la longueur (3 `ZeniDrop` sur le prefab, un seul actif : `zeniByLength`) ; 100 XP par ver tué (équilibrage plus tard).
- Le corps bloque Goku et les autres ennemis, pas le ver lui-même ; il ne garde aucun état (saignement, étourdissement).
- Mort : les boules explosent une par une de la tête au bout (`WormSegment`, `explosionInterval`).
- `Worm/` : planches `tete`, `corps`, `bout` ; 12 clips `worm_…` + `Worm.overrideController` ; prefab copié de l'Alligator + `WormBody`.
- `Worm/SandWorm/` : ver des sables, mêmes planches recolorées par script (les 4 gris du corps → ocre), mêmes noms de sprites ; clips `sandworm_…`, prefab copié du Worm. ✅

| Version | PV | Coup | Spécial | Vitesse | Zénis |
|---|---|---|---|---|---|
| `Worm` (blanc) | 60 | 6 | se coupe | 3 | 6-9 (ver entier) |
| `SandWorm` (ocre) | 90 | 9 | se coupe | 3,5 | 9-15 (ver entier) |

### Zombie / Ghoul / LivingDead
- Corps à corps (coup de griffes) qui **empoisonne** comme le scorpion (`MeleeBleed` en poison, 5 s, 1 tic / s) ; même silhouette recolorée. ✅
- `Zombie/` (Sprites / Animation / Prefabs, même niveau) : planches 224×128 = disposition de l'Alligator, `zombie_`, `ghoul_`, `livingdead_<dir>_<col>` ; 12 clips + `<Nom>.overrideController` par version ; prefabs copiés du scorpion jaune.

| Version | PV | Coup | Spécial | Vitesse | Zénis |
|---|---|---|---|---|---|
| `Zombie` (vert, cheveux violets) | 60 | 6 | poison 2 / tic | 2,5 | 4-7 |
| `Ghoul` (gris, haut rouge) | 85 | 8 | poison 3 / tic | 2,5 | 6-10 |
| `LivingDead` (bleu, cheveux gris) | 120 | 11 | poison 4 / tic | 3 | 8-12 |

### Loups
- Corps à corps sans rien de spécial ; même loup recoloré (5 couleurs) : brun, blanc, gris foncé.
- Planches 224×128 = disposition de l'Alligator (col. 5-6 coup de gueule ; droite dessinée), tout dans `Wolf/` (noms différents, même niveau) : `Wolf.png`, `Wolf2.png`, `Wolf3.png` (`wolf_<dir>_<col>`, `wolf2_…`, `wolf3_…`, découpage de l'Alligator, pivot centré), 12 clips par version + `Wolf…Wolf3.overrideController`.
- Prefabs `Wolf/Wolf`, `Wolf2`, `Wolf3` (copies de l'Alligator). ✅

| Version | PV | Coup | Spécial | Vitesse | Zénis |
|---|---|---|---|---|---|
| `Wolf` (brun) | 30 | 5 | — | 4 | 2-5 |
| `Wolf2` (blanc) | 50 | 7 | — | 4,5 | 4-7 |
| `Wolf3` (gris foncé) | 75 | 9 | — | 5 | 6-10 |

### Warthog
- **Sans coup**, seule attaque = charge vers Goku (`ChargeDash`, comme Cell semi-parfait : voir la section Cell semi-parfait de ce fichier).
- `Warthog/` : `Warthog.png` 160×128 = **5 col.** 32×32 (0 attente, 1-4 marche ; droite dessinée), `warthog_<dir>_<col>` ; `s1.png` 128×128 = 4 img / dir `s1_<dir>_<col>` (0-1 charge, 1 ruée, 2-3 arrivée) ; pivot centré, réglages de l'Alligator.
- `Animation/…/Warthog/` : 12 clips copiés de l'Alligator (coups → image d'attente, jamais joués) + `Warthog.overrideController`.
- Prefab `Warthog/Warthog` (copie de l'Alligator + `ChargeDash` copié de `CellSemi`) : `Ranged` (`preferredRange` 3-5) + `noMelee`, 40 PV, vitesse 3,5, 3-6 zénis.
- Charge : 10 dégâts, `cooldown` 4 s, ruée 14 cases/s, portée 2-8, `firingRange` 3-6, annonce 0,5 s, « ! » à (0,22), chevrons, images rémanentes, trace `CellSemiTrail`, 1 relance, une seule ligne. ✅

### Henchman
- **À distance**, tir = roquette à tête chercheuse, pas de coup ; 3 versions (bandana rouge → bleu / vert-kaki, 5 couleurs), tout dans `Henchman/` (même niveau).
- `Henchman.png` 288×128 = disposition de Dr Gero (9 col. 32×32 : 0 attente, 1-4 marche, **5-8 tir au bazooka**), `henchman_<dir>_<col>` ; `Henchman2.png` / `Henchman3.png` (`henchman2_…` / `henchman3_…`, découpage de l'original) ; pivot centré, réglages de l'Alligator.
- `p1.png` 16×16 = roquette **dessinée vers la gauche** `p1_0`, fond (0,156,159), commune aux 3 versions.
- Clips : attente / marche copiés de l'Alligator (coups → image d'attente, jamais joués) + `henchman_ranged_*` (col. 5-8, 8 img/s = 0,5 s), 16 par version + `Henchman` / `Henchman2` / `Henchman3.overrideController`.
- Prefab `Henchman/Henchman` (copie de l'Alligator) : `Ranged` (`preferredRange` 3-5) + `noMelee`, tir aligné à ≤ 6 cases, roquette lâchée au début de la 3e image (`rangedHitTime` 0,5 = moitié du clip), vitesse 3.
- Roquette `Henchman/Rocket` (copie de `FreezerHomingBeam`) : `rotateWithDirection` + `rotationOffsetDegrees` 180, 12 cases, tête chercheuse (virage toutes les 2 cases), impact = `EnemyExplosion` ; **`Projectile.homesOnPlayer`** = tir de base d'un ennemi (`EnemyController.RangedAttack`) qui suit Goku ; `Rocket2` / `Rocket3` = copies (même `p1`, même fumée).
- Traînée `Scripts/Enemies/RocketTrail.cs` (sur la roquette) : une bouffée tous les `spacingPixels` 4 px, `tailPixels` 7 px derrière le centre, ±1 px au hasard ; images `Sprites/Effects/rocket_smoke.png` (Claude, 40×8 = 5 img 8×8 `rocket_smoke_0…4` : étincelle jaune-orange, bouffée orange, fumée grise qui grossit, effacée par grains) à 12 img/s (≈ 0,4 s), `OneShotEffect` qui reste sur place, ordre de la roquette − 1. ✅

| Version | PV | Coup | Spécial | Vitesse | Zénis |
|---|---|---|---|---|---|
| `Henchman` (rouge) | 40 | — | `Rocket` 10 dégâts, 4 cases/s, 3 virages, tir toutes les 3 s au plus | 3 | 3-6 |
| `Henchman2` (bleu) | 60 | — | `Rocket2` 13 dégâts, 4,5 cases/s, 3 virages, toutes les 2,5 s | 3 | 4-7 |
| `Henchman3` (vert) | 85 | — | `Rocket3` 16 dégâts, 5 cases/s, 4 virages, toutes les 2 s | 3 | 6-10 |

### Mercenary / Marauder / Hessian
- **À distance**, même fonctionnement que le Henchman (roquette à tête chercheuse, `Ranged` 3-5 + `noMelee`, vitesse 3) ; même silhouette recolorée (crête rose, orange, verte). ✅
- `Mercenary/` (Sprites / Animation / Prefabs, même niveau) : planches 288×128 = disposition et réglages du Henchman (5-8 tir au bazooka), `mercenary_`, `marauder_`, `hessian_<dir>_<col>`, fond (52,188,136) = couleur transparente du PNG.
- Clips : 16 par version, copies du Henchman (même rythme) + `<Nom>.overrideController`.
- Différence : flamme dès la 2e image de tir (col. 6) → `rangedHitTime` 0,25 (Henchman : 0,5).
- Roquettes `<Nom>Rocket` (copies de `Rocket`, `Rocket2`, `Rocket3`, même `p1` du Henchman et même fumée), sorties du canon : `downOffsetPixels` (7,0), `upOffsetPixels` (-8,0), `left` / `rightOffsetPixels` (0,4).

| Version | PV | Coup | Spécial | Vitesse | Zénis |
|---|---|---|---|---|---|
| `Mercenary` (rose) | 40 | — | `MercenaryRocket` 10 dégâts, 4 cases/s, 3 virages, toutes les 3 s | 3 | 3-6 |
| `Marauder` (orange) | 60 | — | `MarauderRocket` 13 dégâts, 4,5 cases/s, 3 virages, toutes les 2,5 s | 3 | 4-7 |
| `Hessian` (vert) | 85 | — | `HessianRocket` 16 dégâts, 5 cases/s, 4 virages, toutes les 2 s | 3 | 6-10 |

### Soldats de Freezer (4)
- 2 uniquement **à distance**, 2 uniquement au **corps à corps** ; sans nouveau script. ✅
- `FriezaSoldier/` (Sprites / Animation / Prefabs, même niveau) : tireurs 256×128 = disposition du `MajinShieldSoldier` (0 attente, 1-4 marche, 5-7 tir) ; corps à corps 224×128 = disposition du Fighter (5-6 coup) ; `<nom en minuscules>_<dir>_<col>`, transparentes ; droite = gauche en miroir.
- Tirées de la planche de l'util. (6 soldats) ; découpe, 2 soldats aux cheveux blancs et images de chute (non utilisées, choix util.) dans `docs/local/soldats_freezer/`.
- Tireurs : prefab copié du `MajinShieldSoldier` sans `ShieldForm` (`noMelee`, Goku au contact : tir puis recul), `<Nom>KiBlast` = copie d'`EnemyKiBlast` ; corps à corps : prefab copié du Fighter ; mort = 1 explosion grise.

| Version | PV | Coup | Tir | Vitesse | Zénis |
|---|---|---|---|---|---|
| `FriezaScout` (éclaireur, bleu) | 35 | 5 | — | 5 | 2-5 |
| `FriezaSoldier` (casque) | 40 | — | 6, pause 2 s, ≤ 6 cases | 3,5 | 3-6 |
| `HeavyFriezaSoldier` (lourd, orange) | 70 | 8 | — | 3 | 4-7 |
| `FriezaEliteSoldier` (élite, vert) | 90 | — | 9, pause 1,5 s, ≤ 6 cases | 4 | 7-11 |

### Metal Hulk (3 versions)
- Corps à corps, **les coups font saigner** (`MeleeBleed`, 6 tics en 3 s), **grand sprite** 64×64, collision 1 case ; sans nouveau script. ✅
- `MetalHulk/` (Sprites / Animation / Prefabs, même niveau) : planches 448×256 = 7 col. 64×64 (0 attente, 1-4 marche, 5-6 coup), rangées haut / bas / gauche / droite, `metalhulk_`, `metalhulk2_`, `metalhulk3_<dir>_<col>`, pivot (0.5,0.25), transparentes.
- Tirées de la planche `MetalHulk.png` de l'util. (3 versions) : ombre 24×10 ajoutée sous les pieds (lignes 54-63), gris de la traînée du coup remis en blanc (713 px sur la 2e version, 29 sur la 3e).
- 12 clips + Override par version ; prefabs copiés du Thug + `MeleeBleed` du Samurai : 3 explosions grises, `beamAimPixels` (0,14), détection 6 / abandon 10.

| Version | PV | Coup | Spécial | Vitesse | Zénis |
|---|---|---|---|---|---|
| `MetalHulk` (gris) | 100 | 10 | saignement 3 / tic | 3 | 6-10 |
| `MetalHulk2` (bleu) | 140 | 13 | saignement 4 / tic | 3 | 9-14 |
| `MetalHulk3` (rouge / or) | 190 | 16 | saignement 5 / tic | 3,5 | 13-19 |

### Bio Mech / Super / Ultra
- **Corps à corps** + **pince à chaîne qui tire Goku au contact** ; sprites extraits de la ROM de Buu's Fury (voir `docs/local/hors_projet.md`). ✅
- `BioMech/` (Sprites / Animation / Prefabs, même niveau) : planches 576×256 = 9 col. 64×64 (0 attente, 1-4 marche, 5-6 coup, **7-8 pince** : bras levé, bras tendu), `biomech_`, `superbiomech_`, `ultrabiomech_<dir>_<col>`, pivot (0.5,0.25), transparentes ; ombre 24×10 de l'util. dessinée sous les pieds (lignes 54-63).
- `p1.png` 160×128 commun = `p1_<dir>_<col>` 32×32, pivot centré : 0 ouverte, 1 fermée (non utilisée), 2 moitié haute, 3 moitié basse, 4 maillon.
- Prefabs copiés du Destroyer sans `FlameThrower` ; vitesse 3, détection 6 / abandon 10, 3 explosions grises, `beamAimPixels` (0,14).
- **Pince** `Scripts/Enemies/ClawPull.cs` (`EnemySpecialAttack`, `firstDelay` 0,3 s) : Goku aligné, même niveau, à 2 cases ou plus, ligne dégagée ; bras levé 0,2 s, lancer 16 cases/s, chaîne de maillons tous les 8 px, `handPixels` par direction.
- Touché : dégâts, moitié haute derrière Goku et basse devant, figé (`Stun` sans étincelles), tiré à 12 cases/s jusqu'à la case devant (`PlayerController.StartPull` ; mur ou case occupée = arrêt avant ; portes non prises), figé encore 0,3 s ; le coup part sans pause (`ChainsIntoMelee`) et touche à coup sûr.
- Raté : va au bout de sa portée (murs, objets, ennemis) et revient à 20 cases/s. Goku en pierre, bonbon, ou protégé par l'immunité de `Stun` : dégâts seulement.
- Coupée (mort, ballon) : pince effacée, Goku finit son pas et est libre (`StopPull`, `Stun.EndEarly`) ; Animator rallumé seulement à la fin du ballon.

| Version | PV | Coup | Pince | Vitesse | Zénis |
|---|---|---|---|---|---|
| `BioMech` (beige) | 80 | 9 | 4 dégâts, 4 cases, toutes les 6 s | 3 | 5-9 |
| `SuperBioMech` (gris / bleu) | 120 | 12 | 6 dégâts, 5 cases, toutes les 5 s | 3 | 8-13 |
| `UltraBioMech` (orange) | 160 | 15 | 8 dégâts, 6 cases, toutes les 4 s | 3 | 12-18 |

### Tank / Tank1 / Tank2
- **À distance**, même fonctionnement que le Mercenary (`Ranged` 3-5 + `noMelee`, obus à tête chercheuse, fumée) ; grand sprite, collision 1 case ; à sa mort il **lâche 4 ennemis**. ✅
- `Tank/` (Sprites / Animation / Prefabs, même niveau) : planches 448×256 = découpage du Destroyer (7 col. 64×64 : 0 attente, 1-4 marche, **5-6 tir** : éclair puis débris), `tank_`, `tank1_`, `tank2_<dir>_<col>`, pivot (0.5,0.25), fond (0,255,0) ; `p1.png` 16×16 = obus dessiné vers la gauche, `p1_0`, commun.
- Clips : 16 par version, copies du Mercenary ; tir = 2 images à 4 img/s, obus lâché à la 2e (`rangedHitTime` 0,5) ; `<Nom>.overrideController`.
- Prefabs copiés de Mercenary / Marauder / Hessian : `beamAimPixels` (0,14), promenade 1,5, mort = 3 explosions grises (réglages du Destroyer).
- Obus `<Nom>Shell` (copies de leurs roquettes : même vitesse, mêmes virages) : `upOffsetPixels` (3,20), `downOffsetPixels` (-3,0), `left` / `rightOffsetPixels` (∓8,14).
- Piège : `Projectile.*OffsetPixels` déplace le vrai obus → sur le côté du tir, rester sous 16 px (sinon il vole dans la case voisine) ; à gauche / droite il sort donc 8 px sous le canon.
- `Scripts/Enemies/SpawnOnDeath.cs` (réutilisable) : `enemyPrefabs` (un ennemi par ligne), `spawnDistance` 1-2 pas (`SpawnCells`), saut en cloche `hopDuration` 0,4 s / `hopHeightPixels` 14 depuis `startPixels` (0,14), immobiles et invulnérables pendant le saut ; le saut tourne sur la `Health` du nouveau venu.

| Version | PV | Coup | Spécial | Vitesse | Zénis | Lâche |
|---|---|---|---|---|---|---|
| `Tank` (gris) | 100 | — | `TankShell` 14 dégâts, 4 cases/s, 3 virages, toutes les 3 s | 2 | 8-12 | Mercenary, Bomber, 2 Criminal |
| `Tank1` (vert) | 150 | — | `Tank1Shell` 18 dégâts, 4,5 cases/s, 3 virages, toutes les 2,5 s | 2 | 12-16 | Marauder, MadBomber, 2 Hooligan |
| `Tank2` (orange) | 200 | — | `Tank2Shell` 22 dégâts, 5 cases/s, 4 virages, toutes les 2 s | 2 | 16-22 | Hessian, Grenadier, 2 Rapscallion |

### CursedOne / Mummy / Pharaoh
- **À distance**, lance une bandelette tout droit qui **étourdit** Goku ; aucun coup ; au contact : tir à bout portant s'il est prêt, sinon recul (`strikesBeforeRetreat` + `noMelee`). ✅
- `CursedOne/` (Sprites / Animation / Prefabs, même niveau) : planches 224×128 = 7 col. 32×32 (0 attente, 1-4 marche, 5 prépare, 6 lance), `cursedone_`, `mummy_`, `pharaoh_<dir>_<col>` ; mêmes silhouettes, réglages du Gunman.
- Piège : rangées de `CursedOne.png` = **bas, gauche, droite, haut** (`Mummy`, `Pharaoh` : haut, bas, gauche, droite) → découpage propre, ne pas copier l'un sur l'autre.
- `p1.png` commun : 48×8 = 3 images 16×8 `p1_0…2` (bandelette, dessinée vers la gauche), en boucle, une image tous les 0,5 case.
- Clips : 16 par version (copies du Gunman, lancer = col. 5-6, 0,25 s par image) + `<Nom>.overrideController` ; bandelette lâchée au début de la col. 6 (`rangedHitTime` 0,5).
- Prefabs (copies du Gunman) : `Ranged` 3-5, aligné à ≤ 6 cases. Bandelettes `<Nom>Bandage` (copies de `Bullet`) : `stunDuration`, `stunSparks` décoché, sorties de la main (`up` (7,0), `down` (-4,0), `left` / `rightOffsetPixels` (0,2)).

| Version | PV | Coup | Spécial | Vitesse | Zénis |
|---|---|---|---|---|---|
| `CursedOne` (gris) | 45 | — | bandelette 5 dégâts, 7 cases/s, étourdit 0,8 s, toutes les 3 s | 3 | 3-6 |
| `Mummy` (beige / bleu) | 65 | — | 8 dégâts, 8 cases/s, étourdit 1 s, toutes les 2,7 s | 3 | 4-7 |
| `Pharaoh` (brun) | 90 | — | 11 dégâts, 9 cases/s, étourdit 1,2 s, toutes les 2,5 s | 3 | 6-10 |

### Gunman / Assassin / Sniper
- **À distance** (pistolet) ; Goku au contact : il frappe, puis recule pendant sa pause et tire (`strikesBeforeRetreat`) ; même silhouette recolorée (marron, bleu, gris). ✅
- `Gunman/Marron|Bleu|Gris/` (Sprites / Animation / Prefabs) : planche 224×128 = disposition de l'Alligator (`gunman_`, `assassin_`, `sniper_<dir>_<col>`) + `s1.png` 96×128 = 3 img 32×32 / dir `s1_<dir>_<col>` (0 visée, 1 tir, 2 fin) ; réglages de l'Alligator, pivot centré.
- `p1.png` commun (racine `Gunman/`) : 48×8 = balle `p1_0…2` 16×8 **dessinée vers la gauche**, traînée qui s'allonge, pivot centré.
- Clips : 16 par version (copies du Ninja, tir = `s1` 0 → 2, 0,2 s par image) + `<Nom>.overrideController`.
- Prefabs (copies du Ninja) : `Ranged`, balle lâchée au début de l'image 1 (`rangedHitTime` 0,34).
- Balles `Gunman/Bullet`, `Bullet2`, `Bullet3` (copies de `Shuriken`) : 12 cases/s, tout droit, `rotateWithDirection` + `rotationOffsetDegrees` 180, une image tous les 0,5 case, à hauteur du pistolet (`left` / `rightOffsetPixels` (0,2), `downOffsetPixels` (1,0)), sans impact ni trace au sol.

| Version | PV | Coup | Spécial | Vitesse | Zénis |
|---|---|---|---|---|---|
| `Gunman` (marron) | 40 | 5 | `Bullet` 7 dégâts, aligné à ≤ 6 cases, pause 2,5 s, `preferredRange` 3-5 | 3,5 | 3-6 |
| `Assassin` (bleu) | 60 | 7 | `Bullet2` 10 dégâts, à ≤ 6 cases, pause 2 s, `preferredRange` 3-5 | 4 | 4-7 |
| `Sniper` (gris) | 85 | 9 | `Bullet3` 14 dégâts, à ≤ 8 cases, pause 2 s, `preferredRange` 4-6, détection 8 / abandon 12 | 3,5 | 6-10 |

### MajinShieldSoldier / EliteShieldSoldier / SuperShieldSoldier
- **À distance** : laser au doigt, aucun coup au corps à corps (pas d'images) ; Goku au contact : tir à bout portant s'il est prêt, sinon recul. Les 3 versions ✅.
- **Forme bouclier** (`ShieldForm`) : à ≤ 50 % des PV (`healthThreshold`), passe sur la planche `s1` et ne reçoit plus que la moitié des dégâts (`damageTaken` 0,5 → `Health.DamageTakenMultiplier`), jusqu'à sa mort ; immédiat, un tir en cours continue ; un très gros coup peut le tuer avant (pas de plancher).
- `MajinShieldSoldier/Violet|Bleu|Orange/` (Sprites / Animation / Prefabs) : `<Nom>.png` et `s1.png` 256×128, même silhouette recolorée, 8 col. 32×32 (0 attente, 1-4 marche, 5-7 tir), rangées haut, bas, gauche, droite ; `majinshieldsoldier_`, `eliteshieldsoldier_`, `supershieldsoldier_` / `s1_<dir>_<col>` ; réglages de l'Alligator, pivot centré.
- 12 clips par forme (copies du Gunman, tir 0,2 s par image) + `<Nom>` / `<Nom>Shield.overrideController` ; états de coup, jamais joués, remplis avec le tir.
- Prefab copié du Gunman ; laser lâché au début de la 2e image de tir (`rangedHitTime` 0,34).
- Laser `<Nom>Tir` (copie de `TourelleTir`, rouge, `Tourelle/p1.png` partagé) : part du bout du doigt par `left` (-4,-1), `right` (4,-1), `upOffsetPixels` (-5,2) ; de face, doigt invisible → de la main, `downOffsetPixels` (3,4).

| Version | PV | Coup | Spécial | Vitesse | Zénis |
|---|---|---|---|---|---|
| `MajinShieldSoldier` (violet) | 80 (≈ 120 avec le bouclier) | — | laser 10 dégâts, aligné à ≤ 6 cases, pause 2 s, `preferredRange` 3-5 | 3,5 | 6-10 |
| `EliteShieldSoldier` (bouclier bleu) | 110 (≈ 165) | — | laser 13 dégâts, pause 1,8 s | 3,5 | 8-12 |
| `SuperShieldSoldier` (orange) | 150 (≈ 225) | — | laser 16 dégâts, pause 1,5 s | 4 | 10-15 |

### Mechanoid / GrandMechanoid / PowerMechanoid
- Corps à corps ; à ≤ 50 % des PV, se referme en **boule** (`ShieldForm`, voir MajinShieldSoldier) : moitié des dégâts et vitesse × 1,286 jusqu'à sa mort. Les 3 versions ✅.
- Transformation (`ShieldForm.transformUp / Down / Left / Right`, 3 images, 6 img/s = 0,5 s, vide = changement immédiat) : immobile, attaque en cours coupée, touchable mais déjà protégé ; attend la fin d'un ballon ou d'un étourdissement.
- Changer de controller remet le sprite du prefab → `ShieldForm` repose la dernière image juste après (sinon l'ancienne forme se voit une image).
- `Mechanoid/Gris|Rouge|Orange/` (Sprites / Animation / Prefabs) : même silhouette recolorée ; `<Nom>.png` 224×128 = disposition de l'Alligator (`mechanoid_`, `grandmechanoid_`, `powermechanoid_<dir>_<col>`) ; `s1.png` 320×128, 10 col. 32×32 : 0-2 transformation, 3 attente, 4-7 roulement, 8-9 coup (`s1_<dir>_<col>`) ; réglages de l'Alligator, pivot centré.
- 12 clips par forme (copies de l'Alligator ; roulement 8 img/s, 2 × plus rapide) + `<Nom>` / `<Nom>Ball.overrideController` ; prefab copié de l'Alligator.

| Version | PV | Coup | Spécial | Vitesse | Zénis |
|---|---|---|---|---|---|
| `Mechanoid` (gris) | 100 (≈ 150 avec la boule) | 10 (les 2 formes) | boule à 50 % des PV | 3,5, boule 4,5 | 6-10 |
| `GrandMechanoid` (rouge) | 135 (≈ 200) | 12 | idem | 3,5, boule 4,5 | 8-12 |
| `PowerMechanoid` (orange) | 180 (≈ 270) | 15 | idem | 4, boule 5,1 | 10-15 |

### LaserTurret / Atomizer
- Tourelles fixes à poser dans une scène : même script (`Turret`), mêmes tirs et même portée de tir que celles de Dr Gero (voir « C19 / Dr Gero ») + **repli** ✅.
- Repli (`Turret.retractsWhenFar`, décoché pour les tourelles de Gero) : repliée sur `apparition_0` au départ ; Goku à ≤ 6 cases (`watchRange`, 10 pour celles de Gero) → apparition puis tirs ; Goku hors zone, en vol ou K.O. pendant `retractDelay` 1 s → apparition à l'envers.
- Invulnérable repliée et pendant les deux animations.
- `LaserTurret/Bleu|Orange/` (Sprites / Prefabs) : planche 96×128, **rangées haut, bas, gauche, droite** (autre ordre que `tourelle.png`), col. 0 attente, 1-2 tir, `laserturret_` / `atomizer_<dir>_<col>` ; `apparition.png` 96×32 `apparition_0…2` ; réglages de la tourelle de Gero.
- Prefabs copiés de `Tourelle` + `ZeniDrop` ; lasers `LaserTurretTir` / `AtomizerTir` copiés de `TourelleTir` : laser rouge `Tourelle/p1.png` partagé (choix util. ; ne pas le déplacer ni le supprimer sans eux).

| Version | PV | Coup | Spécial | Vitesse | Zénis |
|---|---|---|---|---|---|
| `LaserTurret` (bleue) | 40 | — | laser 8 dégâts, aligné à ≤ 6 cases, pause 2 s | fixe | 3-6 |
| `Atomizer` (orange) | 70 | — | laser 12 dégâts, à ≤ 6 cases, pause 1,5 s | fixe | 5-9 |

### Phantom / Ghost / Poltergeist
- Corps à corps ; **caché** tant que Goku n'est pas repéré : il se promène comme les autres, seuls ses yeux se voient (`apparition_0`). ✅
- `Scripts/Enemies/PhantomVeil.cs` (à côté de l'`EnemyController`, inchangé) : repérage (≤ 6 cases) → arrêt + apparition (7 images, 10 img/s = 0,7 s) → poursuite ; poursuite finie (> `giveUpRange` 8 cases, vol, K.O.) → arrêt + images à l'envers → promenade cachée vers son point de départ.
- **Invulnérable** sauf entièrement apparu ; caché, il occupe toujours sa case ; en ballon, l'apparition attend.
- `Phantom/<Nom>/` (Sprites / Animation / Prefabs) : `<Nom>.png` 160×128 = 5 col. 32×32 (**0-2 mouvement, 3-4 coup**), `phantom_`, `ghost_`, `poltergeist_<dir>_<col>` ; `apparition.png` 224×32 `apparition_0…6`, sans direction ; réglages de l'Alligator, pivot centré.
- Piège : rangées de `Phantom.png` = **bas, gauche, droite, haut** (`Ghost`, `Poltergeist` : haut, bas, gauche, droite).
- 12 clips par version (copies de l'Alligator) + `<Nom>.overrideController` ; attente = marche = images 0-1-2-1 (il flotte aussi à l'arrêt) ; prefabs copiés de l'Alligator + `PhantomVeil`.

| Version | PV | Coup | Spécial | Vitesse | Zénis |
|---|---|---|---|---|---|
| `Phantom` (rose) | 50 | 6 | caché, apparaît à 6 cases | 3,5 | 4-7 |
| `Ghost` (blanc) | 75 | 9 | idem | 4 | 5-9 |
| `Poltergeist` (bleu) | 105 | 11 | idem | 4 | 7-11 |

### Ennemis du ventre de Buu
- Planches `Sprites/Enemies/Common/Blister|BloodCell|Enzime/`, **une seule rangée, mêmes images dans toutes les directions**, pivot centré : `Blister.png` 96×32 (`blister_0…2` : 0-1 attente, 2 crachat), `BloodCell.png` 128×32 (`bloodcell_0…3`), `Enzime.png` 128×32 (`enzime_0…3`).
- **BloodCell** / **Enzime** : copies de `CellJr` sans `GroundEmergence`, poursuivent dès l'apparition (`alwaysChases`) ; `Animation/Enemies/Common/BloodCell|Enzime/` : `<nom>_move` (4 img en boucle, 6 / 8 img/s) sur toutes les attentes / marches + `<nom>_attack` (4 img 8 img/s = 0,5 s) sur tous les coups, dans `<Nom>.overrideController`.
- **Blister** (`Scripts/Enemies/Blister.cs`, prefab copié de `Tourelle`, sans Animator) : fixe, toujours touchable, ne frappe pas, explosion grise ; pulse `blister_0` ↔ `1` (3 img/s, départ décalé).
- Blister : Goku à ≤ `activationRange` 10 cases → après `firstDelay` 1,5 s puis toutes les `spitInterval` 4 s, crache une Enzime (`blister_2` 0,3 s) qui saute en cloche (`hopDuration` 0,4 s, `hopHeightPixels` 14, depuis `mouthPixels` (±8,2)) sur une case libre à 1-2 pas (`SpawnCells`), invulnérable et en pause pendant le saut.
- Blister : `maxEnzimes` 3 en vie par Blister ; à sa mort, ses Enzimes restent (saut en cours : posée aussitôt).
- `BellyExit` compte aussi les Blisters et les tourelles (scène `InsideBuu`, voir la section Majin Buu de ce fichier). ⏳

| Ennemi | PV | Coup | Spécial | Vitesse | Zénis |
|---|---|---|---|---|---|
| `BloodCell` | 20 | 3 | — | 3 | 2-4 |
| `Enzime` | 8 | 2 | — | 5 | 1 |
| `Blister` | 60 | — | crache des Enzimes (3 au plus) | fixe | — |

## Duos de boss

Deux boss en même temps, une barre de vie chacun (barres empilées, voir `docs/ui.md` / `BossBar`). Prefabs dans `Prefabs/Common/Enemies/Bosses/<Nom>/`. Pas posés dans une scène.

### C19 / Dr Gero
- Sans lien entre eux, aucune attaque spéciale. ✅
- Planches : `Sprites/Enemies/Bosses/C19/c19.png` 224×128, **7 col.** (attente, marche 1-4, coups 5-6, pas de tir), `c19_<dir>_<col>` ; `DrGero/dr_gero.png` 288×128, 9 col. (tir 7-8), `drgero_<dir>_<col>` ; `d0.png` (3 img 32×32 `d0_0…2`) et badges `badge_c19.png` / `badge_dr_gero.png` (Single) par boss ; fonds = couleur transparente du PNG ; 32 PPU, Point, sans compression, pivot centré.
- Clips (copies de Freezer Finale, même rythme) : `Animation/Enemies/Bosses/C19/c19_idle/walk/attack_*` (12) + `C19.overrideController` ; `DrGero/drgero_idle/walk/attack/ranged_*` (16) + `DrGero.overrideController`.
- Prefabs (copies de Raditz, `SpinBarrage` retiré) : `C19/C19` 100 PV, `Melee`, `moveSpeed` 4, sans tir ; `DrGero/DrGero` 80 PV, `Ranged`, `moveSpeed` 3, `EnemyKiBlast` toutes les 2 s ; mort `d0` + 3 explosions jaunes ; détection 10 / abandon 12.
- **Absorption des Ki Blast** : `Scripts/Combat/KiAbsorber.cs` sur C19 et Gero ; `Projectile.absorbable` coché sur `Prefabs/KiBlast` seulement (Ki Blast normal, touche A) → aucun dégât, PV rendus = dégâts × `healRatio` 1 (chiffre vert), éclat `flashColor` bleu clair 0,15 s ; autres techniques : dégâts normaux.
- **Tourelles** : `Scripts/Enemies/Bosses/TurretSummoner.cs` sur Gero : pendant la poursuite, 1 tourelle toutes les `summonInterval` 8 s (`firstDelay` 2 s), case libre à 2-4 pas (`SpawnCells.Pick`, helper commun avec `BossStasis`), **5 en vie au maximum** ; pas pendant une pause ; à la mort de Gero ses tourelles explosent (`destroyTurretsOnDeath`).
- Tourelle `Scripts/Enemies/Turret.cs` (sans Animator ni `EnemyController`) sur `Prefabs/Common/Enemies/Common/Tourelle` : 20 PV, fixe, recentrée sur sa case, apparition `apparition_0…2` (6 img/s, invulnérable pendant), se tourne vers Goku à 10 cases (`watchRange`), tire s'il est aligné à ≤ 6 cases (`fireRange`), même niveau, ligne dégagée, toutes les 2 s (1er tir 1 s après l'apparition) ; mort : 1 explosion grise, pas de zénis.
- Tir : images 1-2 de la direction (8 img/s) avec la lueur `p1_0` / `p1_1` (enfant `Muzzle`, dessinée vers la droite, tournée) collée à la bouche (`muzzle*Pixels` mesurés sur la planche, la bouche recule à l'image 2).
- Projectile `Prefabs/Common/Enemies/Common/TourelleTir` (copie d'`EnemyKiBlast`) : `p1_2` × 2 (enfant `Tail` 8 px derrière), `rotateWithDirection`, 5 dégâts, 8 cases, 10 cases/s.
- Planches `Sprites/Enemies/Common/Tourelle/` : `tourelle.png` 96×128 : **rangées bas, gauche, droite, haut** (ordre de l'util.), col. 0 attente, 1-2 tir, `tourelle_<dir>_<col>` ; `apparition.png` 96×32 ; `p1.png` 24×8 = 3 img 8×8 (`p1_0`, `p1_1` lueur de départ, `p1_2` rayon).

### C17 / C18
- Planches `Sprites/Enemies/Bosses/C17/c17.png` / `C18/c18.png` 288×128, disposition de Dr Gero (9 col., tir 7-8, droite dessinée), `c17_<dir>_<col>` / `c18_…` (découpage + réglages copiés de `dr_gero`) ; `d0` 3 img, badges `badge_c17` / `badge_c18` (Single) ; fond (52,188,136) = couleur transparente du PNG.
- Clips `Animation/Enemies/Bosses/C17|C18/` (16, copies de Dr Gero) + `C17` / `C18.overrideController`.
- Prefabs `Bosses/C17/C17`, `Bosses/C18/C18` (copies de C19) : 100 PV, `Melee`, `moveSpeed` 4, Ki Blast `EnemyKiBlast` de temps en temps (`rangedCooldown` 4 s, aligné à ≤ 5 cases), `KiAbsorber` (Ki Blast de Goku = soin), mort `d0` + 3 explosions, détection 10 / abandon 12 ; sprites de départ `c17_bas_0` / `c18_bas_0`.
- **Rage** `Scripts/Enemies/Bosses/BossRage.cs` sur les deux : partenaire trouvé tout seul (même `pairName` « C17C18 », le plus proche) ; écart de PV (part des PV max) > `enterGap` 0,3 → celui qui a **le plus de PV** est enragé ; fin sous `exitGap` 0,25 ; partenaire K.O. → survivant enragé jusqu'à la fin. 🧪
- Bonus de rage : `damageMultiplier` 1,5 (coups + tirs) et `speedMultiplier` 1,3 (poursuite) via `EnemyController.DamageMultiplier` / `SpeedMultiplier` (1 par défaut).
- **Flamme de rage** (champ `BossRage.flameMaterial` = `Shaders/RageFlame.mat`, shader `Assets/Shaders/RageFlame.shader` « DBZ/Rage Flame ») : carré enfant `RageFlame` (`flameSizeCells` 3) à l'ordre du boss − 2. ✅
  - Base = image util. `Sprites/Effects/rage_aura.png` (`_AuraTex` sur le matériau ; 32×40 : intérieur bordeaux (112,10,22), liseré cramoisi (214,22,38) + 1 px bordeaux dehors ; Single, pivot bas-centre, Read/Write coché) ; `_AuraTex` vide = flamme seule.
  - Image ondulante : bas calé sur `_BottomPixels` 16 (sous l'ombre), rangées qui ondulent (`_ImageSway` 3 px, `_ImageSwaySize` 8, pleine force dès la moitié de la hauteur), bord lu plus bas qui monte (`_ImageRise` 4 px, `_ImageRiseSpeed` 24 px/s), trous qui montent détachant des morceaux de la pointe / des cornes (`_ImageErode` 0,5 sur les `_ImageErodeHeight` 12 px du haut) ; couleurs de l'image intactes.
  - Sous l'image, flamme calculée depuis le sprite affiché (suit marche, coups, directions ; visible là où le boss sort du dessin) : silhouette épaissie (`_Radius` 4), étirée vers le haut (`_UpStretch` 2,4), bord découpé par un bruit qui monte (`_Tongue` 1, `_TongueSize` (4,7), `_RiseSpeed` 28 px/s), balancement `_Sway` 1,5 px, à-coups `_Fps` 12, coupée sous `_BottomPixels` ; contour bordeaux 1 px, liseré cramoisi `_RimWidth` 1,5, intérieur bordeaux.
- **Aura fine violette** (champ `BossRage.auraMaterial` = `Shaders/RageAura.mat`, shader `Assets/Shaders/RageAura.shader` « DBZ/Rage Aura ») : carré enfant `RageAura` (`auraSizeCells` 2,5) à l'ordre du boss − 1, lit l'image affichée.
  - `_Radius` 2, `_Wobble` 0,5, `_UpStretch` 1,7, `_DownSquash` 3, `_NoiseSize` 5, `_RiseSpeed` 20 px/s ; couleurs (236,190,255) / (176,90,255) / (100,30,180).
  - Traits de Ki verticaux qui montent autour du corps (`_StreakZone` 5 px au-delà de l'aura, `_StreakShare` 0,3 des colonnes, longueur 3-6 px, vie 0,25-0,45 s, montée 22 px, tête blanche) + étincelles (`_SparkChance` 0,008) ; à-coups `_Fps` 12.
  - Apparition / disparition 0,2 s ; cachée dès la mort du boss (`OnDisable` + `IsDead`).
- `BossRage.drawnAura` vide (animation par script `DrawnAuraAnimator` de `rage_aura.png` gardée dans le code, remplir `drawnAura` pour la rebrancher ; réglages `drawnRiseSpeed` 12 px/s, `drawnBandPixels` 6, `drawnFixedTopRows` 7, `drawnFixedBottomRows` 3, `drawnBottomPixels` 16).
- **Aura de rage sur le HUD** : voir « Barres de vie des boss » plus haut. ✅

## Rangement des déclinaisons
- Toutes les versions d'un même ennemi dans un seul dossier (Sprites, Animation, Prefabs) ; un sous-dossier par version si les noms de fichiers se répètent (`s1.png`…) ; fichiers communs à la racine (comme Freezer).
- Exemples : `Destroyer/` = `p1.png` (flammes communes) + `Rouge/`, `Vert/`, `Or/` ; `Eggbot/` = 4 planches au même niveau (noms différents) ; `Ladybug/Rouge|Bleu|Vert/`, `Ninja/Bleu|Rouge/` (+ `p1.png`, `Shuriken` à la racine), `TigerBandit/Orange|Violet|Rouge/` (+ `p1.png`), `Bomber/Vert|Blanc|Orange/`, `Henchman/`, `Wolf/` et `Criminal/` au même niveau.
- Familles de boss (Cell…, Buu…) laissées séparées.
- Déplacements faits depuis Unity (liens gardés).

## Pistes

- Freezer à retravailler un peu (points à préciser par l'util.) ; `moveSpeed` 3 < marche de Goku (4) : fuite peut-être trop lente (Raditz : 4).
- Cell imparfait : compteur d'absorptions près du badge, proposé, pas fait.
