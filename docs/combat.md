# Combat : systèmes communs

Scripts de base du combat (`Scripts/Combat/`, namespace `DBZ.Combat`) et effets subis par le joueur partagés entre plusieurs ennemis. Techniques (rayons, Genkidama, projectiles) : voir `docs/techniques.md`. Ennemis et boss qui utilisent ces systèmes : voir `docs/ennemis.md`.

## Scripts de base

| Script | Rôle |
|---|---|
| `Health` | `TakeDamage(montant, isCritical = false)` ; événements `Damaged(montant, isCritical)`, `Died`, `Healed` ; `Heal` renvoie les PV rendus (0 si plein) ; `SetCurrent`, `CanSpend`, `TrySpend` ; `Revive` (remet des PV à un mort, chiffre vert) ; `isAlly` ; `startHealthRatio` ; `beamAimPixels` (point visé par les rayons, voir `docs/techniques.md`) |
| `PlayerCombat` (statique) | `RegisterFight`, `SecondsSinceFight`, `Hit(cible, dégâts)` = `TakeDamage` + combat si cible en vie |
| `TrainingDummy` | clignote rouge, log dégâts / K.O. ; recentré sur sa case au `Awake` (comme joueur et ennemis) ✅ ; lâche un objet d'essai à chaque K.O. (`ItemDrop`, voir `docs/monde.md`) 🧪 |
| `HitFlash` | rouge 0,1 s à chaque `Damaged` (Goku, ennemis) |
| `DisappearOnDeath` | gère le K.O. : destruction, animation de mort, explosions, mort en pierre, réapparition (détail ci-dessous) |
| `DamagePopupSpawner` | sur tout `Health` ; `DamagePopup` à `offset` (0, 0.5) + décalage horizontal aléatoire |
| `DamagePopup` | chiffres de dégâts (détail ci-dessous) ✅ |
| `OneShotEffect` | défile ses sprites une fois (`framesPerSecond`) puis se détruit ; mode une image par direction (détail ci-dessous) |
| `StatusEffects` | états temporaires avec icône (détail ci-dessous) |
| `AfterimageFade` (`Scripts/Enemies/`) | fondu autonome des images rémanentes (détail ci-dessous) ✅ |

- Chiffre de dégâts = **PV réellement retirés** : un coup fatal affiche les PV qu'il restait (règle commune à tous les `Health`).

- `Health.DamageTakenMultiplier` (1 par défaut) : dégâts reçus × cette valeur ; utilisé par `ShieldForm` (MajinShieldSoldier, Mechanoid, voir `docs/ennemis.md`).

## `DisappearOnDeath`

- Sans `respawn` : objet détruit au K.O.
- **Animation de mort** si `deathFrames` remplies : collisions coupées, Animator et composants `DBZ.Enemies` (sauf `Boss`) arrêtés, images à `deathFramesPerSecond` 6 (comme les persos), dernière gardée `lyingDuration` 0,5 s, puis détruit.
- **Explosions** si `explosionPrefab` rempli : `explosionCount` explosions toutes les `explosionInterval`, la 1re au centre (`explosionCenterPixels`), les suivantes au hasard à ±`explosionSpreadPixels` (au pixel, à `explosionMinGapPixels` l'une de l'autre si possible), devant l'objet (ordre +1, +1 par explosion). ⏳
  - Sans animation de mort : objet caché après `hideDelay` 0,083 s (2e image = grosse boule), détruit après la dernière lancée.
  - Avec animation de mort : explosions pendant l'animation **et** le temps couché.
  - Explosions jaunes (boss) ou grises (ennemis classiques) ; réglages de chaque ennemi : voir `docs/ennemis.md`.

| Ennemi | Explosions | Intervalle | Centre | Écart max | Écart mini |
|---|---|---|---|---|---|
| Cell | 5 jaunes | 0,167 s | (0,16) | ±16 px | 12 px (finies avec lui, ≈ 1 s) |
| Raditz / Freezer | 3 jaunes | 0,1 s | — | ±8 px | 6 px (≈ 0,53 s) |
| Cell Jr | 1 grise | — | centre | — | — |

- **Mort en pierre** : `stoneMaterial` (+ `stoneDuration` 0,6 s, `stoneHoldDuration` 0,5 s, `stoneShatter`) : `d0`, pierre qui monte, figé, éclate, détruit, sans explosions (Dabura). Voir Pétrification.
- **Mort remplacée** : interface `IDeathOverride` (dans `DisappearOnDeath.cs`) + `ContinueDeath(skipAnimation)` : un composant prend la main sur la mort puis la relance (Kid Buu, voir `docs/ennemis.md`).
- Avec `respawn` (punching-ball, 1 s) : sprites + colliders coupés puis retour à pleins PV (case libre non vérifiée).
- Barre de vie du boss pendant la mort : voir `docs/ui.md`.

