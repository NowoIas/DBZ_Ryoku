using UnityEngine;

namespace DBZ.Player
{
    // Fiche d'un personnage jouable (Goku, Vegeta...) : ce qui change d'un personnage à l'autre sur le prefab Player.
    // Le prefab Player lit la fiche choisie au lancement ; ajouter un personnage = créer une fiche (Create > DBZ > Character)
    [CreateAssetMenu(menuName = "DBZ/Character", fileName = "NewCharacter")]
    public class CharacterData : ScriptableObject
    {
        [Tooltip("Nom affiché (messages de la console)")]
        public string displayName;

        [Tooltip("Animations de la forme normale : Player.controller (Goku) ou un Override Controller de Player.controller")]
        public RuntimeAnimatorController animatorController;

        [Tooltip("Un Override Controller par palier de transformation, dans l'ordre (SSJ, SSJ3...). Liste vide = pas de transformation ; "
            + "case vide = palier sauté (Gogeta : SSJ, vide, SSJ4, Blue)")]
        public AnimatorOverrideController[] transformedControllers = new AnimatorOverrideController[0];

        [Tooltip("Transformation jouée au rythme du retour (Detransform Speed du PlayerController) au lieu de Transform Frames Per Second "
            + "(Piccolo : tr1 et tr0 ont 4 images, même durée)")]
        public bool transformAtDetransformSpeed;
        [Tooltip("Même chose, palier par palier, dans l'ordre de Transformed Controllers (Gohan ado : seulement SSJ → Sayaman). "
            + "Case décochée ou absente = Transform Frames Per Second (sauf si la case ci-dessus est cochée)")]
        public bool[] transformAtDetransformSpeedPerStage = new bool[0];

        // Vrai si la transformation vers ce palier (1 = premier) se joue au rythme du retour
        public bool TransformsAtDetransformSpeed(int stage)
        {
            if (transformAtDetransformSpeed)
                return true;
            int index = stage - 1;
            return transformAtDetransformSpeedPerStage != null && index >= 0 && index < transformAtDetransformSpeedPerStage.Length
                && transformAtDetransformSpeedPerStage[index];
        }

        [Tooltip("Paliers (1 = premier) atteints sans cailloux autour du perso (TransformationRocks) : "
            + "pas une vraie transformation (Piccolo : 1 = Noweight ; Gohan ado : 2 = Sayaman)")]
        public int[] stagesWithoutRocks = new int[0];

        // Vrai si la transformation vers ce palier fait se soulever des cailloux
        public bool HasTransformationRocks(int stage)
        {
            if (stagesWithoutRocks != null)
                foreach (int s in stagesWithoutRocks)
                    if (s == stage)
                        return false;
            return true;
        }

        [Tooltip("Image affichée avant la première animation (attente, de face)")]
        public Sprite startSprite;

        [Header("Techniques (vide = celle du PlayerController : Kamehameha, Genkidama)")]
        [Tooltip("Rayon de la touche E (Goku : Kamehameha ; Vegeta : Final Flash)")]
        public DBZ.Combat.KamehamehaBeam beamPrefab;
        [Tooltip("Rayon de la touche E propre à chaque palier, dans l'ordre de Transformed Controllers (ex. réglages d'alignement d'une forme). "
            + "Case vide ou absente = Beam Prefab")]
        public DBZ.Combat.KamehamehaBeam[] transformedBeamPrefabs = new DBZ.Combat.KamehamehaBeam[0];
        [Tooltip("Technique chargée de la touche R (Goku : Genkidama ; Vegeta : Big Bang)")]
        public DBZ.Combat.ChargedTechnique chargedTechniquePrefab;
        [Tooltip("Rayon de la touche R, à la place d'une technique chargée (Piccolo : Makankosappo). Vide = Charged Technique Prefab")]
        public DBZ.Combat.KamehamehaBeam chargedBeamPrefab;

        [Header("Rayon payé en Ki (E ou R)")]
        [Tooltip("Part de la jauge max payée au lancement de la charge (0,03 = 3 %)")]
        [Range(0f, 1f)] public float beamKiRatio = 0.03f;
        [Tooltip("Part de la jauge max par seconde tant que la touche est tenue")]
        [Range(0f, 1f)] public float beamKiRatioPerSecond = 0.03f;

