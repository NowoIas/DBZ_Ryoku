# Assets : sprites des persos, effets, ennemis, objets, UI

Règles d'import, de nommage et de renommage : `.claude/rules/unity-assets.md`.

- Origine : sprites de l'utilisateur (ancien jeu ou récents) ; génération par IA (`Unity_AssetGeneration_*`, PixelLab, pixelfx) autorisée.
- Tuiles et palettes : voir `docs/tilesets.md`. Procédures de l'éditeur : voir `docs/editeur.md`.

## Format des planches perso

Cases 32×32 ; **rangées : haut, bas, gauche, droite**. Nommage `<planche>_<direction>_<colonne>` (`m1_bas_0`), planches à 1 direction `<planche>_<n>`.

| Planche | Taille | Img / dir | Rôle |
|---|---|---|---|
| `m0` | 32×128 | 1 | attente |
| `m1` | 128×128 | 4 | marche |
| `m2` | 128×128 | 4 | course |
| `a1` | 128×128 | 4 | coup |
| `a2` | 128×128 | 4 | critique |
| `s1` | 64×128 | 2 | Ki Blast |
| `s2` | 160×128 | 5 | rayon E (3 charge + 2 tir alternés) ; varie par perso |
| `s3` | variable | — | technique R |
| `v0` | 128×128 | 4 | vol |
| `d0` | 96×32 | 3 (1 dir) | mort `d0_0…2` |
| `tr1` | 64×512 | 8 (1 dir) | transformation vers la forme suivante (rangée dans la forme de départ) |
| `tr0` | 64×256 | 4 (1 dir) | retour en normal (dans chaque forme transformée) |
| `tr2` | — | 15 (1 dir) | danse de fusion (Goku, Vegeta, Goten) |

- `tr0` / `tr1` : cases 64×64, pivot (0.5, 0.25).

## Planches par perso

Dossier `Sprites/Characters/<Perso>/<Forme>/`. Par défaut : planches de l'utilisateur, couleur de fond convertie en vraie transparence, réglages + découpage copiés de l'équivalent. Aucune planche commune aux formes (`<Perso>/`).