## Chiffres (`DamagePopup`, `DamagePopupSpawner`)

- `DamagePopup` : `damage_digits` ; critique `criticalDigitSprites` (monte plus haut) ; soins `healDigitSprites` (verts) ; sans teinte (`normalColor` blanc) ; `digitSpacing` −1 + ordre `sortingOrder + i` (chiffres collés) ; 0,8 s ; au pixel ; calque `foreground` ✅
- Prefab `Player` : `DamagePopupSpawner.showDamage` coché : dégâts reçus par Goku en chiffres **blancs** `player_damage_digits` (copie de `damage_digits`, rouge → blanc, sprites `player_damage_digits_N`) ; champ `damageDigitSprites` (vide = chiffres du `DamagePopup`) ; PV payés (Piccolo) : rien ⏳
- **Ki perdu** : `DamagePopupSpawner.kiLossDigitSprites` (vide = pas de chiffre) + `kiLossRaisePixels` 9 au-dessus du chiffre des PV ; planche violette `Sprites/UI/ki_loss_digits.png` (`damage_digits` avec (255,0,0) → (184,96,248), sprites `ki_loss_digits_N`), posée sur le prefab `Player` ; bleu réservé à un futur gain de Ki. 🧪

## `OneShotEffect`

- Défile `frames` à `framesPerSecond` puis se détruit ; `Play(images, vitesse)` pour lancer d'autres images par code.
- **`oneFramePerDirection`** : `frames` = haut, bas, gauche, droite ; une seule image (sens du tir donné par `SetDirection`, diagonale = axe dominant) pendant `displayDuration`, sans animation ; coché sur `KiBlastImpact` (0,1 s) ; ordre haut / bas / gauche / droite ✅.

## Alliés et soins