        [Header("Techniques payées en PV au lieu du Ki (Piccolo)")]
        [Tooltip("Ki Blast et rayons coûtent des PV ; la jauge de Ki reste vide. Une attaque est refusée si elle ferait tomber à 0 PV")]
        public bool paysWithHealth;
        [Tooltip("Ki Blast : part des PV max (0,001 = 0,1 %)")]
        [Range(0f, 1f)] public float kiBlastHealthRatio = 0.001f;
        [Tooltip("Rayon (E ou R) : part des PV max payée au lancement de la charge")]
        [Range(0f, 1f)] public float beamHealthRatio = 0.007f;
        [Tooltip("Rayon (E ou R) : part des PV max par seconde tant que la touche est tenue")]
        [Range(0f, 1f)] public float beamHealthRatioPerSecond = 0.0047f;
        [Tooltip("Transformation (Piccolo : Noweight) : PV payés au lancement ; ensuite elle ne consomme rien et dure jusqu'au retour volontaire")]
        [Min(0f)] public float transformHealthCost = 10f;

        [Header("Touche E : toupie au lieu du rayon (Piccolo)")]
        [Tooltip("Il tourne sur lui-même (état Animator Spin) et frappe les 4 cases autour de lui")]
        public bool spinOnE;
        [Tooltip("Dégâts de la toupie, avant les points de stats")]
        [Min(0f)] public float spinDamage = 4.5f;
        [Tooltip("Coché : dégâts selon les points de Force (Piccolo) ; décoché : selon les points de Ki")]
        public bool spinUsesForce;
        [Tooltip("Frappe aussi les 4 cases en diagonale (8 cases autour de lui au lieu de 4 ; Vegeto)")]
        public bool spinHitsDiagonals;
        [Tooltip("Vol de vie des coups au corps à corps (touche Ctrl, critiques compris) : part des dégâts infligés rendue en PV (0,5 = 50 %, 0 = aucun)")]
        [Min(0f)] public float meleeHealRatio = 0f;
        [Tooltip("Part des PV max payée à chaque toupie (personnage qui paie en PV, Piccolo)")]
        [Range(0f, 1f)] public float spinHealthRatio = 0.003f;
        [Tooltip("Part de la jauge max payée à chaque toupie (personnage qui paie en Ki, Vegeto)")]
        [Range(0f, 1f)] public float spinKiRatio = 0.03f;
        [Tooltip("PV regagnés : part du total des dégâts infligés (0,5 = 50 %)")]
        [Min(0f)] public float spinHealRatio = 0.5f;
        [Tooltip("Pause après une toupie (secondes, 0 = aucune)")]
        [Min(0f)] public float spinCooldown = 0f;
        [Tooltip("Vitesse de la toupie (multiplie celle des clips spin_* : 1 = 12 img/s, 1,25 = 15 img/s). Modifiable en Play ; la lame suit")]
        [Min(0.05f)] public float spinSpeed = 1.25f;

        [Header("Toupie : lame d'énergie par-dessus le personnage (Vegeto)")]
        [Tooltip("Lame pointée vers la droite, poignée au centre de l'image (tournée par code pour haut / gauche / bas). Vide = pas de lame")]
        public Sprite spinBladeStraight;
        [Tooltip("Lame pointée en haut à droite (tournée par code pour les 3 autres diagonales)")]
        public Sprite spinBladeDiagonal;
        [Tooltip("Rotation entre deux images de la toupie (45 = un huitième de tour dans le sens inverse des aiguilles d'une montre ; "
            + "-45 = sens des aiguilles). La 1re image pointe dans la direction où il regarde")]
        public float spinBladeStepDegrees = 45f;
        [Tooltip("Directions où la lame passe derrière le personnage (bras vers le fond)")]
        public BladeDirections spinBladeBehindDirections = BladeDirections.Up | BladeDirections.UpLeft | BladeDirections.UpRight;
        [Tooltip("Décalages d'affichage en pixels, par direction de la lame (modifiables en Play, gardés après l'arrêt)")]
        public Vector2Int spinBladeRightOffsetPixels;
        public Vector2Int spinBladeUpRightOffsetPixels;
        public Vector2Int spinBladeUpOffsetPixels;
        public Vector2Int spinBladeUpLeftOffsetPixels;
        public Vector2Int spinBladeLeftOffsetPixels;
        public Vector2Int spinBladeDownLeftOffsetPixels;
        public Vector2Int spinBladeDownOffsetPixels;
        public Vector2Int spinBladeDownRightOffsetPixels;

