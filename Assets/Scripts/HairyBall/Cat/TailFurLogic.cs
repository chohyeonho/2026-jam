// 꼬리를 털 꼬리로 보이게 하는 셈. 순수 함수만 둔다: 굵기 윤곽(뿌리는 넓게 퍼지고 가운데는 복슬하게 굵고 끝은 뾰족하게 모인다)과,
// 꼬리 겉에 세우는 털 올의 자리와 방향이다. 올은 뿌리에서 끝 쪽으로 누워 윤곽 밖으로 삐죽 나온다.
// 들쭉날쭉함은 무작위가 아니라 올 번호로 정해지는 셈이라 같은 입력이면 늘 같은 결과다.
// 자리는 꼬리 뿌리(BallCatLogic.TailRoot)를 원점으로 한 공 로컬이다. 올은 공의 털과 같은 재질(FurStrand)로 그리게 같은 정점 값을 낸다.
using UnityEngine;

namespace BeforeJam.HairyBall
{
    /// <summary>털 꼬리 값 묶음. HairyBallSettings의 '털 꼬리' 칸에서 읽는다(From). 설정이 없으면 Default다. 굵기 값은 BallCatLook.tailRadius에 곱하는 배율이다.</summary>
    [System.Serializable]
    public struct TailFurTuning
    {
        /// <summary>뿌리(공에 붙는 자리)의 굵기 배율.</summary>
        public float rootWidth;
        /// <summary>가운데의 굵기 배율.</summary>
        public float midWidth;
        /// <summary>끝의 굵기 배율. 0이면 뾰족하다.</summary>
        public float tipWidth;
        /// <summary>가장 굵은 가운데의 자리(길이 몫 0~1).</summary>
        public float midAt;
        /// <summary>올 속에 남기는 몸통 대롱의 굵기 몫(윤곽에 대한 비).</summary>
        public float coreShare;
        /// <summary>다 자란 꼬리의 올 수.</summary>
        public int strandCount;
        /// <summary>올 길이(공 반지름 1 기준).</summary>
        public float strandLength;
        /// <summary>올 뿌리 너비(공 반지름 1 기준).</summary>
        public float strandWidth;
        /// <summary>올이 꼬리 끝 쪽으로 누운 정도 0~1. 0이면 곧게 서고 1이면 꼬리에 붙어 눕는다.</summary>
        public float lay;
        /// <summary>들쭉날쭉함 0~1. 올마다 길이, 누운 정도, 옆으로 틀어진 정도가 이만큼 다르다.</summary>
        public float jitter;

        public static TailFurTuning Default => new TailFurTuning
        {
            rootWidth = 1.5f,
            midWidth = 1.2f,
            tipWidth = 0f,
            midAt = 0.45f,
            coreShare = 0.6f,
            strandCount = 420,
            strandLength = 0.2f,
            strandWidth = 0.035f,
            lay = 0.7f,
            jitter = 0.5f,
        };

        /// <summary>설정 에셋의 털 꼬리 칸을 읽는다. 에셋이 없으면 Default.</summary>
        public static TailFurTuning From(HairyBallSettings settings)
        {
            if (settings == null) return Default;
            return new TailFurTuning
            {
                rootWidth = settings.tailFurRootWidth,
                midWidth = settings.tailFurMidWidth,
                tipWidth = settings.tailFurTipWidth,
                midAt = settings.tailFurMidAt,
                coreShare = settings.tailFurCoreShare,
                strandCount = settings.tailFurStrandCount,
                strandLength = settings.tailFurStrandLength,
                strandWidth = settings.tailFurStrandWidth,
                lay = settings.tailFurLay,
                jitter = settings.tailFurJitter,
            };
        }
    }

