# Gameplay du joueur

Déplacement, contrôles, pauses, Ki, mort et vol du joueur (prefab `Prefabs/Common/Player`).

- Personnages, fiches `CharacterData`, techniques par perso : voir `docs/personnages.md`.
- Fusion et défusion : voir `docs/fusion.md`.
- Points de stats, XP, niveaux et leurs effets (vitesse, critique, régénération…) : voir `docs/ui.md`.
- Animations et rythmes des clips : voir `docs/animation.md`.

## `PlayerController` (`Scripts/Player/`)

- Grille d'1 unité : recentré sur x.5 / y.5 au `Awake` ; pas de Rigidbody ; 4 directions ; `facing` = dernière direction.
- Vitesses du prefab : `moveSpeed` 4, `runSpeed` 8 (cases / s).
- `CanMove` : `CollisionMap.CanMoveOnLevel(position, dir, level)` puis `Physics2D.OverlapCircle` (`solidObjectsLayer`). Bloqué → se tourne seulement.
- `level` : mis à jour à l'arrivée sur une case (`LevelMap.LevelAfterEntering`) et au `Start` ; `SetLevel` change l'ordre d'affichage (`sortingOrderPerLevel` {0, 4}).
- Calques de collision et de niveau trouvés par des listes statiques (pas de champ dans l'Inspector).
- Enchaînement des pas : `Advance` (dans `Update`) avance avant la décision ; le surplus (`carriedDistance`) est reporté sur le pas suivant, sans pause entre deux cases.
- Mémoire des appuis : `inputBufferTime` 0,5 s ; tout appui (`WasPressedThisFrame`) est rejoué à la prochaine décision ; `bufferedDirection` + `bufferedAction` (coup, Ki Blast, Kamehameha, transfo, retour) ; le plus récent gagne ; une direction tapotée est prioritaire pour 1 pas ; mémoires vidées à chaque décision.
- Directions tenues : la dernière appuyée gagne (`heldDirections`), suivie à chaque image. Attaque tenue + direction : se tourne sans avancer.
- Attaques (coroutines) : attendent un état Animator de **tag `Attack`**, puis sa sortie ou `normalizedTime >= 1`. `PlayAttackState` = `animator.Play` + action à un instant donné.
- Transformation : joue `transform` de la forme actuelle, puis `runtimeAnimatorController` = controller du palier. Retour (`Detransformation`, clip `detransform`) → controller de base (gardé au `Awake`). Retour forcé à Ki 0 (attend la fin d'un pas ou d'une attaque).
- Corps à corps : case devant, `meleeDamage` 10, × `criticalMultiplier` 2 en critique, à `meleeHitTime` 0,1 s ; `criticalChance` 0 (prefab : les critiques viennent des points de Vitesse, voir `docs/ui.md`) ; coroutine `MeleeAttack(isCritical, damage)` ✅.
- Ki Blast / Kamehameha : refusés sans Ki.
- Propriétés exposées : `Level`, `OccupiedCell`, `IsFlying`, `PaysWithHealth`, `FusionTimeLeft`.

### Contrôles

Map `Player` de `Settings/InputSystem_Actions.inputactions` ; map `UI` gardée pour les menus.

| Action | Touche (AZERTY) | Effet |
|---|---|---|
| `MoveUp/Down/Left/Right` | Z S Q D + flèches | déplacement |
| `Sprint` | Shift | course |
| `Attack` | Ctrl | coup (critique selon `criticalChance`), tenu = boucle |
| `KiBlast` | A | tir, tenu = boucle |
| `Kamehameha` | E | technique E |
| `Genkidama` | R | technique R |
| `Transform` | & (1) | palier suivant |
| `Detransform` | Espace | retour direct en normal |
| `Menu` / `CloseMenu` | M / Échap | ouvre-ferme / ferme le menu du joueur (`PlayerMenu`, voir `docs/ui.md`) |
| `Fly` | F | décoller / atterrir |
| `Fusion` | é (2) | fusion (Goten, Goku, Vegeta) |
| `Chat` | Entrée (+ Entrée du pavé) | ouvre le chat (voir `docs/ui.md`) |
| `Interact` | — | réservé aux PNJ, inutilisé, sans touche |
| — | F2 (en dur) | menu de sélection des persos (voir `docs/ui.md`) |

### Pauses (cooldowns)

- **Une pause par touche** : `nextMeleeTime`, `nextKiBlastTime`, `nextBeamTime` (E), `nextChargedTime` (R), fixées en fin d'attaque ; chacune ne bloque que sa touche.
- Champs du `PlayerController` : `meleeCooldown`, `criticalCooldown`, `kiBlastCooldown` (0 par défaut dans le script ; prefab `Player` : 0,5 chacun).
- E / R : `cooldown` **dans le prefab de la technique** (`KamehamehaBeam.cooldown`, `ChargedTechnique.cooldown`), compté depuis le relâchement.
- La pause est comptée après la fin de l'attaque (Ki Blast tenu : 1 tir toutes les 0,75 s).
- Touche en pause tenue : le perso attend sur place en se tournant ; sinon mouvement libre. Ctrl + A tenus, coups en pause : le Ki Blast part.
- Appui pendant la pause : mémorisé (sauf R).

| Technique | Pause (s) |
|---|---|
| Coup, critique, Ki Blast | 0,5 |
| Rayons E | 1 |
| Épée de Trunks | 1 |
| Toupies Piccolo / Vegeto | 1 |
| Volleyball | 1 |
| R : Genkidama, Masenko, Big Bang, Makankosappo, Banshee, Poing du dragon, Burning Blast | 1,5 |
| Poing de Goten | 12 |
| Fantôme de Gotenks | aucune |

- Vitesse des états dans `Player.controller` (multiplicateur, tous les persos) : `Kamehameha` Speed 2 (charge des rayons E et du Makankosappo 0,25 s), `RangedAttack` Speed 1,5 (Ki Blast). Voir `docs/animation.md`. ⏳

## `PlayerKi` (`DBZ.Player`)

- Composant de valeurs seules ; formes `Normal`, `Transforming`, `Transformed`, `Detransforming`.

| Paramètre (prefab `Player`) | Valeur |
|---|---|
| `maxKi` | 100, + 1 % par point de Ki |
| `regenRatioPerSecond` | 0,045 = 4,5 % de la jauge max par seconde en normal (+0,67 % de cette vitesse par point de Ki, `Equilibrage.asset`) ; coupée pendant une technique + `regenDelayAfterKiBlast` 0,5 s après |
| `kiBlastCostRatio` | 0,01 = 1 % de la jauge max (aussi transformé) |
| rayons : fiche du perso, `beamKiRatio` / `beamKiRatioPerSecond` | 3 % au lancement + 3 %/s (Banshee de Vegeto : 7 % + 4,7 %/s) ; s'ajoute à la baisse de la transfo |
| `genkidamaCostRatio` | 0,07 = 7 % (Genkidama, Big Bang, Masenko) |
| autres techniques | part de la jauge dans la fiche (`spinKiRatio`, `swordKiRatio`, `projectileOnEKiRatio` 3 % ; `specialKiRatio`, `stunPunchKiRatio`, `ghostKiRatio` 7 %) et `DragonFist.kiCostRatio` 7 % ; transformations et fusion : coût fixe en Ki |

### Paliers de transformation

- `transformations` : liste ordonnée de paliers (nombre libre), chacun atteint depuis le précédent ; **4 dans le prefab `Player`, communs à tous les persos**.
- `Level` (0 = normal, 1 à 4 = palier) passe au palier suivant dès le début de la transformation.

| Palier | `name` | `cost` | `drainPerSecond` | Durée à Ki plein (100) | Jauge du HUD |
|---|---|---|---|---|---|
| 1 | SSJ | 10 | 3,33 | 30 s | jaune (`ki_fill_1`) |
| 2 | SSJ3 | 20 | 5 | 20 s | orange (`ki_fill_2`) |
| 3 | SSJ4 | 30 | 6,67 | 15 s | rouge (`Transformed3Fill`, `ki_fill_3`) |
| 4 | Blue | 40 | 10 | 10 s | bleu ciel (`Transformed4Fill`, `ki_fill_4`) |

- Un perso peut sauter un palier (case vide dans sa fiche) : voir `docs/personnages.md`.
- **Une jauge par forme** : `stageKi` (une case par forme), `GetStageKi(stage)` ; `Current` = jauge de la forme actuelle (paie les techniques et la transfo suivante).
- Transformation : la jauge de départ paie le coût puis reste **figée** ; la nouvelle **démarre pleine** (`maxKi`) et baisse (ex. 100 → SSJ : bleue figée à 90, jaune à 100 qui baisse).
- Retour : direct en forme normale ; la jauge normale reprend sa valeur et se recharge ; jauges des paliers vidées.
- `UsesKi` faux si la fiche a `paysWithHealth` (Piccolo) : ni coût, ni baisse, `IsDepleted` toujours faux.

## Mort du joueur (`OnDied` / `Death`)

- `StopAllCoroutines`, rayon relâché ; état `Death` (`d0`, 6 img/s, sans sortie ; `ssj_death` / `ssj3_death` finissent cheveux noirs) joué **pendant** le fondu `deathFadeDuration` 0,8 s.
- Destination : `respawnScene` `OtherWorld`, sous la porte vers `respawnDoorTarget` `Overworld` (`respawnDoorLink` vide), tourné vers le bas.
- Scène toujours rechargée (`SceneTransition.Go(..., reload: true)`) : PV / Ki pleins, forme normale.
- Ennemis arrêtés quand Goku est K.O.

## Vol (F, gratuit, `TakeOff` / `TryLand`)

- Passe au-dessus de tout ; seule limite : case sans tuile `Background`.
- Prefab : `flySpeed` 12, `flyingSortingLayer` foreground, `flyingSortingOrder` 50.
- Interdit en vol : attaque, technique, transfo, changement de niveau.
- `Level` = `HeightLevel.Air` (100) : intouchable, ennemis dessous, pas repéré (poursuite abandonnée).
- **Atterrissage** sur la case : refusé si un SolidObjects est sur ce niveau ou si la case est pleine au niveau d'arrivée.
- Niveau d'arrivée : tuile `Niveaux` > au-dessus d'un `Pont` → `bridgeLevel` 1 (si impossible, ex. rambarde : dessous) > **0**. Jamais le niveau du décollage.
- Niveau 1 = ponts + cases `Niveaux` seulement (un futur plateau demandera un marquage). Calque `Pont` trouvé par son nom.
- **Décollage bloqué** `flyCombatLockout` 15 s après tout coup infligé ou reçu (coups, toupie, Ki Blast via `Projectile.FiredByPlayer`, rayons, Genkidama, Big Bang, `Health.Damaged` du joueur ; pas les `Destructibles` ni les PV payés). Refus silencieux.
- Atterrir sur une porte la prend (`ArriveOnCell` : zénis puis porte, sortie dans le sens regardé).
- Retour forcé (Ki vide) : fait après l'atterrissage.
- Animation : état `Fly` (`fly_*` = planche `v0`, 4 img à 8 img/s, en boucle), lancé par `animator.Play` sans transition ; `ssj_fly_*` / `ssj3_fly_*` pour les formes.
- Effets du vol (sillage sur l'eau, traits de vent) : voir `docs/effets-visuels.md`.

## Pistes

- Vol : message / son si décollage refusé (proposé, non demandé).
- Rebords : saut.
- Téléportation.