| Perso | Formes | Particularités |
|---|---|---|
| Goku | `Normal`, `SSJ`, `SSJ3`, `SSJ4` | `SSJ4` : planche regroupée de l'utilisateur (disposition de `normal_used.txt`, fond (90,90,120)) découpée aux tailles de `SSJ3`, réglages + découpage copiés de `SSJ3` ; `SSJ4/d0_1…2` = images de Goku normal (cheveux noirs, voulu) ; `SSJ3/tr0` / `SSJ3/tr1` (SSJ3 → SSJ4) faites par l'utilisateur ; `SSJ3/tr1` = **96×576, 9 img de 96×64**, voir `docs/personnages.md` ; `s2` SSJ4 sans départ du rayon ; `s3` Genkidama 32×128 (`s3_<dir>_0`) ; `Normal/tr1` et `SSJ/tr1` 8 img (répétitions dessinées, `spriteID` `tr1_0…5` gardés) ; `s2` SSJ / SSJ3 5 col. ✅ ; `Normal/tr2` fusion → Gogeta, 15 img ; `Normal/menu_idle` animation du menu, voir `docs/ui.md` |
| Vegeta | `Normal`, `SSJ`, `SSJ2` | fond beige (244,235,177) retiré ; `v0` refaite (ex-`Sprites/v.png`) ; `s3` Big Bang 64×128, 2 img/dir, pivot centré ; `SSJ/tr1` → SSJ2 ; `SSJ2` sans `tr1` ; `Normal/tr2` fusion → Gogeta, 15 img |
| Piccolo | `Normal`, `Noweight` | fond vert (71,255,187) ; `s2` toupie 192×128, 6 img/dir, pivot centré ; `s3` Makankosappo 96×128 (0 charge, 1-2 tir) ; `tr1` / `tr0` 64×256, 4 img |
| Gohan | `Normal`, `SSJ`, `SSJ2` | `SSJ/tr0` fond beige converti, retouché ; `SSJ/tr1` → SSJ2 ; `s2` retouchée ✅ |
| GohanAdo | `Normal`, `SSJ`, `Sayaman` | fond vert (71,255,187) ; `SSJ/tr1` → Sayaman ; `Sayaman/tr0` **64×512, 8 img** (découpage de `Gohan/Normal/tr1` renommé) |
| GohanUlt | `Normal` | copie de `GohanAdo/Normal` ; pas de transformation |
| Trunks | `Normal`, `SSJ`, `SSJ2` | `SSJ/tr1` → SSJ2 (cases 64×64, pivot (0.5, 0.25), `spriteID` gardés) ; `Normal/s2c` épée critique, même format que `s2`, `s2c_<dir>_<col>` ; `s2` épée **256×256, cases 64×64, 4 img/dir, pivot (0.5, 0.25)** ; `s3` Burning Blast 64×128, 2 img/dir |
| TrunksChild | `Normal`, `SSJ` | **pas de `s2`** (voulu) |
| Vegeto | `Normal`, `SSJ` | `s2` toupie 256×128, **8 img/dir** ; `s3` Banshee 160×128, 5 img/dir (0-2 charge, 3-4 tir) ; `SSJ/m2`, `v0` retouchées ; `SSJ/d0`, `SSJ/tr0` |
| Gogeta | `Normal`, `SSJ`, `SSJ4`, `Blue` | `Normal` = mêmes silhouettes que `SSJ`, cheveux noirs ; `SSJ4` : planches faites à partir du `m0` SSJ4 + mouvements SSJ, mêmes tailles que `SSJ/`, réglages + découpage copiés ; `Normal/tr1` 8 img ; `SSJ/tr1` → SSJ4 8 img (découpage de `Normal/tr1`) ; `SSJ/tr0` 4 img ; `Blue` : planche SSJ regroupée, recolorée par l'utilisateur, redécoupée ; `Blue/tr0` → normal 4 img ; `SSJ4/tr1` → Blue **64×640, 10 img** `tr1_0…9` (`spriteID` 0-7 gardés ; ancienne planche dans `.claude/sauvegardes/2026-12-07_gogeta_blue_tr1/`) ; `s3` poing 128×128, 4 img/dir ; copies des anciennes séparations `tr0goku` / `tr0vegeta` dans `.claude/sauvegardes/2026-12-03_separation_gogeta/` |
| Gotenks | `Normal`, `SSJ`, `SSJ3` | `s2` = copie de `s1` (voulu) ; `s3` 192×32, 6 img de face `s3_0…5` (crache le fantôme) ; `SSJ/tr1` → SSJ3 ; copie de l'ancienne séparation `tr0goten` dans `.claude/sauvegardes/2026-12-03_separation_gotenks/` |
| Ghost | `Normal`, `SSJ`, `SSJ3` | `m0`, `m1` seuls ; `SSJ` = copie exacte de `Normal` (voulu) |
| Goten | `Normal`, `SSJ` | `s2` 5 img sans départ du rayon ; `s3` poing 128×128, 4 img/dir ; `Normal/tr2` / `SSJ/tr2` fusion → Gotenks (SSJ), 15 img |

## Effets (`Sprites/Effects/`)

Rayons dessinés vers la droite et tournés par code, sauf mention « non tourné ».

### Techniques des persos