        // Direction 0 = droite, puis un huitième de tour à chaque fois dans le sens inverse des aiguilles d'une montre
        public Vector2Int SpinBladeOffsetPixels(int direction)
        {
            switch (direction)
            {
                case 0: return spinBladeRightOffsetPixels;
                case 1: return spinBladeUpRightOffsetPixels;
                case 2: return spinBladeUpOffsetPixels;
                case 3: return spinBladeUpLeftOffsetPixels;
                case 4: return spinBladeLeftOffsetPixels;
                case 5: return spinBladeDownLeftOffsetPixels;
                case 6: return spinBladeDownOffsetPixels;
                default: return spinBladeDownRightOffsetPixels;
            }
        }

        public bool SpinBladeBehind(int direction)
        {
            return (spinBladeBehindDirections & (BladeDirections)(1 << direction)) != 0;
        }

        [Header("Touche E : coup d'épée au lieu du rayon (Trunks)")]
        [Tooltip("Frappe la case devant (état Animator Sword, planche s2) ; critique possible comme un coup normal (même chance, dégâts ×2)")]
        public bool swordOnE;
        [Tooltip("Dégâts d'un coup d'épée, avant les points de Force (le saignement suit aussi la Force)")]
        [Min(0f)] public float swordDamage = 3f;
        [Tooltip("Part de la jauge max payée à chaque coup d'épée")]
        [Range(0f, 1f)] public float swordKiRatio = 0.03f;
        [Tooltip("Pause après un coup d'épée (secondes, 0 = aucune)")]
        [Min(0f)] public float swordCooldown = 0f;
        [Tooltip("Directions où le personnage passe devant les ennemis pendant le coup d'épée (l'épée déborde de sa case). "
            + "Ailleurs (bas) : ordre normal, l'ennemi en dessous reste devant")]
        public DBZ.World.CellSides swordInFrontDirections = DBZ.World.CellSides.Up | DBZ.World.CellSides.Left | DBZ.World.CellSides.Right;
        [Tooltip("Étincelle jouée sur chaque cible touchée par l'épée (coup normal et critique) ; vide = aucune")]
        public DBZ.Combat.OneShotEffect swordImpactPrefab;
        [Tooltip("Saignement infligé par l'épée (secondes, 0 = aucun ; un nouveau coup la fait repartir de zéro)")]
        [Min(0f)] public float bleedDuration = 0f;
        [Tooltip("Dégâts de chaque tic de saignement")]
        [Min(0f)] public float bleedDamage = 0.3f;
        [Tooltip("Temps entre deux tics (secondes)")]
        [Min(0.05f)] public float bleedInterval = 0.5f;
        [Tooltip("Icône de l'état, sur la case au-dessus de la cible")]
        public Sprite bleedIcon;
        [Tooltip("Icône animée (remplace bleedIcon si remplie) : une image de plus à chaque tic, en boucle")]
        public Sprite[] bleedIconFrames;

        [Header("Touche E désactivée (Trunks enfant)")]
        [Tooltip("La touche E ne fait rien (personnage sans technique E)")]
        public bool noTechniqueOnE;

        [Header("Touche R : tir au lieu d'une technique chargée (Trunks : Burning Blast)")]
        [Tooltip("Projectile lancé comme un Ki Blast (état Animator SpecialShot, planche s3), R tenue = tirs en boucle. "
            + "Dégâts, portée et images réglés dans le prefab. Vide = Charged Technique Prefab")]
        public Projectile specialProjectilePrefab;
        [Tooltip("Part de la jauge max payée à chaque tir")]
        [Range(0f, 1f)] public float specialKiRatio = 0.07f;
        [Tooltip("Pause après un tir (secondes, 0 = aucune)")]
        [Min(0f)] public float specialCooldown = 0.5f;

