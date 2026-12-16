using System.Collections.Generic;
using DBZ.Combat;
using UnityEngine;

namespace DBZ.Enemies
{
    // Amas de flammes du lance-flammes du Destroyer (2026-12-15, maquette validée d'après la vidéo du jeu GBA) :
    // objet indépendant posé au bout du canon. Déroulé : une flamme (p1_1) sort du canon, devient la boule grise (p1_4)
    // qui file, puis explose en un amas accroché au canon tant que le robot tire : flammes p1_0 / p1_1 à l'arrière,
    // fumée p1_3 au milieu (2 boules par rangée), flammes à débris p1_2 au bout. Quand il baisse le bras (Release),
    // l'amas reste sur place et s'éteint (arrière, puis fumée, puis bout). Les morceaux frémissent 15 fois / s.
    // Flammes et fumée restent droites ; p1_2 (dessinée vers le haut) et p1_4 (dessinée vers le bas) suivent le tir.
    // Dégâts et brûlure gérés par le FlameThrower qui l'a créé (cases touchées), l'amas n'est que l'affichage
    public class FlameBurst : MonoBehaviour
    {
        private const float PixelsPerUnit = 32f;
        private const int MaxParts = 32;

        // Réglages remplis par FlameThrower.Spawn
        private Sprite[] frames;          // p1_0 … p1_4
        private Vector2 direction;
        private float flameExit = 0.07f, ballEnd = 0.17f;
        private float ballDistance = 30f, holdFront = 44f, growSpeed = 60f, fadeDuration = 0.84f;
        private int sortingLayerId, sortingOrder;
        // Morceaux à moins de nearCanonPixels du canon : ordre nearCanonOrder (tir vers le haut : derrière le robot, le
        // reste de l'amas passe devant lui et devant Goku ; 2026-12-16, util.)
        private int nearCanonOrder;
        private float nearCanonPixels;

        private readonly List<SpriteRenderer> parts = new List<SpriteRenderer>();
        private float startTime;
        private float releaseTime = -1f;
        private int used;
        private float releasedFront;

        public bool IsReleased => releaseTime >= 0f;
        // Encore assez dense pour brûler (pendant le tir et le début de l'extinction)
        public bool IsDangerous => Time.time - startTime >= ballEnd && (!IsReleased || FadeProgress < 0.3f);
        private float FadeProgress => IsReleased ? (Time.time - releaseTime) / Mathf.Max(0.01f, fadeDuration) : 0f;

        public static FlameBurst Spawn(Vector3 nozzle, Vector2 direction, Sprite[] frames, int sortingLayerId, int sortingOrder,
            float holdFront, float fadeDuration, int nearCanonOrder, float nearCanonPixels)
        {
            var go = new GameObject("FlameBurst");
            go.transform.position = nozzle;
            var burst = go.AddComponent<FlameBurst>();
            burst.frames = frames;
            burst.direction = direction;
            burst.sortingLayerId = sortingLayerId;
            burst.sortingOrder = sortingOrder;
            burst.nearCanonOrder = nearCanonOrder;
            burst.nearCanonPixels = nearCanonPixels;
            burst.holdFront = holdFront;
            burst.fadeDuration = fadeDuration;
            burst.startTime = Time.time;
            return burst;
        }

        // Le robot baisse le bras : l'amas s'arrête là et s'éteint
        public void Release()
        {
            if (IsReleased)
                return;
            releaseTime = Time.time;
            releasedFront = CurrentFront(Time.time - startTime);
        }

        // Bout de l'amas : il avance depuis la boule jusqu'à holdFront pendant le tir, puis reste où il est
        private float CurrentFront(float t) => Mathf.Min(holdFront, ballDistance + growSpeed * Mathf.Max(0f, t - ballEnd));

