using DBZ.World;
using UnityEngine;

namespace DBZ.Combat
{
    // Duel de deux rayons face à face (KamehamehaBeam) : ils s'arrêtent au point de contact, que le plus puissant
    // repousse vers l'autre tireur. Quand le perdant n'a plus de longueur, son rayon est battu (relâché) et le gagnant
    // reprend sa course. Pas un MonoBehaviour : créé par le premier rayon qui voit l'autre, avancé par le gagnant
    public class BeamClash
    {
        public KamehamehaBeam A { get; }
        public KamehamehaBeam B { get; }
        public KamehamehaBeam Winner { get; }
        public KamehamehaBeam Loser { get; }
        // Distance entre les départs des deux rayons (bord arrière de leur 1re case), en cases
        public float Distance { get; }
        // Point de contact, compté depuis le départ de A, en cases
        public float Point { get; private set; }

        // Boule d'énergie au point de contact (null si aucun des deux rayons n'en a) : elle avance au pixel près,
        // par-dessus les bouts des rayons (qui, eux, avancent par morceaux), et cache l'écart de hauteur entre les deux
        private SpriteRenderer ball;
        private readonly Sprite[] ballSprites;
        private readonly float ballFramesPerSecond;
        // Réglages lus sur le rayon qui porte la boule
        private readonly KamehamehaBeam owner;
        // Tremblement : décalage en pixels, tiré à chaque intervalle
        private Vector3 shake;
        private int shakeStep = -1;
        private readonly float startTime;

        // Rayon arrivant par la gauche (duel horizontal) ou par le bas (duel vertical) : moitié gauche de l'image de la boule
        // (tournée d'un quart de tour en duel vertical), et petites boules qui partent de ce côté
        private readonly KamehamehaBeam first;
        private readonly bool vertical;

        // Boule aux couleurs des deux rayons : frontière qui ondule, recalculée à chaque pas
        private Texture2D ballTexture;
        private Color32[] ballFirst;
        private Color32[] ballSecond;
        private Color32[] ballPixels;
        private int ballWidth;
        private int ballStep = -1;
        // Ondulation de la frontière : pas de temps, durée d'un cycle (secondes), paliers de mélange sur 10 px
        private const float BlendStepTime = 0.05f;
        private const float BlendCycle = 1.2f;

        // Étoile pâle derrière les rayons
        private SpriteRenderer star;

        // Petites boules aspirées : chacune apparaît autour de la grosse, file vers elle en ligne droite en accélérant,
        // rétrécit et disparaît dedans, puis repart d'ailleurs
        private SpriteRenderer[] orbs;
        private Orb[] orbParams;
        // Images des petites boules (moyenne, petite) aux couleurs du 1er et du 2e rayon
        private Sprite firstMedium, firstSmall, secondMedium, secondSmall;

        private struct Orb
        {
            public float Offset;      // décalage dans le cycle (0..1)
            public float StartAngle;  // tours
            public bool AlwaysSmall;
        }