- Allié (`Health.isAlly`) : **jamais blessé par le joueur** (`PlayerCombat.Hit` l'ignore, pas un combat) ; arrête ses tirs (SolidObjects) ; blessable par les ennemis.
- Soins du Masenko : voir `docs/personnages.md` (Gohan).
- Toupie de Piccolo : soin = 50 % des dégâts infligés (voir `docs/personnages.md`).

## Cibles mortes (`HeightLevel`)

- `HeightLevel.IsDeadTarget` / `FirstTargetOnLevel` : les techniques du joueur **traversent les cibles à 0 PV** ; utilisés par `Projectile`, `KamehamehaBeam`, `BigBangBall`, `DragonFist` (cas d'un ennemi mort qui garde son collider, ex. Kid Buu). Reste de `HeightLevel` : voir `docs/monde.md`.

## `StatusEffects`

- Composant ajouté au 1er état (`StatusEffects.Of`) ; états par nom + durée + icône.
- Icônes : case au-dessus, coin bas-gauche, suivantes à droite (cumul possible) ; `PlaceIcons` part de la position réelle arrondie au pixel → les icônes glissent avec le perso pendant ses pas ✅ (validé le 23/12/2026)

### Dégâts répétés (`AddDamageOverTime(nom, durée, dégâts/tic, intervalle, icône, images)`)

| État | Source | Durée | Tic | Icône |
|---|---|---|---|---|
| `Bleed` (saignement) | épée de Trunks, `MeleeBleed` | 3 s | 0,5 s | `bleed_anim_0…3` (fixe : `bleed_icon`) |
| `Burn` (brûlure) | Burning Blast (`Projectile.burn*`) | 3 s | 0,5 s | `burn_anim_0…3` (fixe : `burn_icon`) |
| `Poison` (« poison ») | `MeleeBleed` en mode Poison (scorpions, serpents, zombies) | 5 s | 1 s | `poison_anim_0…3` 🧪 |

- Dégâts par tic : réglés par la source (voir `docs/personnages.md`, `docs/ennemis.md`).
- **Icône animée** : `images` remplies → image 0 à l'arrivée, +1 image à chaque tic, en boucle ; vides = icône fixe ✅
  - `CharacterData.bleedIconFrames` (Trunks), `Projectile.burnIconFrames` (`BurningBlast`).
  - `Sprites/UI/poison_anim.png` : 40×11, 4 img 10×11 (découpage de `bleed_anim`), `poison_anim_0…3`.
- Tics via `PlayerCombat.Hit` (chiffres ; compte comme combat → vol bloqué).
- Relancé = durée repartie, pas de cumul de dégâts ; ni alliés ni K.O. ; effacés à la mort.

### Verrouillage (`Lock`)

- `Lock` (état `stun`) : image `volleyball_lock`, animée si `lockFrames` est rempli (`LateUpdate`) ou perso figé sans ballon ; Animator coupé puis rendu ; relancé = durée repartie ; retiré à la mort ; `IsLocked` indépendant de l'image.
- Sources : Volleyball de Gotenks, poing étourdissant de Goten (voir `docs/personnages.md`).
- `EnemyController` verrouillé : inactif (attaque coupée, pas fini sur sa case, `Freeze`) ; reçoit les coups.

### Autres états affichés

- `stone` (pétrification) et `taser` (étourdissement) : icône `stun_icon`, voir plus bas.

## `MeleeLifeSteal` (`Scripts/Enemies/MeleeLifeSteal.cs`)
- Coup au corps à corps qui touche Goku → l'ennemi regagne `healPerHit` PV (chiffre vert, sans dépasser son maximum) ; Vampire 4, Nosferatu 6, Vlad 9. ✅
- Rien si le coup est esquivé, ou si Goku est K.O. ou invulnérable ; le saignement ne soigne pas (choix d'équilibrage).

## `MeleeBleed` (`Scripts/Enemies/MeleeBleed.cs`)

- Composant réutilisable sur un ennemi : à chaque coup au corps à corps qui touche Goku (événement `EnemyController.MeleeHitPlayer(santé)`), pose un état de dégâts répétés. ✅
- `effect` : Saignement (`StatusEffects.Bleed`, comme l'épée de Trunks) ou Poison (`StatusEffects.Poison`).
- `bleedDuration` 3 s, `bleedDamage` (par ennemi), `bleedInterval` 0,5 s ; icône `bleed_icon` / animée `bleed_anim_0…3` (poison : `poison_anim`, 5 s, 1 tic / s).
- Rien si Goku K.O. ou intouchable ; nouveau coup = durée relancée sans cumul.
- Utilisé par : Kuma Mercenary, Samurai / Ronin / Shogun, Vampire / Nosferatu / Vlad (saignement), scorpions, serpents, Zombie / Ghoul / LivingDead (poison) — voir `docs/ennemis.md`.

## Gel (`FrostSlow`)

- `Scripts/Combat/FrostSlow.cs`, ajouté tout seul à l'ennemi touché ; réglages dans le prefab du rayon (`KamehamehaBeam.frost`, durée 0 = ne gèle pas) ; seule la Banshee gèle. 🧪
- `duration` 2 s, `slow` 0,25, `immunity` 2 s : pas relancé pendant qu'il dure, puis 2 s sans nouveau gel, même rayon tenu.
- Ralentit la marche, les animations de l'Animator et les pauses entre attaques (`EnemyController`, `EnemySpecialAttack.Delay`, `Turret`), boss compris ; une attaque spéciale déjà lancée garde sa vitesse.
- Refusé : joueur, alliés, K.O., intouchable (stase).
- Visuel : teinte `Shaders/Frost.shader` + `Frost.mat` (`_Strength` 0,55), icône animée `Sprites/UI/frost_anim.png` (flocons de l'util.) ; cristaux aux pieds et neige retirés (choix util., 31/12/2026).

## K.O. et arrondi

- `Health.TakeDamage` : moins de 0,5 PV restant (affiché 0) = K.O. ; les seuils `MinHealth` des boss restent prioritaires. 🧪

## Pétrification (`Petrification`)

- `Scripts/Combat/Petrification.cs` sur le prefab `Player`, `TryPetrify(durée)` ; déclenché par `Projectile.petrifyDuration` (crachat de Dabura, 2 s). ✅
- Pierre qui monte des pieds à la tête (`spreadDuration` 0,15 s), Animator arrêté.
- `PlayerController.IsPetrified` (inclus dans `IsImmobilized`) : pas en cours fini, plus de décision, rayon E / R tenus coupés ; appuis mémorisés.
- Icône `stun_icon` (état `stone` de `StatusEffects`) ; **dégâts reçus normalement** ; pas de libération par les touches.
- Fin : la pierre éclate puis **immunité 1 s** ; mort : tout rendu.
- Shader `Assets/Shaders/Stone.shader` (« DBZ/Stone ») + `Shaders/Stone.mat` : luminosité → 4 gris, contours sombres, grain, fissures (Voronoï), front clair qui monte (`_StoneLine`, repère du monde), ombre noire gardée (cheveux noirs de Goku gardés noirs aussi).
- `StoneSkin` (classe simple) : pose / retire le matériau, `SetProgress`.
- `StoneShatter` : éclats `transfo_cailloux_eclat` + cailloux `rocher_1/3` en gris qui sautent et retombent ; Goku 6 + 3, Dabura 10 + 5.
- Mort en pierre d'un ennemi : voir `DisappearOnDeath`.

## Étourdissement (`Stun`)

- `Scripts/Combat/Stun.cs` sur le prefab `Player`, `TryStun(durée)` ; déclenché par le taser des Ladybug (0,6 / 0,8 / 1 s, voir `docs/ennemis.md`). 🧪
- `Scripts/Enemies/MeleeStun.cs` : étourdit à chaque coup au corps à corps qui touche (`stunDuration`) ; Cyborg 0,6 s, HyperCyborg 0,8 s ; rien si Goku est K.O. ou intouchable. ✅
- `Projectile.stunDuration` (0 = non) : tir qui étourdit Goku ; `stunSparks` décoché = figé + icône, sans étincelles (bandelettes de CursedOne, 0,8 / 1 / 1,2 s). ✅
- Animator gelé ; `PlayerController.IsStunned`.
- `PlayerController.IsImmobilized` = pierre ou étourdi : lu par la décision et les techniques tenues (appuis gardés, rayon / Genkidama coupés).
- `PlayerController.StartPull` / `StopPull` / `IsPulled` : Goku tiré de force case par case (pince du Bio Mech) ; `Stun.EndEarly` : étourdissement coupé avant la fin. 🧪
- Étincelles cyan / blanches dessinées par code sur le corps (enfant `StunSparks`, 4 traits redessinés 15 fois / s, ordre +1).
- Icône `stun_icon` (état `taser`) ; dégâts reçus normalement ; **immunité 1 s** ensuite ; refusé si pétrifié ; mort : tout rendu.

## Perte de Ki (`KiDrain`)

- `KiDrain.Hit(santé, dégâts, ratio)` (`Scripts/Combat/KiDrain.cs`) : Ki retiré = PV réellement perdus × ratio, sur la jauge de la forme en cours (`PlayerKi.Drain`, événement `Drained`). 🧪
- Jauge vide en forme transformée = retour en normal ; Piccolo (paie en PV) : rien.
- Champs `kiDrainRatio` sur `EnemyController` (coups + `HitPlayer`), `Projectile`, `KamehamehaBeam` (rayon ennemi) ; **1** sur Yakon, son Final Flash et les Mini Yakon.
- Chiffre violet du Ki perdu : voir Chiffres.

## Bonbon (`CandyCurse`)

- `Scripts/Combat/CandyCurse.cs` sur le prefab `Player` ; déclenché par un rayon ennemi avec `KamehamehaBeam.candyDuration` > 0 (`MajinBuuBeam` 4 s) : plus aucun dégât du rayon, le joueur touché devient bonbon, durée repartie tant qu'il est touché ; autres cibles : rien. ⏳
- Planches `Sprites/Effects/bonbon.png`, `bonbon2.png`, `bonbon3.png` (160×32 = 5 img 32×32 `<planche>_0…4`, mêmes images dans toutes les directions, pivot centré, fond (0,255,0) = couleur transparente du PNG) ; un bonbon tiré au hasard à chaque transformation (`frames` = n° 1, `otherCandies` = les autres) ; retouché en bonbon : garde le même. 🧪
- Image remplacée en `LateUpdate` (Animator continue dessous) : 5 images en boucle à `walkFramesPerSecond` 10 quand il avance, image 0 à l'arrêt ; sans icône (`icon` vide).
- Vitesse × `speedMultiplier` 0,45 (marche et course, ≈ 1,8 case/s ; lu par `PlayerController.Advance`).
- `PlayerController.IsCandy` : déplacement seul ; coups, Ki Blast, E, R, transfo, retour, vol, fusion, changement de perso bloqués ; appuis oubliés ; rayon E / R tenu coupé ; Genkidama en charge annulée ; retour forcé à Ki 0 et fin de fusion attendent la fin du bonbon ; petits éclairs de forme cachés ; dégâts reçus normalement.
- Fin : explosion d'ennemi (`poofFrames` = `enemy_explo_0…3`, grise, 12 img/s, centrée à (0,−2) px) ; bonbon gardé jusqu'à la grosse boule (`revealFrame` 1, ≈ 0,08 s) puis perso montré dessous ; immunité `immunityDuration` 1 s ; mort : rendu aussitôt.
- `Swallow()` : bonbon mangé par Majin Buu (voir `docs/ennemis.md`).

## Images rémanentes (`AfterimageFade`)

- `Scripts/Enemies/AfterimageFade.cs`, posé sur chaque copie par `AfterimageFade.Spawn` : fondu autonome puis destruction, même si l'ennemi meurt pendant son attaque. ✅
- Utilisé par `HawkDive` (faucon, ptérodactyles) et `ChargeDash` (Cell semi-parfait).