        [Header("Touche R : poing du dragon (Gogeta)")]
        [Tooltip("Appui sur R : le poing part, mord au bout puis revient (état Animator SpecialShot, planche s3). "
            + "Coût, dégâts, pause et images réglés dans le prefab. Vide = autre technique R")]
        public DBZ.Combat.DragonFist dragonFistPrefab;

        [Header("Touche é : fusion (Goten → Gotenks, Goku / Vegeta → Gogeta)")]
        [Tooltip("Personnage obtenu par la fusion (animation fusion, planche tr2), depuis une forme qui a son clip fusion. "
            + "Espace (en forme normale) ou fin du chrono : retour à ce personnage-ci. Vide = pas de fusion")]
        public CharacterData fusionCharacter;
        [Tooltip("Ki payé pour fusionner")]
        [Min(0f)] public float fusionKiCost = 50f;
        [Tooltip("Durée de la fusion (secondes), affichée par un chrono dans le HUD")]
        [Min(1f)] public float fusionDuration = 180f;
        [Tooltip("Séparation jouée par le personnage fusionné avant de revenir à ce personnage-ci (planche tr0<perso> du fusionné). "
            + "Vide = clip fusion du fusionné")]
        public AnimationClip separationClip;

        // Effet d'arrivée d'un palier (planches fusion_<perso>_back / _front de Sprites/Effects/Fusion)
        [System.Serializable]
        public class FusionArrival
        {
            [Tooltip("Images derrière le perso (moitiés arrière des anneaux, colonne de lumière)")]
            public Sprite[] backFrames = new Sprite[0];
            [Tooltip("Images devant le perso (points d'énergie, silhouette blanche, lueur, moitiés avant des anneaux)")]
            public Sprite[] frontFrames = new Sprite[0];
        }

        [Header("Arrivée par fusion (fiche du personnage fusionné : Gogeta, Gotenks)")]
        [Tooltip("Effet joué à la fin de la danse de fusion (blink doré puis colonne de lumière), un par palier : "
            + "0 = forme normale, 1 = SSJ... Case vide ou absente = ancienne fusion (le perso apparaît à la fin de la danse)")]
        public FusionArrival[] fusionArrivals = new FusionArrival[0];
        [Tooltip("Rythme des images de l'effet (images par seconde)")]
        [Min(1f)] public float fusionArrivalFramesPerSecond = 30f;
        [Tooltip("Instant (secondes depuis le début de l'effet) où le duo de la danse disparaît (trait de lumière)")]
        [Min(0f)] public float fusionPairHideTime = 0.26f;
        [Tooltip("Instant où le perso fusionné apparaît (la silhouette blanche s'efface)")]
        [Min(0f)] public float fusionShowTime = 0.48f;

        [Header("Défusion (fiche du personnage d'origine : Goku, Vegeta)")]
        [Tooltip("Effet de séparation (planches defusion_<perso>_back / _front de Sprites/Effects/Fusion) : le blink doré "
            + "de l'arrivée joué à l'envers sur le perso fusionné jusqu'au trait de lumière, puis à l'endroit sur ce perso. "
            + "Vide = séparation par Separation Clip")]
        public FusionArrival separationArrival = new FusionArrival();
        [Tooltip("Rythme des images de la défusion (images par seconde)")]
        [Min(1f)] public float separationFramesPerSecond = 30f;
        [Tooltip("Instant (s depuis le début de la défusion) où le perso fusionné disparaît (silhouette devenue trait de lumière)")]
        [Min(0f)] public float separationHideTime = 0.9f;
        [Tooltip("Instant où ce perso apparaît (sa silhouette blanche s'efface) ; la main est rendue à ce moment")]
        [Min(0f)] public float separationShowTime = 1.133f;

        // Effet de défusion vers ce perso (null = ancienne séparation)
        public FusionArrival GetSeparationArrival()
        {
            var a = separationArrival;
            return a != null && (a.backFrames.Length > 0 || a.frontFrames.Length > 0) ? a : null;
        }