        public BeamClash(KamehamehaBeam a, KamehamehaBeam b, float distance, float point)
        {
            A = a;
            B = b;
            Distance = distance;
            Point = Mathf.Clamp(point, 0f, distance);
            // Le plus puissant gagne ; à égalité, le rayon du joueur
            bool aWins = a.ClashPower > b.ClashPower || (Mathf.Approximately(a.ClashPower, b.ClashPower) && !a.FiredByEnemy);
            Winner = aWins ? a : b;
            Loser = aWins ? b : a;

            owner = a.ClashSprites.Length > 0 ? a : b;
            ballSprites = owner.ClashSprites;
            ballFramesPerSecond = owner.ClashFramesPerSecond;
            startTime = Time.time;
            vertical = Mathf.Abs(a.Direction.y) > 0.5f;
            first = (vertical ? a.Direction.y > 0f : a.Direction.x > 0f) ? a : b;
            KamehamehaBeam second = first == a ? b : a;
            if (ballSprites.Length == 0)
                return;

            int level = a.LaunchLevel * LevelMap.SortingOrdersPerLevel;
            ball = new GameObject("BeamClashBall").AddComponent<SpriteRenderer>();
            ball.sortingLayerName = a.SortingLayerName;
            // Au-dessus des deux rayons (rang des impacts), au niveau de leur départ
            ball.sortingOrder = Mathf.Max(a.SortingOrder, b.SortingOrder) + 1 + level;
            // Dessinée pour un duel gauche / droite (bande horizontale) : tournée d'un quart de tour en duel haut / bas
            if (vertical)
                ball.transform.rotation = Quaternion.Euler(0f, 0f, 90f);
            SetupBallColors(second);

            if (owner.ClashStarSprites.Length > 0)
            {
                star = new GameObject("BeamClashStar").AddComponent<SpriteRenderer>();
                star.sortingLayerName = a.SortingLayerName;
                // Derrière les rayons et les personnages de ce niveau
                star.sortingOrder = Mathf.Min(a.SortingOrder, b.SortingOrder) - 2 + level;
                star.color = new Color(1f, 1f, 1f, owner.ClashStarAlpha);
            }

            Sprite[] orbSprites = owner.ClashOrbSprites;
            int count = owner.ClashOrbCount;
            if (orbSprites.Length == 0 || count <= 0)
                return;
            Sprite medium = orbSprites[0];
            Sprite small = orbSprites[orbSprites.Length - 1];
            firstMedium = BeamClashColors.Tinted(medium, first.ClashHue, first.ClashSaturation, first.ClashPaleness);
            firstSmall = BeamClashColors.Tinted(small, first.ClashHue, first.ClashSaturation, first.ClashPaleness);
            secondMedium = BeamClashColors.Tinted(medium, second.ClashHue, second.ClashSaturation, second.ClashPaleness);
            secondSmall = BeamClashColors.Tinted(small, second.ClashHue, second.ClashSaturation, second.ClashPaleness);
            orbs = new SpriteRenderer[count];
            orbParams = new Orb[count];
            for (int i = 0; i < count; i++)
            {
                orbs[i] = new GameObject("BeamClashOrb").AddComponent<SpriteRenderer>();
                orbs[i].sortingLayerName = a.SortingLayerName;
                orbParams[i] = new Orb
                {
                    // Étalées dans le cycle, avec un peu de hasard pour éviter la régularité
                    Offset = (i + Random.Range(-0.3f, 0.3f)) / count,
                    StartAngle = Random.value,
                    AlwaysSmall = i % 3 == 0,
                };
            }
        }

        // Même teinte des deux côtés : image teintée une fois (ou d'origine) ; sinon texture propre au duel, mélangée à chaque pas
        private void SetupBallColors(KamehamehaBeam second)
        {
            Sprite source = ballSprites[0];
            bool sameColors = Mathf.Approximately(first.ClashHue, second.ClashHue)
                && (first.ClashHue < 0f || Mathf.Approximately(first.ClashSaturation, second.ClashSaturation))
                && Mathf.Approximately(first.ClashPaleness, second.ClashPaleness);
            if (sameColors)
            {
                ball.sprite = BeamClashColors.Tinted(source, first.ClashHue, first.ClashSaturation, first.ClashPaleness);
                return;
            }
            Color32[] src = BeamClashColors.Pixels(source);
            ballFirst = new Color32[src.Length];
            ballSecond = new Color32[src.Length];
            ballPixels = new Color32[src.Length];
            for (int i = 0; i < src.Length; i++)
            {
                ballFirst[i] = BeamClashColors.Tint(src[i], first.ClashHue, first.ClashSaturation, first.ClashPaleness);
                ballSecond[i] = BeamClashColors.Tint(src[i], second.ClashHue, second.ClashSaturation, second.ClashPaleness);
            }
            ballWidth = (int)source.textureRect.width;
            ball.sprite = BeamClashColors.CreateSprite(source, out ballTexture);
            ball.sprite.name = "BeamClashBall_melange";
        }

        // Frontière entre les deux couleurs : deux vagues qui coulent le long de l'image, fondu en 5 paliers sur 10 px
        private void UpdateBallBlend()
        {
            int step = Mathf.FloorToInt((Time.time - startTime) / BlendStepTime);
            if (step == ballStep)
                return;
            ballStep = step;
            float phase = (step * BlendStepTime / BlendCycle) * Mathf.PI * 2f;
            int height = ballPixels.Length / ballWidth;
            float cx = (ballWidth - 1) / 2f;
            for (int y = 0; y < height; y++)
            {
                float border = 3.5f * Mathf.Sin(y * 0.28f + phase) + 2f * Mathf.Sin(y * 0.11f - phase * 2f);
                for (int x = 0; x < ballWidth; x++)
                {
                    int i = y * ballWidth + x;
                    float t = Mathf.Clamp01((x - cx - border + 5f) / 10f);
                    t = Mathf.Round(t * 4f) / 4f;
                    Color32 c = Color32.Lerp(ballFirst[i], ballSecond[i], t);
                    c.a = ballFirst[i].a;
                    ballPixels[i] = c;
                }
            }
            ballTexture.SetPixels32(ballPixels);
            ballTexture.Apply();
        }

