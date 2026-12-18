using System;
using System.Collections.Generic;
using UnityEngine;

namespace BeforeJam.VN
{
    /// <summary>
    /// 대본의 &lt;&lt;sfx 이름&gt;&gt;이 내는 효과음. 이름과 소리의 짝을 둔다.
    /// </summary>
    [CreateAssetMenu(fileName = "VnSoundSettings", menuName = "BeforeJam/VN Sound Settings")]
    public sealed class VnSoundSettings : ScriptableObject
    {
        [Serializable]
        public struct NamedClip
        {
            [Tooltip("대본에서 부르는 이름(<<sfx ringback>>의 ringback)")]
            public string name;
            public AudioClip clip;
        }

        [Tooltip("이름과 효과음의 짝")]
        [SerializeField] List<NamedClip> sounds = new List<NamedClip>();

        /// <summary>이름에 맞는 소리. 없으면 null.</summary>
        public AudioClip Find(string name)
        {
            for (int i = 0; i < sounds.Count; i++)
            {
                if (sounds[i].name == name) return sounds[i].clip;
            }
            return null;
        }
    }
}