    /// <summary>털 올 하나. 자리는 꼬리 뿌리를 원점으로 한 공 로컬이다.</summary>
    public struct TailFurStrand
    {
        /// <summary>올이 난 자리의 길이 몫 0~1(0 꼬리 뿌리, 1 꼬리 끝).</summary>
        public float s;
        /// <summary>올의 뿌리, 가운데 마디, 끝.</summary>
        public Vector3 root, mid, tip;
        /// <summary>올이 뻗는 방향(단위 벡터).</summary>
        public Vector3 direction;
        /// <summary>올이 난 자리에서 꼬리가 나아가는 방향(단위 벡터).</summary>
        public Vector3 along;
        /// <summary>빛 띠를 고를 법선(꼬리 겉의 바깥쪽).</summary>
        public Vector3 normal;
        /// <summary>올의 너비가 놓이는 축(단위 벡터, direction에 수직).</summary>
        public Vector3 widthAxis;
        /// <summary>올 뿌리 너비.</summary>
        public float width;
        /// <summary>올마다 다른 0~1 값. 셰이더가 색 띠를 흩는 데 쓴다.</summary>
        public float seed;
    }

    public static class TailFurLogic
    {
        /// <summary>올 하나의 마디 줄 수(뿌리, 가운데, 끝)와 정점, 삼각형 번호 수. 공의 털 획과 같은 짜임이다.</summary>
        public const int Rows = 3;
        public const int VertsPerStrand = Rows * 2;
        public const int IndicesPerStrand = (Rows - 1) * 6;
        /// <summary>올 수의 위 한도.</summary>
        public const int MaxStrands = 2000;
        /// <summary>뿌리에서 몸통 굵기가 가운데 굵기의 이 몫에서 시작한다. 그 위에 뿌리 퍼짐이 얹힌다.</summary>
        public const float RootBodyShare = 0.8f;
        /// <summary>뿌리 퍼짐이 사라지는 자리(길이 몫). 그 안에서 뿌리 굵기에서 몸통 굵기로 부드럽게 줄어든다.</summary>
        public const float FlareLength = 0.22f;
        /// <summary>가운데에서 끝으로 모이는 곡선의 지수. 1이면 곧은 원뿔, 클수록 가운데가 오래 굵다가 끝에서 급히 모인다.</summary>
        public const float TipPower = 1.4f;
        /// <summary>몸통 대롱 끝 고리의 굵기 바닥(배율). 끝 고리가 한 점으로 뭉쳐 면이 사라지지 않게 한다.</summary>
        public const float CoreTipFloor = 0.08f;
        /// <summary>아주 짧은 꼬리에 서는 올의 몫. 길이 몫이 0보다 크면 이 몫에서 시작해 다 자라면 모두 선다.</summary>
        public const float ShortShare = 0.35f;
        /// <summary>아주 짧은 꼬리의 올 길이 몫. ShortLengthUntil부터 제 길이다.</summary>
        public const float ShortLength = 0.45f;
        public const float ShortLengthUntil = 0.5f;
        /// <summary>올이 나는 가장 먼 자리(길이 몫). 그 너머는 올의 끝이 채워 뾰족한 털 뭉치가 된다.</summary>
        public const float LastRootAt = 0.96f;
        /// <summary>올 뿌리가 윤곽에서 안으로 들어간 몫. 올이 몸통 대롱을 덮는다.</summary>
        public const float RootInset = 0.8f;
        /// <summary>누운 정도의 아래 한도. 어떤 올도 꼬리 뿌리 쪽으로 눕지 않는다.</summary>
        public const float MinLay = 0.05f;
        /// <summary>꼬리 끝에서 올이 꼬리 방향으로 더 모이는 몫.</summary>
        public const float TipGather = 0.8f;
        /// <summary>올 가운데 마디가 바깥으로 들리는 몫(올 길이에 대한 비).</summary>
        public const float Arch = 0.12f;
        /// <summary>올 끝 너비 / 뿌리 너비.</summary>
        public const float TipWidthRatio = 0.5f;