        private void LateUpdate()
        {
            used = 0;
            float t = Time.time - startTime;
            int tick = Mathf.FloorToInt(t * 15f);
            var rnd = new System.Random(tick * 13 + 5);

            if (t < flameExit)
                Add(1, t / flameExit * 12f, 0f, false);
            else if (t < ballEnd)
                Add(4, 12f + (t - flameExit) / (ballEnd - flameExit) * (ballDistance - 12f), 0f, false);
            else
            {
                float fade = FadeProgress;
                if (fade >= 1f)
                {
                    Destroy(gameObject);
                    return;
                }
                float tail = 6f;
                float front = IsReleased ? releasedFront : CurrentFront(t);

                // Fumée : rangées tous les 7 px entre l'arrière et le bout
                int row = 0;
                for (float a = tail + 8f; a < front - 4f; a += 7f, row++)
                {
                    if (fade >= 0.6f)
                        break;
                    for (int side = -1; side <= 1; side += 2)
                    {
                        if (fade > 0.3f && (row + side * 6) % 3 == 0)
                            continue;
                        Add(3, a + Jitter(rnd, 2), side * 6 + Jitter(rnd, 3), rnd.Next(2) == 0);
                    }
                }
                // Flammes de l'arrière, au canon
                if (fade < 0.25f)
                {
                    Add((tick - 4) % 3 != 0 ? 1 : 0, tail + Jitter(rnd, 2), -4 + Jitter(rnd, 2), rnd.Next(2) == 0);
                    Add((tick + 4) % 3 != 0 ? 1 : 0, tail + 2 + Jitter(rnd, 2), 4 + Jitter(rnd, 2), rnd.Next(2) == 0);
                }
                // Flammes à débris du bout
                int count = fade < 0.7f ? 3 : fade < 0.85f ? 2 : 1;
                float[] along = { 0f, 3f, -1f };
                float[] lateral = { -8f, 0f, 8f };
                for (int i = 0; i < count; i++)
                    Add(2, front + along[i] + Jitter(rnd, 2), lateral[i] + Jitter(rnd, 3), rnd.Next(2) == 0);
            }

            for (int i = used; i < parts.Count; i++)
                parts[i].enabled = false;
        }

        private static int Jitter(System.Random rnd, int n) => rnd.Next(-n, n + 1);

        // a : distance au canon dans le sens du tir (px) ; l : écart sur le côté (px ; tir horizontal : écrasé de moitié)
        private void Add(int frame, float a, float l, bool flipX)
        {
            if (used >= MaxParts || frames == null || frame >= frames.Length || frames[frame] == null)
                return;
            SpriteRenderer sr = Part(used++);
            sr.enabled = true;
            sr.sprite = frames[frame];
            sr.sortingLayerID = sortingLayerId;
            sr.sortingOrder = a < nearCanonPixels ? nearCanonOrder : sortingOrder;
            sr.flipX = flipX;
            sr.flipY = frame == 2;   // p1_2 dessinée vers le haut : retournée pour un tir vers le bas

            float x = direction.x * a - direction.y * l;
            float y = direction.y * a + (direction.x != 0f ? -0.5f * l : 0f);
            sr.transform.localPosition = new Vector3(Mathf.Round(x), Mathf.Round(y), 0f) / PixelsPerUnit;

            // p1_2 et p1_4 sont tournées selon le tir ; flammes et fumée restent droites
            sr.transform.localRotation = Quaternion.Euler(0f, 0f, DownAngle(frame));
        }

        // Rotation d'une image dessinée pour un tir vers le bas (p1_2 l'est une fois retournée)
        private float DownAngle(int frame)
        {
            if (frame != 2 && frame != 4)
                return 0f;
            if (direction.y > 0.5f) return 180f;     // vers le haut
            if (direction.x < -0.5f) return -90f;    // vers la gauche
            if (direction.x > 0.5f) return 90f;      // vers la droite
            return 0f;                               // vers le bas
        }

        private SpriteRenderer Part(int index)
        {
            while (parts.Count <= index)
            {
                var go = new GameObject("Flame");
                go.transform.SetParent(transform, false);
                parts.Add(go.AddComponent<SpriteRenderer>());
            }
            return parts[index];
        }
    }
}
