# Personnages jouables

13 persos jouables, un seul prefab `Player` commun, une fiche `CharacterData` par perso (`Assets/Characters/`, namespace `DBZ.Player`).

- Fusion (Gogeta, Gotenks), effet d'arrivée, défusion et chrono : voir `docs/fusion.md`.
- États (`StatusEffects` : saignement, brûlure, ballon, étourdissement) : voir `docs/combat.md`.
- Ajouter une forme ou un perso : skill `.claude/skills/nouvelle-forme-perso/`.

## Fiche `CharacterData`

- Champs de base : `displayName`, `animatorController`, `transformedControllers` (1 par palier, vide = pas de transfo), `startSprite`.
- `PlayerController.character` (prefab `Player` : `Goku`) est appliqué par `ApplyCharacter` au `Awake`. Partir avec un autre perso : mettre sa fiche dans `Character` du prefab.
- Changement de perso : menu de sélection (F2, bouton JOUER, voir `docs/ui.md`) → `PlayerController.RequestCharacter`, appliqué à la décision suivante si `CanChangeCharacter` (au sol, forme normale, ni fusion ni fantôme) ; gardé entre scènes et à la mort (`PlayerState.Character`, vidé au Play).
- `ChargedTechnique` (`Scripts/Combat/`) : base abstraite (`Begin`, `Release`, `Cancel`) de `GenkidamaBall` et `BigBangBall` ; se place seule ; état `Genkidama`.

### Champs par touche (vide = défaut du `PlayerController`)

| Touche | Champs |
|---|---|
| Paliers | `transformedControllers` : 1 Override par palier ; **case vide = palier sauté** (Gogeta : SSJ, vide, SSJ4, Blue) ; `PlayerController.NextTransformationStage()` → `PlayerKi.CanTransformTo` / `TryStartTransformation(palier)` (coût du palier visé) |
| E | `beamPrefab` (défaut `kamehamehaPrefab`), `transformedBeamPrefabs` (1 par palier, vide = `beamPrefab`, lu par `CurrentBeamPrefab` en `Transformed` seulement), `noTechniqueOnE` (sinon → Kamehameha), `spinOnE`, `swordOnE`, `projectileOnE` |
| R | `chargedTechniquePrefab` (défaut Genkidama), `chargedBeamPrefab`, `specialProjectilePrefab`, `dragonFistPrefab`, `stunPunchOnR`, `ghostController` |
| Transfo | `transformHealthCost`, `paysWithHealth`, `transformAtDetransformSpeed` (tous paliers), `transformAtDetransformSpeedPerStage` (1 par palier, `TransformsAtDetransformSpeed(palier)`), `transformedGhostControllers` |
| Fusion | `fusionCharacter`, `fusionKiCost`, `fusionDuration`, `fusionArrivals`, `separationArrival`… : voir `docs/fusion.md` |

## Vue d'ensemble

| # | Fiche (`displayName`) | Paliers | E | R | Paie |
|---|---|---|---|---|---|
| 1 | Goku | `PlayerSSJ`, `PlayerSSJ3`, `PlayerSSJ4` | `Kamehameha` | Genkidama | Ki |
| 2 | Vegeta | `VegetaSSJ`, `VegetaSSJ2` | `FinalFlash` | `BigBang` | Ki |
| 3 | Piccolo | `PiccoloNoweight` | toupie | `Makankosappo` | **PV** |
| 4 | Gohan | `GohanSSJ`, `GohanSSJ2` | `KamehamehaGohan` | `Masenko` | Ki |
| 5 | GohanAdo (« Gohan ado ») | `GohanAdoSSJ`, `GohanAdoSayaman` | `KamehamehaGohanAdo` (Sayaman : `KamehamehaGohanAdoSayaman`) | `Masenko` | Ki |
| 6 | GohanUlt (« Gohan Ultime ») | — | `KamehamehaGohanUlt` | `Masenko` | Ki |
| 7 | Trunks | `TrunksSSJ`, `TrunksSSJ2` | épée | `BurningBlast` | Ki |
| 8 | TrunksArmored (« Trunks en armure ») | — | épée | `BurningBlast` | Ki |
| 9 | TrunksChild (« Trunks enfant ») | `TrunksChildSSJ` | **aucune** | `BurningBlast` | Ki |
| 10 | Vegeto | `VegetoSSJ` | toupie + lame | `Banshee` | Ki |
| 11 | Gogeta | `GogetaSSJ`, (vide), `GogetaSSJ4`, `GogetaBlue` | `BigBangKamehameha` | `DragonFist` | Ki |
| 12 | Gotenks | `GotenksSSJ`, `GotenksSSJ3` | `Volleyball` | fantôme | Ki |
| 13 | Goten | `GotenSSJ` | `KamehamehaGoten` | poing étourdissant | Ki |

- Tous : Ki Blast normal (`s1`), coup normal.
- Tout ✅ sauf mention ⏳.

## Goku

