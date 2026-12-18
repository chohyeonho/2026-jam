// order 179 픽셀 효과 쇼케이스 씬(Assets/Scenes/DoNotBuild/Samples/PixelFxShowcase.unity)의 키 입력과 안내 글.
// 원본 데모: BaronCyrus/PixelEffects https://github.com/BaronCyrus/PixelEffects 커밋 6fff781bb7ba26eefe31232938d8160fbd9a06ed (MIT)의 PixelFxShowcase.cs.
// 원본은 PixelFxLibrary를 통째로 잡고 맞는 순간 카메라를 스스로 흔들지만(원본 PixelFxShowcase.cs:149-156, 168-172),
// 이 스크립트는 장르별 프리팹 12개만 잡고, 흔들기는 각 프리팹의 OnHit에 이은 CinemachineImpulseSource에 맡긴다.
using Jam.Core.Effects;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Jam.Samples
{
    [AddComponentMenu("Jam/Samples/Pixel Fx Showcase")]
    public sealed class PixelFxShowcase : MonoBehaviour
    {
        [Tooltip("횡스크롤 효과 넷, 1~4 키.")]
        [SerializeField] PixelFxPlayer[] sideScroller = new PixelFxPlayer[4];

        [Tooltip("탑다운 효과 넷, Q W E R 키.")]
        [SerializeField] PixelFxPlayer[] topDown = new PixelFxPlayer[4];

        [Tooltip("비주얼노벨 효과 넷, A S D F 키.")]
        [SerializeField] PixelFxPlayer[] visualNovel = new PixelFxPlayer[4];

        [Tooltip("키 안내 글(uGUI Text). TMP 글이 있으면 비워 둔다.")]
        [SerializeField] Text label;

        [Tooltip("키 안내 글(TextMeshPro).")]
        [SerializeField] TMPro.TMP_Text tmpLabel;

        static readonly Key[] SideKeys = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4 };
        static readonly Key[] TopKeys = { Key.Q, Key.W, Key.E, Key.R };
        static readonly Key[] NovelKeys = { Key.A, Key.S, Key.D, Key.F };

        PixelFxPlayer last;
        bool hitStop;

        public PixelFxPlayer Last => last;

        void Start() => Refresh();

        void Update()
        {
            var kb = Keyboard.current;
            if (kb == null)
                return;
            Check(kb, SideKeys, sideScroller);
            Check(kb, TopKeys, topDown);
            Check(kb, NovelKeys, visualNovel);
            if (kb.spaceKey.wasPressedThisFrame && last != null)
                Play(last);
            if (kb.hKey.wasPressedThisFrame)
            {
                hitStop = !hitStop;
                SetHitStop(sideScroller);
                SetHitStop(topDown);
                SetHitStop(visualNovel);
                Refresh();
            }
        }

        void Check(Keyboard kb, Key[] keys, PixelFxPlayer[] players)
        {
            for (int i = 0; i < keys.Length && i < players.Length; i++)
                if (players[i] != null && kb[keys[i]].wasPressedThisFrame)
                    Play(players[i]);
        }

        /// <summary>효과 하나를 첫 프레임부터 재생하고 안내 글의 마지막 효과를 바꾼다.</summary>
        public void Play(PixelFxPlayer player)
        {
            if (player == null)
                return;
            last = player;
            player.Play();
            Refresh();
        }

        void SetHitStop(PixelFxPlayer[] players)
        {
            foreach (var p in players)
                if (p != null)
                    p.HitStop = hitStop;
        }

        void Refresh()
        {
            string now = last != null && last.Effect != null ? last.Effect.displayName : "-";
            string text = "1-4 SideScroller   Q W E R TopDown   A S D F VisualNovel\n"
                + "Space replay   H hit stop: " + (hitStop ? "on" : "off") + "   last: " + now;
            if (label != null)
                label.text = text;
            if (tmpLabel != null)
                tmpLabel.text = text;
        }
    }
}