        // Effet d'arrivée du palier (null = pas d'effet)
        public FusionArrival GetFusionArrival(int stage)
        {
            if (fusionArrivals == null || stage < 0 || stage >= fusionArrivals.Length)
                return null;
            var a = fusionArrivals[stage];
            return a != null && (a.backFrames.Length > 0 || a.frontFrames.Length > 0) ? a : null;
        }

        // Éclairs joués pendant une transformation (planches <perso>_<forme>_eclairs_back / _front de Sprites/Effects/Transformations)
        [System.Serializable]
        public class TransformLightning
        {
            [Tooltip("Images derrière le perso (lueur)")]
            public Sprite[] backFrames = new Sprite[0];
            [Tooltip("Images devant le perso (arcs, étincelles, décharges au sol, flashs du corps)")]
            public Sprite[] frontFrames = new Sprite[0];
            [Tooltip("Rythme des images de l'effet (images par seconde)")]
            [Min(1f)] public float framesPerSecond = 30f;
            [Tooltip("Rythme de l'animation de transformation pour lequel les images ont été calculées (images par seconde)")]
            [Min(0.1f)] public float sourceFramesPerSecond = 6f;
            [Tooltip("Images au sol (cratère de l'éclair SSJ4) : posées aux pieds et laissées sur place (ne suivent pas le perso), "
                + "sous lui ; vide = rien")]
            public Sprite[] groundFrames = new Sprite[0];
            [Tooltip("Rythme des images au sol (images par seconde, non recalé sur la transformation)")]
            [Min(1f)] public float groundFramesPerSecond = 30f;
            [Tooltip("Moment où les images au sol apparaissent, en s depuis le début de la transformation jouée à "
                + "sourceFramesPerSecond (recalé si elle va plus vite ou plus lentement)")]
            [Min(0f)] public float groundDelay = 0f;
            [Tooltip("Avance de l'effet sur l'animation : le perso attend N s (au rythme sourceFramesPerSecond, recalé) "
                + "immobile, tourné vers le bas, avant de jouer sa transformation (rayon de lune du SSJ4 qui la lance) ; 0 = aucune")]
            [Min(0f)] public float leadTime = 0f;
        }

        [Header("Éclairs de transformation")]
        [Tooltip("Un par palier atteint : 0 = inutilisé, 1 = transformation vers le palier 1 (SSJ)… "
            + "Case vide ou absente = pas d'éclairs")]
        public TransformLightning[] transformLightnings = new TransformLightning[0];

        [System.Serializable]
        public class FormSparkSet
        {
            [Tooltip("Petits éclairs, par paires : variante 0 vive, variante 0 pâle, variante 1 vive…")]
            public Sprite[] frames = new Sprite[0];
        }

        [Tooltip("Petits éclairs permanents devant le perso tant qu'il est dans cette forme (FormSparks) : un par palier, "
            + "0 = inutilisé, 2 = SSJ3 de Goku… Case vide ou absente = rien")]
        public FormSparkSet[] formSparks = new FormSparkSet[0];

        // Petits éclairs permanents de ce palier (null = aucun)
        public FormSparkSet GetFormSparks(int stage)
        {
            if (formSparks == null || stage <= 0 || stage >= formSparks.Length)
                return null;
            var s = formSparks[stage];
            return s != null && s.frames != null && s.frames.Length >= 2 ? s : null;
        }

        // Éclairs de la transformation vers ce palier (null = aucun)
        public TransformLightning GetTransformLightning(int stage)
        {
            if (transformLightnings == null || stage < 0 || stage >= transformLightnings.Length)
                return null;
            var l = transformLightnings[stage];
            return l != null && (l.backFrames.Length > 0 || l.frontFrames.Length > 0) ? l : null;
        }

