# Mémo de l'éditeur Unity

Procédures pour peindre la carte et poser les objets. Planches et palettes : voir `docs/tilesets.md`.

## Tâches courantes

| Tâche | Procédure |
|---|---|
| Effacer des tuiles | *Window > 2D > Tile Palette* → **Active Tilemap** ; gomme **D**, Shift+**B**, Shift+**U** (zone) ; Ctrl+Z |
| Collisions | palette **CollisionsPalette**, Active Tilemap **CollisionsSol** ; en haut : plein + murs ; à droite, bloc **jaune** rangé pareil : **eau** (marche / atterrissage bloqués, techniques passent) + murs, coins dessous (côtés bloqués à pied seulement) ; au milieu : coins ; en bas : sens uniques (flèche = sortie) ; bloc de l'eau : colonnes 6-10, rangées 1-2 ; le carré `eau` n'a pas de vagues dessinées |
| Bug d'affichage de la palette | après un Play, murs / sens uniques invisibles dans la palette (ils se peignent quand même) → changer de palette puis revenir ; le fond pâle alpha 45 n'y change rien |
| Niveaux | collisions hautes sur **CollisionsHaut** (bleu) ; changements de niveau sur **Niveaux** (tuiles 0 / 1, rangée du bas) ; cacher un calque : œil de la Hierarchy |
| Porte | glisser `Prefabs/Common/Door` sur une case libre → `Target Scene` ; le message dit si la porte de retour est trouvée (sauver l'autre scène) ; dans l'autre scène : porte avec `targetScene` = scène de départ ; plusieurs passages : même `linkName` aux 2 bouts ; `exitDirection` Auto |
| Porte de décor qui s'ouvre | peindre la porte ouverte sur `Decor 1`, la fermée sur `Decor 2` aux mêmes cases ; glisser `Prefabs/Common/TileSwitch` sur la case **devant** (X, Y en .5) → Inspector : `Closed Layer` (vide = `Decor 2`), `Door Cells` (cases de la porte depuis l'objet, (0,1) = au-dessus) ; (0,0) = la case du joueur change aussi ; voir la porte ouverte : cacher `Decor 2` (œil) |
| Nouvelle scène | l'ajouter au build (*File > Build Profiles*, ou demander à Claude) |
| Poser un punching-ball / un ennemi | glisser `Prefabs/TrainingDummy` (ennemi), `Prefabs/AllyDummy` (allié, à 50 % PV) ou un prefab de `Prefabs/Common/Enemies/` (ex. `Bosses/Freezer/Freezer`, `Bosses/Cell/Cell`) dans la vue Scene → Inspector **Position** au centre d'une case (X, Y en **.5** ; ex. case (320,101) → `320.5`, `101.5` ; Z 0 ; coordonnées de case en bas de la vue Scene avec la Tile Palette ouverte) → Ctrl+S |

## Tuiles animées