        /// <summary>길이 몫 s(0 뿌리 ~ 1 끝)에서의 굵기 배율. 뿌리는 rootWidth로 넓게 퍼지고, midAt에서 midWidth로 굵고, 끝에서 tipWidth로 모인다.</summary>
        public static float Width(TailFurTuning tuning, float s)
        {
            s = Mathf.Clamp01(s);
            float mid = Mathf.Max(tuning.midWidth, 0f);
            float root = Mathf.Max(tuning.rootWidth, 0f);
            float tip = Mathf.Clamp(tuning.tipWidth, 0f, mid);
            float midAt = Mathf.Clamp(tuning.midAt, 0.05f, 0.95f);
            float body;
            if (s <= midAt)
            {
                float u = s / midAt;
                body = Mathf.Lerp(mid * RootBodyShare, mid, u * u * (3f - 2f * u));
            }
            else
            {
                float u = (s - midAt) / (1f - midAt);
                body = Mathf.Lerp(mid, tip, Mathf.Pow(u, TipPower));
            }
            float f = Mathf.Clamp01(s / FlareLength);
            float flare = Mathf.Max(root - mid * RootBodyShare, 0f) * (1f - f * f * (3f - 2f * f));
            return body + flare;
        }

        /// <summary>몸통 대롱의 굵기 배율. 윤곽에 coreShare를 곱해 올 속에 숨고, 끝은 CoreTipFloor 아래로 줄지 않는다.</summary>
        public static float CoreWidth(TailFurTuning tuning, float s)
        {
            return Mathf.Clamp(tuning.coreShare, 0.05f, 1f) * Mathf.Max(Width(tuning, s), CoreTipFloor);
        }

        /// <summary>메시에 잡아 둘 올 수(다 자란 꼬리의 올 수).</summary>
        public static int Capacity(TailFurTuning tuning) => Mathf.Clamp(tuning.strandCount, 0, MaxStrands);

        /// <summary>길이 몫 grow(0~1)에서 서는 올 수. 0이면 올이 없고, 꼬리가 자라면 올도 함께 는다.</summary>
        public static int StrandCount(TailFurTuning tuning, float grow)
        {
            grow = Mathf.Clamp01(grow);
            if (grow <= 0f) return 0;
            int capacity = Capacity(tuning);
            return Mathf.Clamp(Mathf.CeilToInt(capacity * Mathf.Lerp(ShortShare, 1f, grow)), 0, capacity);
        }

        /// <summary>길이 몫 grow에서의 올 길이 몫. 꼬리가 짧을 때는 올도 짧다.</summary>
        public static float LengthShare(float grow)
        {
            float t = Mathf.Clamp01(Mathf.Clamp01(grow) / ShortLengthUntil);
            return Mathf.Lerp(ShortLength, 1f, t * t * (3f - 2f * t));
        }

        /// <summary>올 번호와 갈래 번호로 정해지는 0~1 값. 같은 번호면 늘 같은 값이다.</summary>
        public static float Hash01(int index, int salt)
        {
            unchecked
            {
                uint x = (uint)index * 2246822519u + (uint)salt * 3266489917u + 374761393u;
                x ^= x >> 15;
                x *= 668265263u;
                x ^= x >> 13;
                x *= 1274126177u;
                x ^= x >> 16;
                return (x & 0xFFFFFFu) / 16777216f;
            }
        }