        [Header("Touche R : coup de poing qui étourdit (Goten)")]
        [Tooltip("Frappe la case devant (état Animator SpecialShot, planche s3), critique possible ; la cible est étourdie "
            + "(immobile, n'attaque plus, figée sur son image, icône au-dessus)")]
        public bool stunPunchOnR;
        [Tooltip("0 = étourdit sans blesser")]
        [Min(0f)] public float stunPunchDamage = 0f;
        [Tooltip("Durée de l'étourdissement (secondes ; un nouveau coup la fait repartir de zéro)")]
        [Min(0f)] public float stunDuration = 2f;
        [Tooltip("Icône de l'état, sur la case au-dessus de la cible")]
        public Sprite stunIcon;
        [Tooltip("Part de la jauge max payée à chaque coup")]
        [Range(0f, 1f)] public float stunPunchKiRatio = 0.07f;
        [Tooltip("Pause après le coup (secondes, 0 = aucune)")]
        [Min(0f)] public float stunPunchCooldown = 1f;
        [Tooltip("Moment du coup dans l'animation (0 = début, 1 = fin ; 0,25 = 2e image sur 4)")]
        [Range(0f, 1f)] public float stunPunchHitTime = 0.25f;

        [Header("Touche E : tir au lieu du rayon (Gotenks : Volleyball)")]
        [Tooltip("Un appui : projectile lancé comme un Ki Blast (état Animator SpecialShot, planche s2). "
            + "Dégâts, portée, images et effet (ballon) réglés dans le prefab. Vide = rayon (Beam Prefab)")]
        public Projectile projectileOnE;
        [Tooltip("Part de la jauge max payée à chaque tir")]
        [Range(0f, 1f)] public float projectileOnEKiRatio = 0.03f;
        [Tooltip("Pause après un tir (secondes, 0 = aucune)")]
        [Min(0f)] public float projectileOnECooldown = 1f;

        [Header("Touche R : devient un fantôme (Gotenks : Ghost)")]
        [Tooltip("Animations du fantôme (Override Controller). La touche R joue la transformation (clip transform, planche s3), "
            + "puis le joueur devient le fantôme : il se déplace comme en vol, à la vitesse du vol, sans attaquer. "
            + "Espace : retour (clip detransform du fantôme). Vide = autre technique R")]
        public AnimatorOverrideController ghostController;
        [Tooltip("Fantôme propre à chaque palier, dans l'ordre de Transformed Controllers (son retour joue le s3 de la forme). "
            + "Case vide ou absente = Ghost Controller")]
        public AnimatorOverrideController[] transformedGhostControllers = new AnimatorOverrideController[0];
        [Tooltip("Part de la jauge max payée en devenant fantôme (ensuite, aucune consommation ni limite de durée)")]
        [Range(0f, 1f)] public float ghostKiRatio = 0.07f;

        [Header("Passif : rage (Gohan)")]
        [Tooltip("Coché : la jauge de rage se remplit aux coups donnés et reçus (PlayerRage) et sa barre s'affiche sur le HUD")]
        public bool hasRage;
        [Tooltip("Rage qui remplit la jauge et déclenche la rage")]
        [Min(1f)] public float rageMax = 100f;
        [Tooltip("Rage gagnée par coup donné (une boule ou un projectile compte une fois, un rayon à chaque tic)")]
        [Min(0f)] public float ragePerHitGiven = 5f;
        [Tooltip("Rage gagnée à chaque perte de PV (tics de poison, de brûlure et de lance-flammes compris)")]
        [Min(0f)] public float ragePerHitReceived = 10f;
        [Tooltip("Secondes sans combat avant que la jauge redescende")]
        [Min(0f)] public float rageDecayDelay = 5f;
        [Tooltip("Rage perdue par seconde hors combat")]
        [Min(0f)] public float rageDecayPerSecond = 5f;
        [Tooltip("Durée de la rage (secondes) : la jauge pleine se vide pendant ce temps")]
        [Min(0.1f)] public float rageDuration = 10f;
        [Tooltip("Dégâts × cette valeur pendant la rage (coups et techniques)")]
        [Min(1f)] public float rageDamageMultiplier = 1.5f;
        [Tooltip("Soins de ses techniques × cette valeur pendant la rage (Masenko : lui et ses alliés)")]
        [Min(1f)] public float rageHealMultiplier = 1.5f;
        [Tooltip("Vitesse pendant la rage : 1,2 = +20 % de marche et de course (200 points de Vitesse), "
            + "et les critiques, les délais et la vitesse d'attaque de ces mêmes points")]
        [Min(1f)] public float rageSpeedMultiplier = 1.2f;