| Planche | Format | Images |
|---|---|---|
| `sa1` (Ki Blast) | 128×128 | 4 img/dir `sa1_<dir>_<col>` |
| `impact_ki_blast` | colonne 32×32 | 4 = directions haut, bas, gauche, droite (une seule affichée, pas d'animation) |
| `ki_blast_trail` | 544×72 = 3 variantes × 17 img 32×24 | sillage au sol du Ki Blast, voir `docs/combat.md` |
| `ki_blast_glow` | 14×5, Single | lueur sous la boule du Ki Blast |
| `genkidama` | 128×32 | 4 de charge |
| `genkidama_charge` | 128×32 | 4 en boucle |
| `genkidama_target` | 16×16 | 1 (demi-case centrée) |
| `impact_genkidama` | 384×64 | 6 de 64×64, gauche → droite, pivot centré, fond (52,188,136) retiré, taille réelle |
| `masenko` / `masenko_charge` / `masenko_impact` | comme Genkidama | 4 / 4 / 6 (384×64) |
| `kamehameha` | 16×256 | 8 de 16×32 : 0-1 départ, 2-3 impact, 4-5 rayon, 6-7 bout libre |
| `banshee` | 16×256 | 8, mêmes rôles que `kamehameha` |
| `makenkosapo` | 16×192 | 6 : 0-1 départ, 2-3 impact, 4-5 rayon |
| `final_flash` | 32×64 | `_0` départ, `_1` rayon |
| `final_flash_impact` | 128×80, cases 32×80, pivot centré | `_0…3` impact en boucle (bulbe blanc + pointes + gouttes, 4 couleurs du rayon + cœur (255,255,240)) ; bande du rayon = lignes 24-55, raccord pixel pour pixel avec `final_flash_1` ; effet `C:/Users/datat/pixelfx/src/fx/impacts/beam-impact.js` (`style` a / b / c), `node tools/render.mjs impacts/beam-impact --sheet` |
| `big_bang` | 640×64 | 10 de 64×64 : 7 chargement + 3 boucle |
| `big_bang_impact_multi` | 1792×1200, 42 img 224×200, 8 col. | explosion du Big Bang sur plusieurs cibles (pixelfx `plasma-explosion` recoloré, avec lueur), voir `docs/personnages.md` (Vegeta) |
| `big_bang_impact_single` | 1728×544, 25 img 216×136, 8 col. | explosion du Big Bang sur une seule cible (pixelfx `crit-hit` recoloré, avec lueur) |
| `big_bang_trail_centre` / `_haut` / `_bas` | 2016×144 / 1008×144, cases 48×48, 3 variantes en rangées, pivot centré | trace au sol du Big Bang (centre = trace brûlée fine, côtés = poussière), dessinée vers la droite (pixelfx `impacts/bigbang-trail-tile`) |
| `burning_blast` | 128×32 | 4, pivot centré, **non tourné** |
| `burning_blast_impact` | 64×32 | 2 |
| `vegeto_spin_blade` | 64×128 | `_0` haut-droite, `_1` droite ; 64×64, pivot = poignée au centre de Vegeto |
| `big_bang_kamehameha_launch` | 128×256, cases 64×64 | rangées haut / bas / gauche / droite, 2 alternées `_<dir>_0/1`, **non tourné** |
| `big_bang_kamehameha_beam` | 16×192 | 0-1 impact, 2-3 rayon, 4-5 bout |
| `dragon_fist_beam` | 32×128 | 1 boule / dir : 0 haut, 1 bas, 2 droite, 3 gauche ✅ |
| `dragon_fist_impact` | 256×128, cases 64×64 | colonnes bas, haut, droite, gauche ; ligne du haut `_<dir>_impact`, du bas `_<dir>_approche` |
| `volleyball_beam` | 40×96 | 3 de 40×32, de plus en plus longues |
| `volleyball_lock` | 32×32 | ennemi en ballon |
| `volleyball_lock_anim` | 128×33, cases 32×33 | ennemi en ballon, 4 images en boucle, trait noir dessous ; pivot à 17 px du bas (ballon à la même place que `volleyball_lock`) |
| `Enemies/Common/Bomber/Vert/Bomber`, `Blanc/MadBomber`, `Orange/Grenadier`, chacun avec `s1` | 224×128, 128×128 | disposition du TigerBandit orange (voir `docs/ennemis.md`) |
| `Enemies/Common/Criminal/Criminal`, `Hooligan`, `Rapscallion` | 224×128 | disposition de l'Alligator (voir `docs/ennemis.md`) |
| `Enemies/Common/Cyborg/Cyborg`, `HyperCyborg` | 224×128 | disposition de l'Alligator (voir `docs/ennemis.md`) |
| `Enemies/Common/Fighter/Fighter`, `Fighter1`, `Fighter2`, `Fighter3` | 224×128 | disposition de l'Alligator (voir `docs/ennemis.md`) |
| `Enemies/Common/MajinFighter/MajinFighter`, `EliteinFighter`, `SuperjinFighter` | 224×128 | disposition de l'Alligator (voir `docs/ennemis.md`) |
| `Enemies/Common/CursedOne/CursedOne`, `Mummy`, `Pharaoh` | 224×128 | 7 col. × 4 dir. 32×32 ; rangées de `CursedOne` : bas, gauche, droite, haut (voir `docs/ennemis.md`) |
| `Enemies/Common/CursedOne/p1` | 48×8 | bandelette, 3 images 16×8 |
| `Enemies/Common/Samurai/Samurai`, `Ronin`, `Shogun` | 224×128 | disposition de l'Alligator (voir `docs/ennemis.md`) |
| `Enemies/Common/Skeleton/Skeleton`, `Bones`, `Lich` | 224×128 | disposition de l'Alligator (voir `docs/ennemis.md`) |
| `Enemies/Common/Thug/Thug`, `Brute`, `Bruiser` | 448×256 | 7 col. × 4 dir. 64×64 ; rangées bas, haut, gauche, droite (miroir ajouté) (voir `docs/ennemis.md`) |
| `Enemies/Common/Vampire/Vampire`, `Nosferatu`, `Vlad` | 224×128 | disposition de l'Alligator (voir `docs/ennemis.md`) |
| `Enemies/Common/Zombie/Zombie`, `Ghoul`, `LivingDead` | 224×128 | disposition de l'Alligator (voir `docs/ennemis.md`) |
| `Enemies/Common/Worm/tete`, `corps`, `bout` (idem `Worm/SandWorm/`) | 64×16, 32×16, 24×12 | tête : bas, haut, gauche, droite (16×16) ; corps (16×16) et bout (12×12) : droite / gauche, haut / bas |
| `Enemies/Common/Phantom/Phantom/Phantom`, `Ghost/Ghost`, `Poltergeist/Poltergeist`, chacun avec `apparition` (224×32, 7 images) | 160×128 | 5 col. × 4 dir. 32×32 : mouvement 0-2, coup 3-4 ; rangées de `Phantom` : bas, gauche, droite, haut (voir `docs/ennemis.md`) |
| `Enemies/Common/Ninja/ShadowWarrior/ShadowWarrior`, `Shinobi/Shinobi`, `NinjaBoss/NinjaBoss`, chacun avec `s1` (lancer, 64×128) | 224×128 | disposition du Ninja (voir `docs/ennemis.md`) |
| `Enemies/Common/Tank/Tank`, `Tank1`, `Tank2` ; `Tank/p1` commun | 448×256 ; 16×16 | disposition du Destroyer, col. 5-6 = tir ; obus vers la gauche (voir `docs/ennemis.md`) |
| `Enemies/Common/MetalHulk/MetalHulk`, `MetalHulk2`, `MetalHulk3` | 448×256 | 7 col. × 4 dir. 64×64 (attente, marche 1-4, coup 5-6), ombre ajoutée (voir `docs/ennemis.md`) |
| `Enemies/Common/FriezaSoldier/FriezaSoldier`, `FriezaEliteSoldier` | 256×128 | 8 col. × 4 dir. 32×32 (attente, marche 1-4, tir 5-7) |
| `Enemies/Common/FriezaSoldier/FriezaScout`, `HeavyFriezaSoldier` | 224×128 | 7 col. × 4 dir. 32×32 (attente, marche 1-4, coup 5-6) |
| `Enemies/Common/BioMech/BioMech`, `SuperBioMech`, `UltraBioMech` ; `BioMech/p1` commun | 576×256 ; 160×128 | 9 col. 64×64 (attente, marche 1-4, coup 5-6, pince 7-8) ; pince et chaîne 32×32 (voir `docs/ennemis.md`) |
| `Enemies/Common/Mercenary/Mercenary`, `Marauder`, `Hessian` | 288×128 | 9 col. × 4 dir. 32×32 (disposition du Henchman) |
| `Enemies/Common/MajinShieldSoldier/Violet/MajinShieldSoldier`, `Bleu/EliteShieldSoldier`, `Orange/SuperShieldSoldier`, chacun avec `s1` (forme bouclier) | 256×128 | 8 col. 32×32 : attente, marche 1-4, tir 5-7 (voir `docs/ennemis.md`) |
| `Enemies/Common/Mechanoid/Gris/Mechanoid`, `Rouge/GrandMechanoid`, `Orange/PowerMechanoid`, chacun avec `s1` (boule) | 224×128, 320×128 | disposition de l'Alligator ; `s1` : transformation 0-2, attente 3, roulement 4-7, coup 8-9 (voir `docs/ennemis.md`) |
| `Enemies/Common/Gunman/Marron/Gunman`, `Bleu/Assassin`, `Gris/Sniper`, chacun avec `s1` ; `Gunman/p1` commun | 224×128, 96×128 ; 48×8 | disposition de l'Alligator, tir en 3 images, balle vers la gauche (voir `docs/ennemis.md`) |
| `Enemies/Common/LaserTurret/Bleu/LaserTurret`, `Orange/Atomizer`, chacun avec `apparition` | 96×128, 96×32 | tourelles, rangées haut / bas / gauche / droite (voir `docs/ennemis.md`) |
| `sword_impact` | 128×32, 4 img 32×32, fond (71,255,187) → transparent, pivot centré | étincelle des coups d'épée de Trunks (diagonale) |

### Duel de rayons

| Planche | Format | Images |
|---|---|---|
| `beam_clash_ball` / `beam_clash_orb_medium` / `beam_clash_orb_small` | 48×48 / 13×13 / 6×6, Single, fond noir → transparent, pivot centré (13×13 : (6,6), au pixel), **Read/Write coché** (teintes par rayon) | boule du duel (bande horizontale, tournée de 90° en duel haut / bas) et petites boules aspirées ; couleurs du Kamehameha |
| `beam_clash_star` | 256×128, 2 img 128×128, pivot centré | étoile pâle semi-transparente derrière le duel, en alternance |
| `impact_beam` | 128×64, noir (couleur transparente du PNG) → vraie transparence | `_0` boule 48×48, `_1` 56×56, pivot centré ; ancienne boule du duel, gardée, plus branchée |

Fonctionnement du duel : voir `docs/combat.md`.

### Transformations et fusion

| Planche | Format | Images |
|---|---|---|
| `Transformations/goku_ssj3_eclairs_back` / `_front`, `vegeta_ssj2_eclairs_back` / `_front` | 1024×336, 19 img 128×112 (8 col.), pivot (0,5 ; 20/112) = pieds, **12 img/s** | éclairs **or** (à l'essai) de SSJ → SSJ3 / SSJ2 (pixelfx `lightning/electrified`, sans le contour du corps, joués sur les images `SSJ/tr1`) ; versions bleu-blanc dans `.claude/sauvegardes/2026-12-03_eclairs_bleus/` |
| `Transformations/goku_ssj4_lune` | 2048×2826, 86 img (9 vides) rognées et rangées serrées, pivot = pieds de chaque image, Full Rect, 30 img/s | rayon de lune de SSJ3 → SSJ4 de Goku (voile noir, lune, rayon), entièrement derrière le perso ✅ |
| `Transformations/goku_ssj4_eclair` | 2048×1195, 74 img rognées (jusqu'à 240×264), pivot = pieds de chaque image, Full Rect, 30 img/s | ancien coup de foudre rouge de SSJ3 → SSJ4 (pixelfx `lightning/ssj4-strike`, `flash` / `cracks` / `sigil` à faux, `lead` 0,067) ; gardé, plus branché |
| `Transformations/goku_ssj4_cratere` | 256×144, 72 img 32×16, pivot centré, 30 img/s | petit cratère rouge (rougeoie, braises, s'efface par grains) ; plus branché sur Goku, utilisé par la bombe du TigerBandit (voir `docs/ennemis.md`) |
| `Transformations/gogeta_blue_eclair_back` / `_front` | 2048×984 / 2048×998, 86 cases (vides = `null`), rognées, pivot = point d'impact (pieds), Full Rect, 30 img/s | coup de foudre bleu de SSJ4 → Blue de Gogeta (pixelfx `lightning/ssj4-strike` en bleu, sans flash / fissures / cercle, `lead` 0,067, voile 50 %), calque derrière / devant le perso ; voile recentré, ancienne planche dans `.claude/sauvegardes/2026-12-17_voile_gogeta_blue/` ⏳ |
| `Transformations/gogeta_blue_cratere` | 256×160, 73 img 32×16, pivot centré, 30 img/s | cratère bleu laissé par l'éclair Blue de Gogeta |
| `Transformations/form_sparks_or` | 48×288, cases 24×24, 12 variantes × 2 étapes `form_sparks_or_<v>_<0 vif / 1 pâle>`, pivot centré | petits éclairs permanents des formes SSJ3 (Goku) / SSJ2 (Vegeta) (pixelfx `crackle` de `lightning/_lib.js`, palette or) |
| `Fusion/fusion_gogeta_back` / `_front` | 1296×1560, 74 img 162×156 (8 col.), pivot (0,5 ; 32/156) = pieds, Full Rect, 30 img/s | arrivée de Gogeta par fusion (pixelfx `arcane/blink-in` doré + `ui/level-up` sans texte, silhouette `Gogeta/Normal/m0_bas`), calque derrière / devant |
| `Fusion/fusion_gotenks_back` / `_front`, `fusion_gotenks_ssj_back` / `_front` | même format que Gogeta | arrivée de Gotenks normal / SSJ |
| `Fusion/defusion_goku_*`, `defusion_vegeta_*`, `defusion_goten_*` (`_back` / `_front`) | 1536×800, 40 img 192×160, 8 col., pivot (0,5 ; 0,2) = pieds, 30 img/s | défusion en blink inversé |

Branchement (`transformLightnings`, `formSparks`, `fusionArrivals`, `separationArrival`) : voir `docs/personnages.md`.

### Monde, sol et explosions

| Planche | Format | Images |
|---|---|---|
| `footprints` | 48×256, cases 8×8 | traces de pas dans la neige : 4 dir × 8 empreintes × 6 étapes d'effacement, **non tourné** ; `footprints_sable` / `footprints_sable_fonce` = recolorées pour le sable ; voir `docs/monde.md` |
| `transfo_cailloux` | 64×28, fond vert retiré, **Read/Write coché** (ombres séparées par code) | `_eclat_0…3` 16×12 (rangée du haut), `_rocher_0…3` 16×16 (0 au sol, 1-2 en l'air, 3 retombé) ; pivot bas-centre ; ombre = couleur exacte (25,25,25) |
| `destructible_explo` | 128×32, fond blanc (couleur transparente du PNG) → vraie transparence | `_0…3` 32×32 (mêmes étapes que les explosions d'ennemis), couleur sable, pivot centré ; prefab `Prefabs/DestructibleExplosion` |
| `boss_explo` / `enemy_explo` | 128×32, gris (70,70,70) (couleur transparente du PNG) → vraie transparence | `_0…3` 32×32 (petit éclat, grosse boule, anneau, débris), pivot centré ; jaune = boss, gris = ennemis classiques ; prefabs `Prefabs/Common/Enemies/BossExplosion` / `EnemyExplosion` (`OneShotEffect` **12 img/s** = 0,33 s) ✅ |

## Ennemis

Planches des autres ennemis et boss : voir `docs/ennemis.md`.

- `Sprites/Enemies/dummy.png` : punching-ball, mode Single.

### Freezer (`Sprites/Enemies/Bosses/Freezer/`)

- 4 formes : dossiers `<Forme>/` dans `Sprites/Enemies/Bosses/Freezer/` et `Animation/Enemies/Bosses/Freezer/` (`Forme1`, `Forme2`, `Forme3`, `Finale`) ; `p1` / `p2` à la racine (communs).
- Par forme : `freezer.png` (9 col. × 4 rangées), `s1.png`, `tr1.png` (transformation vers la forme suivante, de face, rangée dans la forme de départ), `badge_freezer.png` 31×33 (Single) ; `d0.png` dans `Finale/` seule.
- `freezer.png` : 288×128 (cases 32×32, pivot centré) ; **Forme2 en 576×256, cases 64×64, pivot (0.5, 0.25)** ; col. 0 attente, 1-4 marche, 5-6 coups, 7-8 tir ; `freezer_<dir>_<col>` ; droite = miroir de gauche ; fond (52,188,136) retiré.
- `s1.png` : 64×128, pose du rayon, 2 img/dir `s1_<dir>_<col>` (rangées haut, bas, gauche, droite), pivot centré (Forme2 : 64×64, pivot (0.5, 0.25)).
- `tr1.png` : 64×320 = 5 img `tr1_0…4` 64×64, pivot (0.5, 0.25), fond = couleur transparente du PNG (lue par Unity).
- `Finale/d0.png` : `d0_0…2` 32×32, pivot centré.
- `p1.png` : 32×128, boule qui grossit `p1_0…3`, fond vert (0,255,0) retiré, pivot centré.
- `p2.png` : 40×96, rayon fin qui s'allonge `p2_0…2` (40×32), dessiné vers la droite, pivot = bout du trait (x 0,2 / 0,6 / 1).
- Clips : `Animation/Enemies/Bosses/Freezer/<Forme>/freezer_forme1_*` (`…forme2`, `…forme3` ; 24 par forme, copies de la Finale, même rythme) + `FreezerForme1…3.overrideController` ; la Finale utilise `Freezer.controller` (base de tous les ennemis). ✅

### Cell (`Sprites/Enemies/Bosses/Cell/`)

- `Cell.png` : 576×256, cases **64×64**, colonnes de Freezer, `cell_<dir>_<col>`, pivot (0.5, 0.25).
- `s1.png` : Kamehameha 192×256, cases 64×64, 3 img/dir `s1_<dir>_<col>` (0 charge, 1-2 tir alternés), fond vert (71,255,187) retiré, pivot (0.5, 0.25).
- `d0.png` : mort, 192×64 = 3 img 64×64 `d0_0…2`, fond vert (71,255,187) → transparent, pivot (0.5, 0.25).
- `stase.png` : animation de stase, voir `docs/ennemis.md`.

### Cell Jr (`Sprites/Enemies/Common/CellJr/`)

- `CellJr.png` : 224×128, **7 col.** × 4 rangées 32×32 (haut, bas, gauche, droite) : col. 0 attente, 1-4 marche, 5-6 coups ; **pas de tir** (voulu) ; droite = miroir de gauche ; fond (71,255,187) (couleur transparente du PNG) → vraie transparence ; `celljr_<dir>_<col>`, pivot centré.

### Raditz (`Sprites/Enemies/Bosses/Radditz/`)

- Dossier écrit avec 2 « d » (choix de l'utilisateur), sprites en `raditz_…`.
- `Radditz.png` : 288×128, disposition de Freezer (droite dessinée), `raditz_<dir>_<col>`.
- `s1.png` : toupie 256×128, 8 img/dir `s1_<dir>_<col>` : chaque rangée part de sa direction puis **tourne de 45° par image dans le sens inverse des aiguilles d'une montre**.
- `p1.png` : 256×32, 8 boules `p1_0…7` = directions bas, bas-droite, droite, haut-droite, haut, haut-gauche, gauche, bas-gauche.
- Fond vert (0,255,0) retiré ; pivot centré.

## Objets

- `Sprites/Items/zenis.png` : 128×128, fond violet retiré ; rangées haut → bas : grosse argentée (5), petite argentée (1), grosse dorée (10), petite dorée (2) ; 4 img ; `zenis_<valeur>_<img>`.
- `Sprites/Items/butin_ombre.png` (10×3, ombre des zénis, bords 1 px étirables) et `butin_lueur.png` (3 × 32×32, blanche, teintée par le jeu) : dessinées par `.claude/sauvegardes/2026-12-30_butin/dessin.py`.
- `Sprites/Collisions/` : `collision_*`, `niveau_0` / `niveau_1` (éditeur seul, cachés en jeu).

## UI (`Sprites/UI/`)

Sprites UI en mode Single. Images du menu, de la barre de raccourcis, de l'horloge, du chat et des polices : voir `docs/ui.md`.

- `ui_frame` : cadre 239×64 (portrait penché, cases, barres PV / Ki / XP, fond sombre des barres compris) ; en jeu, `Frame` affiche sa copie `ui_frame_hud` (fond plus transparent), voir `docs/ui.md`.
- `hp_fill` 150×4 / `ki_fill` 153×4 : 5 bandes en biseau foncé → clair.
- `ki_fill_1…4` 153×4 : `ki_fill` recolorée (jaune, orange, rouge, bleu ciel), jauges des paliers de transformation.
- Anciens `*_frame` / `*_back` : inutilisés, gardés.
- `stun_icon`, `bleed_icon`, `burn_icon` : 10×11, pivot bas-gauche ; coins (124,144,159) de bleed / burn rendus transparents.
- `bleed_anim` / `burn_anim` : 40×11 = 4 img de 10×11 `<planche>_0…3`, pivot bas-gauche (goutte → flaque / flammes) : icônes animées des états.

### Chiffres

Pivot bas-gauche.

| Planche | Usage | Format |
|---|---|---|
| `damage_digits` | dégâts | 70×8, rouges contour noir ; 6×8 (`1` : 5×8), x = 0, 7, 13, 20, 27… 62 |
| `critical_digits` | critiques | même planche, orange |
| `heal_digits` | soins | copie, (255,0,0) → (0,220,0) ; retouchable |
| `ui_digits` | compteurs (pauses des compétences) | 50×8, 5×8 blancs ombre noire, cases régulières ; + `ui_digits_dot` (2×8), `ui_digits_slash` (5×8) |
| `timer_digits` | ancien chrono de fusion | 52×8, `ui_digits` en (230,0,0) + `_colon` 2×8 ; plus utilisée (chrono en police `font1`, voir `docs/ui.md`) |

Autres chiffres (`player_damage_digits`, `blocked_digits`, `ki_loss_digits`) : voir `docs/combat.md`.

## Essai gardé

- `Sprites/test_shadows.png` : essai à garder, inutilisé (SSJ3 4×4 détourée + ombres aux pieds) ; import par défaut, non découpé.
