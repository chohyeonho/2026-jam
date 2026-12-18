using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BeforeJam.Samples.ChickxelHero
{
    /// <summary>
    /// 공격 표적. JamHero의 타격 장(attack_2, 공격 0.2초 뒤)에 범위 안이면 한 번 반짝이고 맞은 횟수를 센다.
    /// </summary>
    public class ChickxelTarget : MonoBehaviour
    {
        static readonly List<ChickxelTarget> Live = new List<ChickxelTarget>();

        [SerializeField] SpriteRenderer spriteRenderer;
        [SerializeField] Color flashColor = Color.white;
        [SerializeField] float flashSeconds = 0.1f;
        [Tooltip("표적 중심과 공격자 발의 높이 차가 이 안이어야 맞는다")]
        [SerializeField] float verticalReach = 1.0f;

        Color baseColor;
        Coroutine flashing;

        public int HitCount { get; private set; }

        public void SetRenderer(SpriteRenderer r) { spriteRenderer = r; }

        void Awake()
        {
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (spriteRenderer != null) baseColor = spriteRenderer.color;
        }

        void OnEnable() { Live.Add(this); }
        void OnDisable() { Live.Remove(this); }

        /// <summary>공격자 발 위치 from에서 facing(+1 오른쪽, -1 왼쪽)으로 range 안의 표적을 한 번씩 맞힌다.</summary>
        public static int Strike(Vector2 from, float facing, float range)
        {
            int struck = 0;
            for (int i = Live.Count - 1; i >= 0; i--)
            {
                var t = Live[i];
                if (t != null && t.InReach(from, facing, range)) { t.Hit(); struck++; }
            }
            return struck;
        }

        bool InReach(Vector2 from, float facing, float range)
        {
            Vector2 p = transform.position;
            float dx = (p.x - from.x) * Mathf.Sign(facing);
            return dx >= -0.1f && dx <= range && Mathf.Abs(p.y - from.y) <= verticalReach;
        }

        void Hit()
        {
            HitCount++;
            if (spriteRenderer == null) return;
            if (flashing != null) StopCoroutine(flashing);
            flashing = StartCoroutine(Flash());
        }

        IEnumerator Flash()
        {
            spriteRenderer.color = flashColor;
            yield return new WaitForSeconds(flashSeconds);
            spriteRenderer.color = baseColor;
            flashing = null;
        }
    }
}