        [Header("Passif : Vitesse quand les PV baissent (Trunks)")]
        [Tooltip("Coché : plus les PV sont bas, plus la Vitesse monte (PlayerLowHealthSpeed)")]
        public bool hasLowHealthSpeed;
        [Tooltip("Points de Vitesse gagnés au plus (300 = +30 % de déplacement et d'attaque, +15 points de critique, "
            + "-30 % de délais) ; s'ajoutent au maximum de la stat")]
        [Min(0f)] public float lowHealthSpeedPoints = 300f;
        [Tooltip("Part des PV où le bonus est au maximum (0,1 = 10 % des PV) ; il monte en ligne droite depuis les PV pleins")]
        [Range(0f, 0.95f)] public float lowHealthSpeedThreshold = 0.1f;

        [Header("Passif : bonus par ennemi autour (Goku : Force, Vegeta : Énergie)")]
        // Nouveaux noms sans FormerlySerializedAs : l'ancienne valeur (20 points) n'a pas de sens comme part de la stat
        [Tooltip("Part de sa propre Force gagnée par ennemi proche (0,05 = +5 %) ; s'ajoute au maximum de la stat")]
        [Range(0f, 1f)] public float forceRatioPerEnemy;
        [Tooltip("Part de son propre Ki gagnée par ennemi proche (0,05 = +5 %) : dégâts des compétences et recharge. "
            + "Le Ki max ne bouge pas : la jauge sauterait à chaque ennemi qui approche")]
        [Range(0f, 1f)] public float kiRatioPerEnemy;
        [Tooltip("Nombre d'ennemis comptés au plus")]
        [Min(1)] public int nearbyEnemiesMax = 6;
        [Tooltip("Distance où un ennemi compte, en cases (carré autour du perso, diagonales comprises)")]
        [Min(1)] public int nearbyEnemiesRange = 3;

        [Header("Passif : expérience (Goten, Gotenks)")]
        [Tooltip("XP gagnée par ennemi mis K.O. × cette valeur (1 = normal, 2 = le double)")]
        [Min(1f)] public float xpMultiplier = 1f;

        [Header("Passif hérité (fusions : Gogeta, Vegeto)")]
        [Tooltip("Rempli : ce perso a le passif (effet, icône, texte) du perso qui a lancé la fusion ; "
            + "sans fusion (choisi au menu F2), celui de cette fiche. Vide = son propre passif")]
        public CharacterData inheritedPassive;

        // Fiche où lire le passif : celle-ci, ou celle du perso d'origine pour une fusion.
        // L'origine ne compte que si elle fusionne bien en ce perso (le menu peut afficher une autre fiche)
        public CharacterData PassiveSource
        {
            get
            {
                if (inheritedPassive == null) return this;
                var origin = PlayerState.FusionOrigin;
                return origin != null && origin.fusionCharacter == this ? origin : inheritedPassive;
            }
        }

        [Header("Équilibrage (classeur, feuille Classes)")]
        [Tooltip("PV max × cette valeur")]
        [Min(0.01f)] public float healthMultiplier = 1f;
        [Tooltip("Dégâts des coups de la touche Ctrl × cette valeur. Goku : 2, car ses techniques suivent le Ki alors que le classeur "
            + "les calcule avec la Force ; ses coups compensent les points partagés entre les deux stats")]
        [Min(0f)] public float basicMeleeMultiplier = 1f;
        [Tooltip("Dégâts × cette valeur selon le niveau : une case tous les 10 niveaux (10, 20 … 100), valeurs intermédiaires calculées. "
            + "Sous le niveau 10 : la 1re case. Vide = 1")]
        public float[] damageMultipliers = new float[0];