        /// <summary>마디 자리 points(뿌리를 원점으로 한 공 로컬, 뿌리 포함)를 잇는 곡선을 따라 고른 간격으로 가운데 자리, 진행 방향, 둘레 기준 축을 채운다.
        /// 세 배열의 길이는 같아야 한다. 기준 축은 앞 자리에서 이어받아 꼬리가 휘어도 꼬이지 않는다(BallCatLogic.WriteTailAlong과 같은 셈).</summary>
        public static void Frames(Vector3 tailDirection, Vector3[] points, Vector3[] centers, Vector3[] tangents, Vector3[] sides)
        {
            if (points == null || centers == null || tangents == null || sides == null) return;
            int count = Mathf.Min(centers.Length, Mathf.Min(tangents.Length, sides.Length));
            Vector3 tail = BallCatLogic.SafeTail(tailDirection);
            Vector3 side = Vector3.Cross(tail, BallCatLogic.TailCurlUp(tail)).normalized;
            Vector3 direction = tail;
            for (int k = 0; k < count; k++)
            {
                float s = count > 1 ? k / (float)(count - 1) : 0f;
                BallCatLogic.SpineAlong(points, s, out Vector3 center, out Vector3 tangent);
                if (tangent.sqrMagnitude > 1e-10f) direction = tangent.normalized;
                Vector3 carried = side - direction * Vector3.Dot(side, direction);
                if (carried.sqrMagnitude < 1e-8f) carried = Perpendicular(direction);
                side = carried.normalized;
                centers[k] = center;
                tangents[k] = direction;
                sides[k] = side;
            }
        }

        /// <summary>올 index의 자리와 방향. radius는 꼬리의 기준 반지름(BallCatLook.tailRadius에 짧을 때의 굵기 몫을 곱한 값), grow는 보이는 길이 몫,
        /// centers, tangents, sides는 Frames가 채운 꼬리 곡선이다. 올은 꼬리 겉(윤곽 조금 안쪽)에서 나와 꼬리 끝 쪽으로 눕는다.</summary>
        public static TailFurStrand Strand(TailFurTuning tuning, int index, float radius, float grow, Vector3[] centers, Vector3[] tangents, Vector3[] sides)
        {
            float jitter = Mathf.Clamp01(tuning.jitter);
            // 길이 쪽 자리와 둘레 각은 고르게 퍼지는 수열이다. 앞에서부터 몇 개만 세워도 꼬리 전체에 고르게 선다.
            float s = Frac(index * 0.6180339887f + 0.31f) * LastRootAt;
            float angle = Frac(index * 0.7548776662f + 0.11f) * Mathf.PI * 2f + (Hash01(index, 3) - 0.5f) * jitter * 1.2f;

            int last = centers.Length - 1;
            float f = s * last;
            int i = Mathf.Clamp(Mathf.FloorToInt(f), 0, Mathf.Max(last - 1, 0));
            int j = Mathf.Min(i + 1, last);
            float t = Mathf.Clamp01(f - i);
            Vector3 center = Vector3.Lerp(centers[i], centers[j], t);
            Vector3 tangent = Vector3.Lerp(tangents[i], tangents[j], t);
            tangent = tangent.sqrMagnitude > 1e-10f ? tangent.normalized : tangents[i];
            Vector3 side = Vector3.Lerp(sides[i], sides[j], t);
            side -= tangent * Vector3.Dot(side, tangent);
            side = side.sqrMagnitude > 1e-8f ? side.normalized : Perpendicular(tangent);
            Vector3 v = Vector3.Cross(tangent, side).normalized;
            Vector3 radial = side * Mathf.Cos(angle) + v * Mathf.Sin(angle);

            float lay = Mathf.Clamp(tuning.lay + (Hash01(index, 5) - 0.5f) * jitter * 0.6f, MinLay, 1f);
            lay = Mathf.Lerp(lay, 1f, s * s * TipGather); // 끝으로 갈수록 올이 꼬리 방향으로 모여 뾰족한 뭉치가 된다
            float twist = (Hash01(index, 7) - 0.5f) * jitter * 0.6f;
            Vector3 direction = (tangent * lay + radial * (1f - lay) + Vector3.Cross(tangent, radial) * twist).normalized;
            float length = Mathf.Max(tuning.strandLength, 0f) * LengthShare(grow) * (1f + (Hash01(index, 11) - 0.5f) * 1.2f * jitter);

            Vector3 a = Vector3.Cross(direction, radial);
            if (a.sqrMagnitude < 1e-8f) a = Vector3.Cross(direction, side);
            if (a.sqrMagnitude < 1e-8f) a = Perpendicular(direction);
            a = a.normalized;
            Vector3 b = Vector3.Cross(direction, a).normalized;
            // 너비 축은 올마다 다른 각으로 돌려 둔다. 어느 쪽에서 보아도 올의 절반쯤은 넓은 면이 보인다.
            float roll = Hash01(index, 13) * Mathf.PI;

            Vector3 root = center + radial * (Mathf.Max(radius, 0f) * Width(tuning, s) * RootInset);
            return new TailFurStrand
            {
                s = s,
                root = root,
                mid = root + direction * (length * 0.5f) + radial * (length * Arch),
                tip = root + direction * length,
                direction = direction,
                along = tangent,
                normal = (radial + tangent * 0.25f).normalized,
                widthAxis = a * Mathf.Cos(roll) + b * Mathf.Sin(roll),
                width = Mathf.Max(tuning.strandWidth, 0f) * (0.8f + 0.4f * Hash01(index, 19)),
                seed = Hash01(index, 17),
            };
        }