- `Goku/Normal/` : clips de base `idle`, `walk`, `run`, `attack`, `critical`, `ranged`, `kamehameha`, `kamehameha_fire`, `transform`, `death`, `fly`, `genkidama`.
- Clips de base jamais joués : `spin_*` (= `attack_*`), `sword_*` (= `attack_*`), `special_shot_*` (= `ranged_*`).
- `fusion.anim` = fusion de Goku (`Normal/tr2`), joué par tout Override sans clip `fusion` (voir `docs/fusion.md`).
- `SSJ/` : `ssj_*` + `ssj_transform` (SSJ → SSJ3) + `detransform` (clip de base du retour, sprites SSJ) + `PlayerSSJ.overrideController`.
- `SSJ3/` : `ssj3_*` + `ssj3_detransform` + `PlayerSSJ3.overrideController`.
- `SSJ3/tr1` : **96×576, 9 img de 96×64** (exception aux `tr1` 64×64), `tr1_0…8`, pivot (0.5, 0.25) → `ssj3_transform` 9 img à 4 img/s (2,25 s), sur `transform` de `PlayerSSJ3` ⏳.
- `SSJ4/` (palier 3, jauge rouge) : 41 `ssj4_*` (copies des `ssj3_*`, même rythme, sprites `SSJ4/` de même nom) + `PlayerSSJ4.overrideController`.
- `SSJ4/tr0` (64×256, 4 img, découpage de `SSJ3/tr0`) → `ssj4_detransform` (copie de `ssj3_detransform`, 0,67 s × `detransformSpeed`) sur `detransform` de `PlayerSSJ4`.
- Fiche : `transformedControllers` = [`PlayerSSJ`, `PlayerSSJ3`, `PlayerSSJ4`].
- Cheveux SSJ4 : animés au vent par bandes d'1 px sur les mouvements de Goku normal, posés par l'util. sur sa planche.

## Vegeta

- `Vegeta.overrideController` : 42 clips ; `vegeta_genkidama_*` = `s3` 2 img alternées à 8 img/s en boucle ; `vegeta_death` = `d0` ; `vegeta_transform` = `tr1` 2 s ; `detransform` non remplacé.
- `VegetaSSJ` : 41 `vegeta_ssj_*`, `vegeta_ssj_detransform` (`tr0` 4 img 6 img/s), `vegeta_ssj_transform` (`SSJ/tr1` 8 img).
- `VegetaSSJ2` : 42 `vegeta_ssj2_*` ; `transform` = `vegeta_ssj_transform` (jamais joué).

### Final Flash (copie de `Kamehameha`)

- Charge `s2`. `startSprite` `final_flash_0` sur la case devant ; corps `final_flash_1` ; ni tête ni traînée (image manquante = corps).
- Impact `final_flash_impact_0…3` (aussi sur `YakonFinalFlash`) ✅.
- Collé à la cible ou à une case d'elle (seul le départ affiché, 1 morceau par case) : `KamehamehaBeam.startImpact` (objet `StartImpact`, rayons à 1 morceau par case seulement) = moitié avant de l'impact (colonnes 15-31, `StartImpactFromColumn`, sprites créés en jeu) posée par-dessus le départ ✅.
  - Bord avant au point de contact : bout avancé dans la cible, bord de la case contre un mur, bord avant du départ si collé.
  - Rang +1 (rayon sous la cible : départ −1) ; arrière arrondi du départ gardé.
- Bouchage du départ : le `StartFiller` est coupé à la largeur du trou (`startFillerGapPixels`, 4 px vers le haut) quand le morceau suivant n'est pas du corps (impact, bout) ; sinon inchangé ✅.
- À 2 cases de la cible (impact juste après le départ) : l'`EndFiller` est coupé à la largeur de l'avancée (8 px, `CutsEndFiller`), sinon il recouvrait le départ et dépassait de son arrière arrondi ; rayons à 1 morceau par case seulement (aussi `YakonFinalFlash`) ✅.
- Décalages : haut (0,−4), bas (0,11), côtés 0. `startBehindPlayerDirections` = Up.
- `openDuration` / `closeDuration` (défaut du script 0,1 s, 0 = aucune ; prefab 0,05 s / 0,05 s) : tout le rayon naît à 2 px puis s'élargit **ensemble** depuis la sortie de la 1re case (échelle y, px pairs) ; au relâchement tout s'amincit d'un coup, puis détruit ✅.

### Big Bang (`BigBangBall`)

- Boule devant ; `big_bang_0…6` une fois (`chargeFramesPerSecond` 10), puis `7…9` en boucle (8 img/s) tant que R est tenue ; Vegeta alterne `s3`.
- Relâchement (**même en chargement**) : part avec l'image affichée, `cellsPerSecond` 3, `maxDistance` 5 depuis la case devant ; disparaît au bout sans exploser.
- 3 cases de large (`halfWidth` 1) ; relâchée avant `big_bang_5` (`fullWidthFromFrame` 5, image affichée au relâchement) : **1 case** (dégâts et détection) ✅.
- Explose sur le 1er SolidObjects de son niveau sur ses cases, ou contre mur / sens unique / plein de la ligne centrale.
- `damage` 9 sur les 3 cases (1×/cible, casse les `Destructibles`) ; ordre player rang 1.
- Cibles cherchées à l'entrée d'une rangée, à chaque image, et sur la rangée quittée ✅.