        // Boule au point de contact, à mi-hauteur entre les axes des deux rayons, arrondie au pixel
        public void UpdateBall()
        {
            if (ball == null)
                return;
            Vector2 dirA = A.Direction;
            Vector3 startA = A.transform.position - (Vector3)(dirA * 0.5f);
            Vector3 pos = startA + (Vector3)(dirA * Point) + (A.AxisOffset + B.AxisOffset) / 2f;
            Vector3 center = new Vector3(Mathf.Round(pos.x * 32f) / 32f, Mathf.Round(pos.y * 32f) / 32f, 0f);
            if (ballTexture != null)
                UpdateBallBlend();
            else if (ballFirst == null && ballSprites.Length > 1)
                ball.sprite = BeamClashColors.Tinted(ballSprites[(int)(Time.time * ballFramesPerSecond) % ballSprites.Length],
                    first.ClashHue, first.ClashSaturation, first.ClashPaleness);

            // Tremblement léger : nouvelle position au hasard (-n..n px sur chaque axe) à chaque intervalle
            int step = Mathf.FloorToInt((Time.time - startTime) / owner.ClashShakeInterval);
            if (step != shakeStep)
            {
                shakeStep = step;
                int n = owner.ClashShakePixels;
                shake = new Vector3(Random.Range(-n, n + 1), Random.Range(-n, n + 1), 0f) / 32f;
            }
            ball.transform.position = center + shake;

            if (star != null)
            {
                Sprite[] starSprites = owner.ClashStarSprites;
                star.sprite = starSprites[(int)((Time.time - startTime) * owner.ClashStarFramesPerSecond) % starSprites.Length];
                star.transform.position = center;
            }

            UpdateOrbs(center);
        }

        // Trajet en ligne droite vers le centre (sans tremblement), aplati en hauteur (vue de trois quarts), au pixel ;
        // devant la grosse boule pendant les trois quarts du trajet, derrière à la fin, quand elle l'avale
        private void UpdateOrbs(Vector3 center)
        {
            if (orbs == null)
                return;
            float t = (Time.time - startTime) / owner.ClashOrbDuration;
            Vector2 startPixels = owner.ClashOrbStartPixels;
            float end = owner.ClashOrbEndPixels;
            for (int i = 0; i < orbs.Length; i++)
            {
                Orb o = orbParams[i];
                float cycle = Mathf.Floor(t + o.Offset);
                float q = t + o.Offset - cycle;
                // Nouveau départ à chaque passage : angle décalé du nombre d'or, distance tirée de façon fixe
                float angle = (o.StartAngle + cycle * 0.618f) * Mathf.PI * 2f;
                float r0 = Mathf.Lerp(startPixels.x, startPixels.y, Mathf.Repeat(Mathf.Sin(cycle * 12.9898f + i * 78.233f) * 43758.547f, 1f));
                float radius = r0 - (r0 - end) * q * q;
                float cos = Mathf.Cos(angle), sin = Mathf.Sin(angle);
                float x = Mathf.Round(cos * radius);
                float y = Mathf.Round(sin * radius * owner.ClashOrbFlatten);
                // Couleur du rayon du côté d'où elle part
                bool fromFirst = vertical ? sin < 0f : cos < 0f;
                bool isSmall = o.AlwaysSmall || q >= 0.55f;
                var orb = orbs[i];
                orb.transform.position = center + new Vector3(x, y, 0f) / 32f;
                orb.sprite = fromFirst ? (isSmall ? firstSmall : firstMedium) : (isSmall ? secondSmall : secondMedium);
                orb.sortingOrder = q < 0.75f ? ball.sortingOrder + 1 : ball.sortingOrder - 1;
            }
        }

        // Fin du duel : la boule, l'étoile et les petites boules disparaissent
        public void Dispose()
        {
            if (ball != null)
            {
                if (ballTexture != null)
                {
                    Object.Destroy(ball.sprite);
                    Object.Destroy(ballTexture);
                }
                Object.Destroy(ball.gameObject);
            }
            ball = null;
            ballTexture = null;
            if (star != null)
                Object.Destroy(star.gameObject);
            star = null;
            if (orbs != null)
                foreach (var orb in orbs)
                    if (orb != null)
                        Object.Destroy(orb.gameObject);
            orbs = null;
        }

        public KamehamehaBeam Other(KamehamehaBeam beam)
        {
            return beam == A ? B : A;
        }

        // Longueur laissée à ce rayon, en cases, depuis son départ
        public float LengthOf(KamehamehaBeam beam)
        {
            return beam == A ? Point : Distance - Point;
        }

        // Le gagnant pousse le point de contact vers le tireur du perdant
        public void Advance(float deltaTime)
        {
            float push = Winner.ClashPushCellsPerSecond * deltaTime;
            Point = Mathf.Clamp(Point + (Winner == A ? push : -push), 0f, Distance);
        }
    }
}