        // Fiche où lire ces multiplicateurs : celle du perso d'origine pendant une fusion (Gotenks compris),
        // sinon celle dont le passif est hérité (Gogeta, Vegeto au menu F2), sinon celle-ci
        public CharacterData StatsSource
        {
            get
            {
                var origin = PlayerState.FusionOrigin;
                return origin != null && origin.fusionCharacter == this ? origin : PassiveSource;
            }
        }

        public float DamageMultiplierAt(int level)
        {
            if (damageMultipliers == null || damageMultipliers.Length == 0) return 1f;
            float position = Mathf.Clamp(level / 10f - 1f, 0f, damageMultipliers.Length - 1);
            int index = Mathf.Min((int)position, damageMultipliers.Length - 1);
            int next = Mathf.Min(index + 1, damageMultipliers.Length - 1);
            return Mathf.Lerp(damageMultipliers[index], damageMultipliers[next], position - index);
        }

        [Header("Icônes des cases du HUD (vide = case vide)")]
        [Tooltip("Passif : petite case de gauche (l'icône peut dépasser vers le haut)")]
        public Sprite passiveIcon;
        [Tooltip("Touche A : Ki Blast")]
        public Sprite kiBlastIcon;
        [Tooltip("Touche 1 : transformation")]
        public Sprite transformIcon;
        [Tooltip("Touche 1 en forme transformée : 1 icône par palier (case 0 = en palier 1, ex. SSJ → icône SSJ3) ; " +
                 "vide = transformIcon. Plus de transformation possible : l'icône est grisée")]
        public Sprite[] transformedTransformIcons = new Sprite[0];
        [Tooltip("Touche 2 : fusion")]
        public Sprite fusionIcon;
        [Tooltip("Touche E")]
        public Sprite beamIcon;
        [Tooltip("Touche R")]
        public Sprite chargedIcon;
        [Tooltip("Case 6 (1re petite case de droite) : libre pour l'instant")]
        public Sprite extraIcon;
        [Tooltip("Touche F : vol (dernière petite case)")]
        public Sprite flyIcon;

        [Header("Menu de sélection des persos (F2)")]
        [Tooltip("Tête affichée dans la liste des persos")]
        public Sprite selectionHead;
        [Tooltip("Nom de chaque palier, dans l'ordre de Transformed Controllers (SSJ, SSJ3…) ; case vide = palier sauté")]
        public string[] formLabels = new string[0];
        [Tooltip("Image de face de chaque palier, même ordre (la forme normale prend Start Sprite)")]
        public Sprite[] formPreviewSprites = new Sprite[0];

        // Icône de chaque case du HUD, dans l'ordre de SkillSlot
        public Sprite GetSkillIcon(SkillSlot slot)
        {
            switch (slot)
            {
                case SkillSlot.Passive: return PassiveSource.passiveIcon;
                case SkillSlot.KiBlast: return kiBlastIcon;
                case SkillSlot.Transform: return transformIcon;
                case SkillSlot.Fusion: return fusionIcon;
                case SkillSlot.Beam: return beamIcon;
                case SkillSlot.Charged: return chargedIcon;
                case SkillSlot.Extra: return extraIcon;
                case SkillSlot.Fly: return flyIcon;
                default: return null;
            }
        }

        // Icône de la case transformation selon le palier actuel (0 = normal)
        public Sprite GetTransformIcon(int stage)
        {
            int index = stage - 1;
            if (index >= 0 && index < transformedTransformIcons.Length && transformedTransformIcons[index] != null)
                return transformedTransformIcons[index];
            return transformIcon;
        }
    }

    // Cases de compétences du HUD, de gauche à droite
    public enum SkillSlot
    {
        Passive,
        KiBlast,
        Transform,
        Fusion,
        Beam,
        Charged,
        Extra,
        Fly,
    }

    // Les 8 directions de la lame de la toupie (même ordre que CharacterData.SpinBladeOffsetPixels), combinables
    [System.Flags]
    public enum BladeDirections
    {
        None = 0,
        Right = 1 << 0,
        UpRight = 1 << 1,
        Up = 1 << 2,
        UpLeft = 1 << 3,
        Left = 1 << 4,
        DownLeft = 1 << 5,
        Down = 1 << 6,
        DownRight = 1 << 7,
    }
}