Script `Scripts/Editor/AnimatedTileCreator.cs` ; tuiles `RandomStartAnimatedTile` (`Scripts/World/`, hérite d'`AnimatedTile` de Tilemap Extras) rangées dans `Tiles/Animated/Anim_<1re image>.asset` et posées dans `Tiles/AnimatedPalette` (8 colonnes ; créée au 1er usage, copie vidée de `Tiles1Palette`).

| Raccourci | Menu | Effet |
|---|---|---|
| **Ctrl+Alt+A** | `DBZ > Créer une tuile animée` | crée la tuile animée (cadre ou liste d'images, voir ci-dessous) |
| **Ctrl+Alt+Z** | `DBZ > Tuile animée : ajouter l'image` | ajoute la sélection comme une image entière à la liste en attente |
| **Ctrl+Alt+X** | `DBZ > Tuile animée : vider la liste` | vide la liste en attente |
| **Ctrl+Alt+D** | `DBZ > Tuile animée : supprimer` | supprime les tuiles animées du pinceau |

### Règles à respecter

- **2 images pour toutes les tuiles animées** (même nombre partout, sinon elles se décalent).
- **Bloc du haut de la planche en premier** (ex. eau calme puis vague), sinon l'objet est en opposition de phase avec les autres.

### Une case par image (cadre)

- Sélectionner les images dans `Tiles1Palette` (cadre à la souris, lu de gauche à droite puis de haut en bas) → **Ctrl+Alt+A**.
- La tuile est posée dans une case libre d'`AnimatedPalette` ; doublon refusé. ✅

### Objet de plusieurs cases (image par image)

- Sélectionner un bloc W×H (dans la palette, ou à la pipette **I** dans la scène) → **Ctrl+Alt+Z** : le bloc devient une image de la liste en attente ; toutes les images doivent avoir la même taille (sinon refus).
- Même bloc ajouté 2 fois de suite : avertissement dans la console (ajouté quand même).
- La liste est gardée jusqu'à la fermeture d'Unity (`SessionState`).
- **Ctrl+Alt+A** avec une liste non vide : **1 tuile par case du bloc** (`RandomStartAnimatedTile.blockCell` = place dans l'objet, sert aux doublons), posées dans la même disposition sur le 1er emplacement libre d'`AnimatedPalette`, puis liste vidée ; liste vide → cadre comme ci-dessus. 🧪

### Fonctionnement

- Vitesse : 2 img/s (`m_MinSpeed` = `m_MaxSpeed` 2, `animationFrameRate` des tilemaps à 1) ; **toutes synchronisées**.
- Se peignent sur n'importe quel calque ; tuiles déjà posées jamais remplacées automatiquement.

### Supprimer

- Sélectionner les tuiles animées dans `AnimatedPalette` (pinceau) → **Ctrl+Alt+D** → fenêtre de confirmation avec le nombre d'usages dans les scènes **ouvertes** (scènes fermées non vérifiées) → retirées de la palette + assets supprimés. ⏳
- Essai en attente : `Anim_T0_100/101/114/115` (2×2 de test), à supprimer par l'utilisateur.

## Importer les objets
Pour reporter dans le jeu un changement fait dans le classeur d'équilibrage :
1. Enregistrer le classeur dans Excel, et vérifier que le jeu n'est pas en Play.
2. À la racine du projet : `python3 docs/local/equilibrage/exporter_objets.py` (écrit `Assets/Data/objets.csv`).
3. Dans Unity : `DBZ > Importer les objets`. Un message donne le nombre d'objets créés, mis à jour et inchangés. La liste des objets que les ennemis peuvent lâcher (`Assets/Data/LootTable.asset`) est refaite en même temps ; ses chances ne changent pas.

- Une fiche existante est mise à jour sur place ; sa description, écrite à la main, n'est jamais touchée.
- Toute autre valeur modifiée à la main dans une fiche est remplacée par celle du classeur.
- Nouvel objet : ajouter son image dans `Assets/Sprites/Items/<Emplacement>/` avec le même nom que la colonne `cle` du fichier.
- Une seule ligne fausse = rien n'est importé, les erreurs sont listées ; un objet retiré du classeur est signalé, pas supprimé.

## Case dessinée après découpage

- Sélectionner dans la fenêtre **Project** la planche (`.png`), une de ses images, une de ses tuiles ou sa palette (palette → toutes ses planches, ex. `T8Palette` → `T8a…d`) → **`DBZ > Mettre à jour la palette`** (aussi clic droit > `DBZ`). Script `Scripts/Editor/PaletteUpdater.cs`.
- Chaque case dessinée sans sprite reçoit un sprite `<planche>_<N suivant>` (sprites existants intacts : noms, `spriteID`) et une `Tile` dans le dossier des tuiles de la planche (réglages copiés d'une tuile existante).
- La tuile est posée dans la palette qui contient la planche (décalage calculé sur une tuile existante, morceaux `T8b`… compris) ; case de palette occupée : non posée (message).
- Une case vidée n'est jamais supprimée. 🧪

## Déplacer une zone

- `DBZ > Déplacer une zone (tous les calques)` (`Scripts/Editor/ZoneMover.cs`, fenêtre).
- Zone = sélection de la Tile Palette (outil Select, n'importe quel calque) → « Prendre la sélection » → décalage ou case d'arrivée → « Déplacer ».
- Déplace tous les calques de la `Grid` (tuiles + rotation / couleur) ; départ laissé **vide** (sol compris) ; arrivée **entièrement remplacée** ; chevauchement géré.
- Portes, `TileSwitch`, punching-balls et ennemis de la zone suivent ; un seul Ctrl+Z annule tout ; sauvegarder ensuite (Ctrl+S). ⏳
