// 털 한 올이 휘는 꼴의 셈. HairRenderer가 마디마다 이 셈으로 자리를 놓는다.
// 한 올은 뿌리에서 법선 쪽으로 서서 나와 끝으로 가며 털결 쪽으로 눕는 호다. 뿌리와 끝의 자리는 곧은 올과 같고 가운데 마디만 호만큼 들린다.
using UnityEngine;

namespace BeforeJam.HairyBall
{
    public static class HairStrandShape
    {
        /// <summary>한 올의 마디 줄 수(뿌리 줄 포함). 3줄이면 한 올이 사각형 둘(정점 6개)이고 가운데 마디에서 꺾여 휘어 보인다.
        /// 너무 느슨 2(곧은 조각), 너무 빡빡 5(정점이 4000올에서 4만 개), 중간 3.</summary>
        public const int Rows = 3;
        /// <summary>가운데 마디가 법선 쪽으로 들리는 몫(올 길이에 대한 비). 너무 느슨 0(곧은 조각), 너무 빡빡 0.6(갈고리처럼 굽는다), 중간 0.25.</summary>
        public const float Arch = 0.25f;

        /// <summary>마디 줄 r(0 뿌리 ~ Rows-1 끝)의 올 위 자리 u(0~1).</summary>
        public static float U(int row) => row / (float)(Rows - 1);

        /// <summary>올 위 자리 u(0 뿌리, 1 끝)의 마디 자리. root 뿌리, reach 뿌리에서 끝으로 가는 벡터, bend 끝이 옆으로 휘는 벡터(u 제곱으로 는다),
        /// normal 뿌리의 표면 법선. 호는 법선에서 reach 쪽 성분을 뺀 방향으로 4u(1-u)만큼 들려, 뿌리 쪽 기울기는 서고 끝 쪽 기울기는 눕는다.
        /// reach가 법선과 나란하면(곧게 선 올) 호는 없고 bend의 휨만 남는다.</summary>
        public static Vector3 Node(Vector3 root, Vector3 reach, Vector3 bend, Vector3 normal, float u)
        {
            Vector3 p = root + reach * u + bend * (u * u);
            float length = reach.magnitude;
            if (length < 1e-9f) return p;
            Vector3 dir = reach / length;
            Vector3 up = normal - dir * Vector3.Dot(normal, dir);
            float upLength = up.magnitude;
            if (upLength < 1e-6f) return p;
            return p + up * (Arch * length * 4f * u * (1f - u) / upLength);
        }
    }
}