### Explosion ⏳

- Effets pixelfx recolorés aux couleurs du Big Bang, **avec lueur**.

| Cas | Prefab | Planche |
|---|---|---|
| plusieurs cases touchées | `Prefabs/BigBangImpactMulti`, au centre de la rangée | `big_bang_impact_multi` 1792×1200 = 42 img 224×200, pivot centré, 30 img/s ≈ 1,4 s (pixelfx `explosions/plasma-explosion`, `accent` jaune-orange) |
| une seule case, mur sans cible, petite boule | `Prefabs/BigBangImpactSingle`, sur la cible à la hauteur de son corps (`Health.beamAimPixels`), retourné vers la gauche (`OneShotEffect.flipWithDirection`) | `big_bang_impact_single` 1728×544 = 25 img 216×136, pivot sur l'étoile (84,80 depuis le haut), 30 img/s ≈ 0,83 s (pixelfx `impacts/crit-hit`) |

- Champs `BigBangBall.impactPrefab` (seul) / `multiImpactPrefab` (vide = l'effet seul sur chaque case).

### Trace au sol ✅

- Effet pixelfx `impacts/bigbang-trail-tile` (morceaux d'une case qui se raccordent) : rangée du milieu = trace brûlée fine (3-5 px, grains, braises qui clignotent, ~1,2 s puis effacée par grains en 0,9 s) ; rangées de côté = 2-3 bouffées de poussière translucides (< 1 s) + miettes.
- Planches `Sprites/Effects/big_bang_trail_centre` (42 img), `_haut` / `_bas` (21 img) : 3 variantes en rangées, cases 48×48, pivot centré, `big_bang_trail_<morceau>_<variante>_<n>`.
- `BigBangBall` (en-tête « Trace au sol ») : `showsTrail`, `trailCentreFrames` / `trailUpFrames` / `trailDownFrames`, `trailVariants` 3, `trailFramesPerSecond` 20, `trailDropPixels` 14 (gauche / droite : 14 px sous la ligne du tir ; haut / bas centrés), background/5.
- Un morceau par case dès que le centre de la boule en atteint le bord (début au centre de la case devant Vegeta) ; chaque rangée vérifiée (`CollisionMap.BlocksLanding` : ni eau, ni montagne, ni case pleine) ; niveau 0 seulement.
- Petite boule : rangée du milieu seulement. Haut / bas tournés, gauche retournée.
- Limite : passe sur le décor peint des `Decor`.

## Passifs par ennemi autour (`PlayerNearbyEnemies`, prefab `Player`) 🧪

| Perso | Nom | Champ de la fiche | Par ennemi | Au plus (6 ennemis) |
|---|---|---|---|---|
| Goku | Zone de Pression | `forceRatioPerEnemy` 0,05 | +5 % de sa Force (points + objets) | +30 % |
| Vegeta | Fierté des saiyans | `kiRatioPerEnemy` 0,05 | +5 % de son Ki : dégâts des compétences et recharge | +30 % |

- Coups Ctrl de Goku × 2 (`basicMeleeMultiplier`, aussi Gogeta lancé par Goku) : ses techniques suivent le Ki (choix util.) alors que le classeur les met sur la Force.
- Règle du classeur : le bonus suit les points du perso ; aucun point dans la stat = aucun bonus.
- Points en plus du maximum de 300 (`PlayerStats.PassiveForcePoints`, `PassiveKiPoints`) ; le Ki max ne bouge pas (la jauge sauterait).
- Zone : `nearbyEnemiesRange` 3 cases, en carré, diagonales comprises, tous niveaux de hauteur ; `nearbyEnemiesMax` 6.
- Compte les ennemis vivants et visibles inscrits à `EnemyCensus` (`EnemyController`, `Blister`, `Turret`) ; ni punching-balls, ni alliés, ni morceaux de Kid Buu. Un ennemi sans `EnemyController` doit s'y inscrire.

## Piccolo (paie en PV)

- Passif « Régénération Namek » = paiement en PV + vol de vie au corps à corps et à la toupie (E) ; texte dans `competences.yaml`.


- `Normal/` : 41 `piccolo_*` (`kamehameha_*` = `s3` img 0, 4 img/s ; `kamehameha_fire_*` = `s3` 1-2, 8 img/s ; `spin_*` = `s2` 6 img 12 img/s) + `piccolo_transform` (`tr1` 4 img) + `Piccolo.overrideController` (`genkidama`, `detransform` non remplacés).
- `Noweight/` : 41 `piccolo_noweight_*` + `piccolo_noweight_detransform` (`tr0` 4 img 6 img/s) + `PiccoloNoweight.overrideController`.
- Noweight : `transformHealthCost` 10 (refusée si → 0 PV), puis ni coût ni baisse **jusqu'à Espace** ; apparence seule ; `transformAtDetransformSpeed` coché → 9 img/s, ≈ 0,45 s dans les 2 sens ✅.
- Coûts en part des PV max (classeur) : Ki Blast `kiBlastHealthRatio` 0,1 %, toupie `spinHealthRatio` 0,3 %, rayon `beamHealthRatio` 0,7 % + `beamHealthRatioPerSecond` 0,47 %/s.
- Refus si → 0 PV (`CanSpend` / `TrySpend`, sans clignotement ni chiffre) ; rayon coupé faute de PV ; HUD : jauge de Ki vide.
- Vol de vie des coups Ctrl (critiques compris) : `CharacterData.meleeHealRatio` 0,15 × dégâts réellement infligés (`MeleeHit`) ; 0 pour les autres persos ; rien sur un allié. ✅

### Toupie (`spinOnE`, coroutine `Spin`, état `Spin`) ✅

- À `meleeHitTime` : 4 cases voisines, son niveau, `spinDamage` 4,5 (points de Force : `spinUsesForce`) 1×/cible, casse les `Destructibles`, murs ignorés.
- Soin `spinHealRatio` 0,3 × dégâts infligés ; `spinCooldown` 1 ; `spinSpeed` 1,25 ; `spinHitsDiagonals` décoché.

### Makankosappo (`chargedBeamPrefab`, copie de `Kamehameha`) ✅

- Pause 1,5 s ; charge `s3` 0,25 s, tir en boucle tant que R est tenue.
- `piercesTargets` : traverse, frappe tout le trajet toutes les `damageInterval`, casse et continue, seuls les murs l'arrêtent ; `impactAtTip` (bout gardé au relâchement, comme le Kamehameha ✅) ; `bodySprites` = traînée.
- Décalages : droite (−7,1), gauche (7,0), haut (0,−7), bas (0,8). Départ derrière en haut / gauche / droite.
- `tipBehindTargetDirections` vide (toujours au-dessus des ennemis).

## Gohan

- `Normal/` : 41 `gohan_*` + `gohan_transform` (`tr1` 8 img 4 img/s) + `Gohan.overrideController` ; `gohan_death` = `d0_0…2` 6 img/s, sans boucle.
- `GohanSSJ` : 41 `gohan_ssj_*`, `gohan_ssj_detransform` (`tr0` 6 img/s), `gohan_ssj_transform` (`SSJ/tr1` 8 img 4 img/s).
- `GohanSSJ2` : 41 `gohan_ssj2_*`, `gohan_ssj2_detransform` ; `transform` = `gohan_ssj_transform` (jamais joué).
- `KamehamehaGohan` : copie de `Kamehameha`, décalages propres.
- Masenko (copie de `Genkidama`, même `GenkidamaBall`, mêmes réglages : charge au-dessus, cible, cloche, 3×3 ; 6 dégâts ; voir `docs/techniques.md`) : images `masenko` / `masenko_charge`, impact `MasenkoImpact` (copie de `GenkidamaImpact`), pose `s3` ✅.
- Soins du Masenko : `GenkidamaBall.healRatio` 0,0075 = 0,75 % des PV max du joueur (0 sur Genkidama) → soigne le joueur (layer `Player` via `healLayers`, tag `Player`) + alliés des 9 cases à leur niveau ; ennemis frappés quand même ✅.

### Passif « Colère Intérieure » (rage, `CharacterData.hasRage`, fiches `Gohan`, `GohanAdo`, `GohanUlt`, mêmes réglages) 🧪

- `PlayerRage` (prefab `Player`, jauge statique gardée aux portes) : +5 par coup donné (`ragePerHitGiven`), +10 à **chaque** perte de PV, tics de poison / brûlure / lance-flammes compris (`ragePerHitReceived`, choix util.) ; baisse de 5/s après 5 s sans combat (`rageDecayDelay`, `rageDecayPerSecond`).
- Un coup, un projectile ou une boule compte une seule fois ; un rayon compte à **chaque tic** (0,25 s, choix util. : jauge pleine en 20 tics ≈ 5 s) ; `PlayerCombat.Hit(…, source: …)` : tout nouveau tir du joueur doit donner sa `source`, sinon il ne remplit pas la jauge.
- Pleine (`rageMax` 100) : rage automatique pendant 10 s (`rageDuration`), sans recharge pendant ce temps, puis 0 ; dégâts × 1,5 ; soins des techniques × 1,5 (`rageHealMultiplier`, Masenko : 20 → 30 PV) ; `rageSpeedMultiplier` 1,2 = **+200 points de Vitesse** (`PlayerRage.SpeedPoints`, au-delà du maximum de 300) : déplacement et vitesse d'attaque +20 %, critique +10 points de %, délais −20 % (choix util. : toutes les stats de Vitesse).
- Gardée à la transformation ; 0 à la mort et au changement de perso ; aucun bonus avant le max.
- Aura : `PlayerRageAura` (matériaux `RageFlame` et `RageAura` de C17 / C18). Barre : voir `docs/ui.md`.
- Aura au même ordre d'affichage que le perso, triée un rien plus haut que lui (`SortStep`) : devant un perso de la case du dessus, derrière un perso de la case du dessous.

## Gohan ado

- `Normal/` : 41 `gohanado_*` + `gohanado_transform` + `GohanAdo.overrideController`.
- `GohanAdoSSJ` : 41 `gohanado_ssj_*`, `gohanado_ssj_detransform`, `gohanado_ssj_transform` (`SSJ/tr1`).
- `GohanAdoSayaman` (palier 2) : 41 `gohanado_sayaman_*`, `gohanado_sayaman_detransform` (`Sayaman/tr0` 8 img, 6 img/s) ; `transform` = `gohanado_ssj_transform` (jamais joué).
- `transformedBeamPrefabs` = [vide, `KamehamehaGohanAdoSayaman`] ; `KamehamehaGohanAdo` = copie de `KamehamehaGohan`.
- `transformAtDetransformSpeedPerStage` = [non, oui] : normal → SSJ à `transformFramesPerSecond` (7 img/s, ≈ 1,14 s) ; SSJ → Sayaman 9 img/s (0,89 s).

## Gohan Ultime

- Fiche copiée de `GohanAdo` : 41 `gohanult_*`, `GohanUlt.overrideController`, pas de transfo.
- `KamehamehaGohanUlt` = copie de `KamehamehaGohanAdo`.

## Trunks

- `Normal/` : 41 `trunks_*` + `trunks_sword_*` (`s2` 4 img 12 img/s = 0,33 s) + `trunks_special_shot_*` (`s3` 2 img 4 img/s = 0,5 s) + `trunks_transform` (`tr1` 8 img 4 img/s) + `Trunks.overrideController`.
- `trunks_kamehameha_fire_*` : image 4 absente → image 0 (jamais joués).
- `TrunksSSJ` : 49 `trunks_ssj_*` (sprites `SSJ/`, rebranchés le 23/12/2026 ✅) + `trunks_ssj_detransform` (6 img/s) + `trunks_ssj_transform` (transformation SSJ → SSJ2 : `SSJ2/tr1` 8 img 4 img/s, depuis le 23/12/2026 ; l'ancienne `SSJ/tr1` n'existe plus) sur `transform` ✅.
- `TrunksSSJ2` (palier 2, jauge orange) : 49 `trunks_ssj2_*` (copies des `trunks_ssj_*`, sprites `SSJ2/` de même nom, planches redessinées par l'util. le 22/12/2026) + `trunks_ssj2_detransform` (`SSJ2/tr0` 4 img 6 img/s) + `trunks_ssj2_sword_critical_*` (`SSJ2/s2c` 4 img 12 img/s) ; éclairs or de Vegeta SSJ2 à la transformation et petits éclairs permanents (voir `docs/effets-visuels.md`) ✅ ; `transform` = `trunks_ssj_transform` (jamais joué) ; mêmes techniques ✅.

### Passif « Protecteur du monde en Ruine » (`CharacterData.hasLowHealthSpeed`, fiches `Trunks`, `TrunksArmored`, `TrunksChild`, mêmes réglages) 🧪

- `PlayerLowHealthSpeed` (prefab `Player`) : plus les PV sont bas, plus la Vitesse monte, en ligne droite de 0 (PV pleins) à `lowHealthSpeedPoints` 300 à `lowHealthSpeedThreshold` 10 % des PV ou moins ; calculé à la lecture, toutes formes, 0 à la mort.
- +300 points = déplacement +30 % ; critiques, délais et vitesse d'attaque suivent les courbes de Vitesse (voir `docs/ui.md`) ; s'ajoutent au maximum de la stat (`PlayerStats.PassiveSpeedPoints` = rage de Gohan + ce passif).
- Trunks enfant ne l'a pas (choix util.). Affichage STATS / HUD comme la rage : voir `docs/ui.md`.

### Épée (`swordOnE`, coroutine `Sword`, état `Sword`)

- Case devant, son niveau (`MeleeHit` à `meleeHitTime`), critique ×2 possible, `swordDamage` 3 (points de Force, saignement compris), `swordKiRatio` 3 %, `swordCooldown` 1, ne casse pas.
- Saignement (fiche) : `bleedDuration` 5 s, `bleedDamage` 0,3 toutes les `bleedInterval` 0,5 s (10 tics, 3 dégâts), `bleedIcon` = `bleed_icon`, `bleedIconFrames` = `bleed_anim_0…3` (via `MeleeHit(..., onHit)`) ⏳.
- Critique animé : état `SwordCritical` (`Player.controller`, tag `Attack`, clips de base `Goku/Normal/sword_critical_*` = copies de `sword_*`) ; Trunks : `trunks_sword_critical_*` (`s2c` 4 img 12 img/s) ✅.
  - Joué si critique **et** si l'Override remplace `sword_critical_down` (`FormOverridesClip`), sinon `Sword` (SSJ : `s2`).
  - Critique = 3 cases : case devant + ses 2 voisines de côté (`MeleeHit(..., includeSideCells)`), dégâts critiques + saignement sur chaque cible, 1×/cible, toutes formes ✅.
  - Critiques du coup normal (Ctrl) inchangés.
- Étincelle d'impact : `CharacterData.swordImpactPrefab` = `Prefabs/SwordImpact` (`OneShotEffect` 4 img 12 img/s = 0,33 s, planche `sword_impact`, rang des impacts, retournée vers la gauche `flipWithDirection`) ⏳.
  - Sur chaque cible touchée (coup normal et critique), même mise K.O., à la hauteur de son corps (`Health.beamAimPixels`) ; coup dans le vide : rien ; `MeleeHit(..., onAnyHit)` ; Trunks normal / SSJ / SSJ2.
- `swordInFrontDirections` (`CellSides`, défaut haut / gauche / droite) : rang 1 pendant le coup (`isSwordInFront`, via `UpdateBeamSorting`) ; bas : ordre normal ✅.

### Burning Blast (`specialProjectilePrefab`, coroutine `SpecialShot`, état `SpecialShot`)

- Part à la 2ᵉ image, R tenue = boucle ; `specialKiRatio` 7 % (`PlayerKi.TryStartKiBlast(coût)`) ; `specialCooldown` 1,5.
- Prefab (copie de `KiBlast`) : `damage` 6, `maxDistance` 8, `speed` 10 ✅.
- Images : `_0` (case 0-1), `_1` (1-2), puis `_2` / `_3` alternés (`cellsPerFrame` 1, `loopFrameCount` 2, `loopCellsPerFrame` 1) ; casse.
- `BurningBlastImpact` (2 img 12 img/s) sur obstacle / ennemi, rien au bout ✅.
- Sillage au sol du Ki Blast (`ProjectileGroundTrail`, lueur jaune comprise) : voir `docs/techniques.md` ✅.
- Brûlure : `Projectile.burnDuration` 3 s, `burnDamage` 1 toutes les `burnInterval` 0,5 s (6 dégâts), `burnIcon` = `burn_icon`, `burnIconFrames` = `burn_anim_0…3` ⏳.

## Trunks en armure

- `TrunksArmored` : copie de la fiche `Trunks` (épée, saignement, Burning Blast, Ki), forme normale seule (`transformedControllers` vide) ✅.
- `Sprites/Characters/TrunksArmored/Normal/` : 12 planches de même disposition que `Trunks/Normal/` (réglages et découpage copiés).
- `Animation/TrunksArmored/Normal/` : 54 `trunksarmored_*` (copies des `trunks_*`, mêmes rythmes) + `TrunksArmored.overrideController` ; `trunksarmored_transform` (`tr1`) présent mais jamais joué tant qu'il n'a pas de forme SSJ.

## Trunks enfant

- 37 `trunkschild_*` (ni épée ni Kamehameha) + `trunkschild_transform` + `TrunksChild.overrideController`.
- `TrunksChildSSJ` : 37 `trunkschild_ssj_*` + `trunkschild_ssj_detransform`.
- Touche E désactivée (`noTechniqueOnE`), sans effet.

## Vegeto (paie en Ki)

- `Normal/` : 41 `vegeto_*` (copies de Piccolo ; `spin_*` = `s2` 8 img 12 img/s ; `kamehameha_*` = `s3` 0-2 6 img/s ; `kamehameha_fire_*` = `s3` 3-4 8 img/s ; `fly_*` = `v0` 4 img 8 img/s) + `vegeto_transform` (8 img 4 img/s) + `Vegeto.overrideController`.
- `VegetoSSJ` : 41 `vegeto_ssj_*` ; `vegeto_ssj_death` = `SSJ/d0` ; `vegeto_ssj_detransform` = `SSJ/tr0` 4 img 6 img/s.

### Toupie + lame ✅

- `spinDamage` 4,5 (points de Ki), `spinKiRatio` 3 % (si `paysWithHealth` décoché ; recharge coupée), `spinHealRatio` 0, `spinCooldown` 1, `spinSpeed` 1,25, `spinHitsDiagonals` coché (8 cases).
- `spinSpeed` → paramètre Animator `spinSpeed` (multiplicateur de `Spin`, `Speed` 1 ; 1 = 12 img/s), relu chaque image : 1,25 → 0,54 s ; 2 → 0,34 s.
- Lame : objet `SpinBlade` (enfant créé au `Awake`), visible pendant `Spin`, mise à jour en `LateUpdate` (image affichée).
  - `spinBladeStraight` (droite, tournée de 90 / 180 / 270°), `spinBladeDiagonal` (haut-droite) ; vides = pas de lame.
  - `spinBladeStepDegrees` 45 (1/8 de tour par image, anti-horaire ; 1re image = direction regardée).
  - `spinBladeBehindDirections` (`BladeDirections`, défaut haut, haut-gauche, haut-droite) : ordre joueur − 1, sinon + 1.
  - 8 champs `spinBlade*OffsetPixels`.

### Banshee ✅

- Gèle l'ennemi touché (−25 % de vitesse, 2 s, puis 2 s d'immunité) 🧪 : voir `docs/combat.md` « Gel ».
- Copie de `Kamehameha`, images `banshee`, stoppé au 1er ennemi, coût 7 % + 4,7 %/s de la jauge, décalages propres.

## Gogeta

- `Normal/` : 41 `gogeta_*` (copies des `gogeta_ssj_*`, images `Normal/`) + `gogeta_transform` (`tr1` 8 img 4 img/s) + `Gogeta.overrideController` ; fiche : `startSprite` `Normal/m0_bas_0`.
- `SSJ/` : 41 `gogeta_ssj_*` (`gogeta_ssj_special_shot_*` = `s3` 4 img 12 img/s sans boucle) + `gogeta_ssj_detransform` (`tr0` 4 img 6 img/s) + `GogetaSSJ.overrideController` ; `SSJ/gogeta_ssj_transform` (`SSJ/tr1` 8 img 4 img/s) sur `transform` de `GogetaSSJ`.
- `SSJ4/` : 41 `gogeta_ssj4_*` (sprites SSJ4 de même nom) + `gogeta_ssj4_detransform` (`SSJ4/tr0` 4 img 6 img/s) + `GogetaSSJ4.overrideController`.
- `SSJ4/tr1` : 64×640, 10 img `tr1_0…9`, fond transparent → `SSJ4/gogeta_ssj4_transform` (10 img 4 img/s, 2,5 s ; ≈ 1,7 s en jeu) sur `transform` de `GogetaSSJ4` ; ancienne planche dans `.claude/sauvegardes/2026-12-07_gogeta_blue_tr1/`.
- `Blue/` : 41 `gogeta_blue_*` + `gogeta_blue_detransform` (`Blue/tr0` 4 img 6 img/s) + `GogetaBlue.overrideController`.
- Fiche : `transformedControllers` = [`GogetaSSJ`, vide, `GogetaSSJ4`, `GogetaBlue`] : SSJ palier 1, SSJ4 palier 3, Blue palier 4, palier 2 sauté ⏳.
- Mêmes techniques dans toutes les formes.

### Big Bang Kamehameha (copie de `Kamehameha`) ✅

- Charge `s2` 0-2, tir 3-4.
- Départ **non tourné**, dessiné par direction : `launchSpritesUp/Down/Left/Right` (alternés à `animationFramesPerSecond`), `launch*OffsetPixels` (depuis le centre de la case devant, relus chaque image).
- `launchCoveredSegments` 2 (morceaux cachés sous le départ, sauf impact collé).
- Arrêt tout près : départ coupé côté tir au début de l'impact (`Sprite.Create` sur la même texture, en cache) ; moitié côté perso entière (collé : boule seule) ; `launchCutMarginPixels` 0.
- Décalages du rayon 0 ; `startBehindPlayerDirections` = haut.

### Poing du dragon (`Scripts/Combat/DragonFist.cs`, coroutine `DragonFistAttack`) ✅

| Paramètre | Valeur |
|---|---|
| Déclenchement | un appui ; état `SpecialShot` (`s3` 0→3 puis figé) ; départ `launchAnimationTime` 0,5 |
| Trajet | `maxDistance` 4, `cellsPerSecond` 10 (aller 0,4 s, retour 0,4 s), `ballsPerCell` 2 dès `firstBallDistance` 1 |
| Tête | `approche` au bout pendant tout le trajet dès `headMinDistance` 1 ; boules `headClearanceCells` 1 derrière (4 cases : boules 1-3, tête 4) |
| Impact | `impactDuration` 0 : image d'impact une seule image, retour immédiat ; frappe la case du bout 1× : `damage` 40, son niveau, casse ; puis retour à l'envers ; Gogeta bloqué jusqu'au retour |
| Mur | bout calculé au lancement ; impact case d'avant, sans dégâts |
| Ennemi | cherché chaque image jusqu'à 1 case au-delà de la tête ; mordu sur sa case |
| Coût / pause | `kiCostRatio` 7 % (recharge coupée), `cooldown` 1,5 s |
| Trace | bande brûlée au sol à l'aller, effacée en 2 s (`scorchesGround`, voir `docs/effets-visuels.md`) ⏳ |
| Décalages | px par direction (boules, tête), relus chaque image |

### Fusion

- Gogeta naît de la fusion Goku / Vegeta : voir `docs/fusion.md` ; passif du perso d'origine (« Passif hérité »).

## Gotenks

- `Normal/` : 34 `gotenks_*` (sans Kamehameha / Genkidama ; `gotenks_special_shot_*` = `s2` au rythme du Ki Blast ; `gotenks_transform` = `tr1` 8 img 4 img/s ; `gotenks_ghost` = `s3` 0→5 6 img/s sur les 4 `genkidama_*`) + `Gotenks.overrideController`.
- `GotenksSSJ` : 35 `gotenks_ssj_*` (dont `gotenks_ssj_transform` = `SSJ/tr1`) + `gotenks_ssj_detransform` (`tr0` 6 img/s).
- `GotenksSSJ3` : 34 `gotenks_ssj3_*` + `gotenks_ssj3_detransform`.
- `s3` du fantôme joué sur l'**état `Genkidama`** (6 img/s fixes, `PlayAttackState`) : `transform` sert au SSJ.
- Gotenks naît de la fusion de Goten : voir `docs/fusion.md`.

### Volleyball (`projectileOnE`, coroutine `ProjectileOnE`) ✅

- État `SpecialShot` = `s2`, un appui, `projectileOnEKiRatio` 3 %, `projectileOnECooldown` 1.
- Prefab (copie de `KiBlast`) : `Projectile.rotateWithDirection` (`framesRight` tournées), `up/down/left/rightOffsetPixels`, `lockDuration` 3, `lockSprite`, `lockIcon` ; ballon animé : `lockFrames` (4 images en boucle), `lockFramesPerSecond` 5 ⏳.
- `volleyball_beam_0…2` toutes les 0,5 case, puis `_2` reste ; 8 cases ; 6 dégâts.
- Obstacle : impact Ki Blast. Ennemi / cible non alliée : mis en **ballon** (état `Lock` : voir `docs/combat.md`).

### Fantôme (`ghostController` = `Ghost.overrideController`, coroutine `GhostTransformation`) ✅

- `ghostKiRatio` 7 %. Clip `s3` (6 img/s via `transformFramesPerSecond`) → `EnterGhost` : `isGhost` + `isFlying` (niveau Air, `flySpeed`, sorting du vol) ; anim fantôme ; ni attaque ni technique ; sans limite de durée.
- Portes prises à l'arrivée (`TakeDoorHere`, sans zénis) ; gardé entre scènes (`PlayerState.Save(..., isGhost)`).
- Espace = `TryEndGhost` : règles d'atterrissage (`TryGetLandingLevel`, refus si case occupée) ; `detransform` du fantôme (`s3` à l'envers) ; Gotenks revient dans sa forme d'avant (`CurrentFormController`).
- La jauge du palier baisse pendant le fantôme ; vide → retour en normal après réapparition.
- `Ghost/Normal/` : 13 clips (`ghost_idle_*` `m0` ; `ghost_walk_*` / `ghost_run_*` `m1` au rythme de la marche ; `ghost_detransform` = `s3` de Gotenks 5→0 6 img/s) + `Ghost.overrideController`.
- `Ghost/SSJ/`, `Ghost/SSJ3/` : `ghost_ssj(3)_detransform` = `s3` de la forme à l'envers ; `ghost_ssj(3)_idle/walk/run_*` (planches de la forme) ; `GhostSSJ`, `GhostSSJ3`.
- Fiche Gotenks : `transformedGhostControllers` = [`GhostSSJ`, `GhostSSJ3`].

## Goten

- `Normal/` : 37 `goten_*` (copiés des `gohan_*`, sans Genkidama ; `goten_special_shot_*` = `s3` 4 img ; `goten_transform` = `tr1` 8 img 4 img/s ; `goten_fusion` = `tr2`) + `Goten.overrideController`.
- `GotenSSJ` : 41 `goten_ssj_*` + `goten_ssj_detransform` (`tr0` 6 img/s) ; même `KamehamehaGoten`.
- `KamehamehaGoten` : copie de `Kamehameha` (mêmes coût / dégâts), décalages propres.
- Fusion → Gotenks : voir `docs/fusion.md`.

### Passif « Génie Précoce » (`CharacterData.xpMultiplier` 2, fiches `Goten` et `Gotenks`) 🧪

- XP par ennemi mis K.O. × 2 (voir `docs/ui.md` « Barre d'XP et niveaux »), toutes formes, bonus gardé pendant la fusion (choix util.) ; les autres persos ont 1. Appliqué par `PlayerLevel.AddKillXp` selon le perso joué au moment du K.O.
- Niveau commun à tous les persos : l'XP gagnée avec Goten profite aux autres (à revoir à l'équilibrage).

### Poing étourdissant (`stunPunchOnR`, coroutine `StunPunch`)

- État `SpecialShot` = `s3` à 12 img/s (0,33 s, comme le coup normal) ⏳.
- Case devant (`MeleeHit`, ne casse pas) à `stunPunchHitTime` 0,25 ; aucun dégât (`stunPunchDamage` 0), compte quand même comme un combat ; `stunPunchKiRatio` 7 % ; `stunPunchCooldown` 12.
- Cible (ni alliée ni K.O.) étourdie `stunDuration` 2 s (`Lock` sans ballon, `stunIcon` = `stun_icon`) ; nouveau coup = durée relancée ; ballon déjà affiché conservé ✅.

## Pistes

- Transformation SSJ3 → SSJ4 de Goku : aura plus tard ; même méthode PixelLab ensuite pour Vegeta (mémoire Claude `methode-transfo-pixellab`).
- Vegeta : techniques propres (Galick Gun…) ; Piccolo : formes / techniques si planches.
- Rayons dessinés par direction (si souhaité).
- « Flash » en fin de transformation (couleurs `tr1` / `m0`, côté util.).
- Transformations par perso : paliers similaires, coûts propres → déplacer `transformations` de `PlayerKi` dans `CharacterData` ; aujourd'hui, ajouter un palier = `PlayerKi.transformations` + Override dans la fiche + jauge `PlayerHud.transformedKiFills`.