        /// <summary>올의 정점과 법선을 positions, normals에 쓴다(올마다 VertsPerStrand개: 줄마다 왼쪽, 오른쪽). 서지 않은 올의 자리는 원점에 모아 보이지 않게 한다. 선 올 수를 돌려준다.</summary>
        public static int WriteStrands(TailFurTuning tuning, float radius, float grow, Vector3[] centers, Vector3[] tangents, Vector3[] sides, Vector3[] positions, Vector3[] normals)
        {
            int slots = Mathf.Min(positions.Length, normals.Length) / VertsPerStrand;
            int count = centers != null && centers.Length > 0 ? Mathf.Min(StrandCount(tuning, grow), slots) : 0;
            for (int index = 0; index < count; index++)
            {
                TailFurStrand strand = Strand(tuning, index, radius, grow, centers, tangents, sides);
                int v = index * VertsPerStrand;
                for (int r = 0; r < Rows; r++)
                {
                    Vector3 p = r == 0 ? strand.root : r == 1 ? strand.mid : strand.tip;
                    float half = strand.width * Mathf.Lerp(1f, TipWidthRatio, r / (float)(Rows - 1)) * 0.5f;
                    positions[v + r * 2] = p - strand.widthAxis * half;
                    positions[v + r * 2 + 1] = p + strand.widthAxis * half;
                    normals[v + r * 2] = strand.normal;
                    normals[v + r * 2 + 1] = strand.normal;
                }
            }
            for (int v = count * VertsPerStrand; v < slots * VertsPerStrand; v++)
            {
                positions[v] = Vector3.zero;
                normals[v] = Vector3.up;
            }
            return count;
        }

        /// <summary>올 capacity개의 바뀌지 않는 값: 정점 색(r 뿌리 0 ~ 끝 1, g 올마다 다른 값, b 0. FurStrand 셰이더가 읽는 값)과 삼각형 번호.</summary>
        public static void WriteStatic(int capacity, Color[] colors, int[] indices)
        {
            for (int index = 0; index < capacity; index++)
            {
                float seed = Hash01(index, 17);
                int v = index * VertsPerStrand;
                for (int r = 0; r < Rows; r++)
                {
                    var c = new Color(r / (float)(Rows - 1), seed, 0f, 1f);
                    colors[v + r * 2] = c;
                    colors[v + r * 2 + 1] = c;
                }
                int k = index * IndicesPerStrand;
                for (int r = 0; r < Rows - 1; r++)
                {
                    int a = v + r * 2;
                    indices[k++] = a; indices[k++] = a + 3; indices[k++] = a + 1;
                    indices[k++] = a; indices[k++] = a + 2; indices[k++] = a + 3;
                }
            }
        }

        static float Frac(float value) => value - Mathf.Floor(value);

        // 축에 수직인 단위 벡터 하나.
        static Vector3 Perpendicular(Vector3 axis)
        {
            Vector3 reference = Mathf.Abs(axis.y) < 0.9f ? Vector3.up : Vector3.right;
            return Vector3.Cross(axis, reference).normalized;
        }
    }
}
