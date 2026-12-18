// 털 방향대로 휘는 배경 층. 공 뒤에 화면을 채우는 판을 두고 규칙적인 무늬(숫자 0과 1의 줄, 또는 격자 선)를 그린다.
// 매 프레임 공 둘레(윤곽 조금 안쪽)의 표본 몇 곳에서 털 방향(SphereField)을 읽어 화면에 투영하고,
// 판의 촘촘한 격자 정점마다 그쪽 둘레의 털 방향으로 무늬를 읽는 자리(UV)를 민다. 공에서 멀수록 약하고 닿는 거리 밖과 판 테두리는 그대로다.
// 세기는 HairyBallGoal의 달성도(Achievement)가 클수록 커진다. 셈은 HairWarpLogic이 한다.
// 판은 카메라를 따라 화면에 붙어 있고 표본은 화면의 각도에 고정되어 있어, 공을 돌리면 무늬는 제자리에서 털 방향만 따라 휜다.
// 가운데로 당기지 않는다. 검은 구멍이나 빛나는 원반 같은 것은 그리지 않는다.
// 재질은 BallStageFloor와 같은 Sprites/Default이고 무늬 그림은 실행 때 만든다. 그리는 차례(sortingOrder)가 바닥 선과 그림자보다 앞서고
// 판이 공보다 멀리 있어, 공과 털, 얼굴, 동그라미, 꼬리보다 뒤에 그려진다.
using UnityEngine;
using UnityEngine.Rendering;

namespace BeforeJam.HairyBall
{
    [DefaultExecutionOrder(950)] // 빗(Update)과 영점 찾기(LateUpdate)가 장을 고친 뒤, 같은 프레임에 따라간다
    public class HairWarpBackground : MonoBehaviour
    {
        // 판의 격자 칸 수. 정점마다 밀림을 셈하고 칸 안은 이어서 읽는다. 너무 느슨 16x9(휜 줄이 꺾여 보인다), 너무 빡빡 160x90(매 프레임 셈이 무겁다), 중간 64x36.
        const int Columns = 64;
        const int Rows = 36;
        // 판을 공 중심보다 이만큼(공 반지름 배) 뒤에 둔다. 바닥 선(공 뒤 0.3)보다 멀다.
        const float PlateBehind = 4f;
        // 세기가 달성도를 따라가는 시간 상수(초). 달성도는 영점을 다시 셀 때 계단처럼 바뀌므로 부드럽게 따라간다.
        const float StrengthFollowSeconds = 0.25f;
        const int SortingOrder = -20;

        SphereField field;
        HairyBallGoal goal;
        HairyBallSettings settings;
        Camera viewCamera;
        Mesh mesh;
        Material material;
        Texture2D texture;
        MeshRenderer meshRenderer;
        Vector2[] uvs;
        Color[] colors;
        Color shownColor;
        bool hasColor;
        HairWarpPattern shownPattern;
        int shownCell = -1;
        float shownStrength = -1f;
        readonly Vector2[] rim = new Vector2[HairWarpLogic.DefaultSamples];

        /// <summary>지금 쓰는 세기(공 윤곽 반지름 1 기준). 확인용이다.</summary>
        public float ShownStrength => Mathf.Max(0f, shownStrength);
        /// <summary>둘레 표본의 화면 털 방향. 확인용이다.</summary>
        public Vector2[] RimDirections => rim;

        /// <summary>공(장)마다 배경 층을 하나만 만든다. 이미 있으면 다시 잇기만 한다.</summary>
        public static HairWarpBackground Ensure(SphereField field, HairyBallGoal goal, HairyBallSettings settings, Camera viewCamera)
        {
            if (field == null || settings == null) return null;
            HairWarpBackground[] all = FindObjectsByType<HairWarpBackground>(FindObjectsSortMode.None);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i].field != field) continue;
                all[i].Init(field, goal, settings, viewCamera);
                return all[i];
            }
            // 판은 화면에 붙어야 하므로 공의 자식으로 두지 않는다(공을 돌려도 돌지 않는다).
            var go = new GameObject("HairWarpBackground");
            var layer = go.AddComponent<HairWarpBackground>();
            layer.Init(field, goal, settings, viewCamera);
            return layer;
        }

        public void Init(SphereField field, HairyBallGoal goal, HairyBallSettings settings, Camera viewCamera)
        {
            this.field = field;
            this.goal = goal;
            this.settings = settings;
            this.viewCamera = viewCamera;
            shownStrength = -1f;
            if (mesh == null) BuildMesh();
        }

        void BuildMesh()
        {
            int vx = Columns + 1;
            int vy = Rows + 1;
            var vertices = new Vector3[vx * vy];
            uvs = new Vector2[vertices.Length];
            colors = new Color[vertices.Length];
            for (int y = 0; y < vy; y++)
            {
                for (int x = 0; x < vx; x++)
                {
                    float u = (float)x / Columns;
                    float v = (float)y / Rows;
                    vertices[y * vx + x] = new Vector3(u - 0.5f, v - 0.5f, 0f);
                    uvs[y * vx + x] = new Vector2(u, v);
                }
            }
            var triangles = new int[Columns * Rows * 6];
            int t = 0;
            for (int y = 0; y < Rows; y++)
            {
                for (int x = 0; x < Columns; x++)
                {
                    int a = y * vx + x;
                    triangles[t++] = a; triangles[t++] = a + vx; triangles[t++] = a + 1;
                    triangles[t++] = a + 1; triangles[t++] = a + vx; triangles[t++] = a + vx + 1;
                }
            }
            mesh = new Mesh { name = "HairWarpBackground" };
            mesh.MarkDynamic();
            mesh.vertices = vertices;
            mesh.uv = uvs;
            mesh.triangles = triangles;
            mesh.bounds = new Bounds(Vector3.zero, new Vector3(1f, 1f, 0.01f));

            var filter = GetComponent<MeshFilter>();
            if (filter == null) filter = gameObject.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            meshRenderer = GetComponent<MeshRenderer>();
            if (meshRenderer == null) meshRenderer = gameObject.AddComponent<MeshRenderer>();
            meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
            meshRenderer.receiveShadows = false;
            meshRenderer.lightProbeUsage = LightProbeUsage.Off;
            meshRenderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            meshRenderer.sortingOrder = SortingOrder;
            meshRenderer.enabled = false; // 재질과 무늬를 얻은 뒤에 켠다
            hasColor = false;
        }

        // BallStageFloor와 같은 셰이더를 같은 차례로 찾는다.
        bool BuildMaterial()
        {
            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (shader == null) return false;
            material = new Material(shader) { name = "HairWarpBackground" };
            meshRenderer.sharedMaterial = material;
            return true;
        }

        // 무늬 그림: 흰 무늬에 나머지는 투명. 색은 정점 색으로 입힌다. 필터는 Point라 픽셀 처리와 어울린다.
        void BuildTexture(HairWarpPattern pattern, int cell)
        {
            int width = HairWarpLogic.GridColumns * HairWarpLogic.TexelsPerCell;
            int height = HairWarpLogic.GridRows * HairWarpLogic.TexelsPerCell;
            byte[] mask = HairWarpLogic.Pattern(pattern, width, height, cell, HairWarpLogic.TexelsPerCell);
            var pixels = new Color32[mask.Length];
            for (int i = 0; i < mask.Length; i++) pixels[i] = new Color32(255, 255, 255, mask[i]);
            if (texture == null)
            {
                texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
                {
                    name = "HairWarpPattern",
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp,
                };
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, false);
            material.mainTexture = texture;
            shownPattern = pattern;
            shownCell = cell;
        }

        void OnDestroy()
        {
            if (mesh != null) Destroy(mesh);
            if (material != null) Destroy(material);
            if (texture != null) Destroy(texture);
        }

        void LateUpdate() => Refresh(Time.deltaTime);

        /// <summary>판을 화면에 맞추고, 둘레의 털 방향을 읽어 무늬를 민다. LateUpdate가 매 프레임 부른다.</summary>
        public void Refresh(float deltaSeconds)
        {
            if (mesh == null) return;
            if (field == null)
            {
                Destroy(gameObject); // 공이 사라졌다
                return;
            }
            Camera cam = viewCamera != null ? viewCamera : Camera.main;
            bool on = settings != null && settings.warpEnabled && field.IsReady && cam != null;
            if (on && material == null) on = BuildMaterial();
            if (!on)
            {
                meshRenderer.enabled = false;
                return;
            }
            int cell = Mathf.Max(4, settings.warpCellSize);
            if (texture == null || shownPattern != settings.warpPattern || shownCell != cell) BuildTexture(settings.warpPattern, cell);
            if (!hasColor || shownColor != settings.warpColor)
            {
                shownColor = settings.warpColor;
                hasColor = true;
                for (int i = 0; i < colors.Length; i++) colors[i] = shownColor;
                mesh.colors = colors;
            }
            meshRenderer.enabled = true;

            // 판을 카메라 앞, 공보다 먼 곳에 화면 크기로 둔다.
            Transform ct = cam.transform;
            Vector3 center = field.transform.position;
            float radius = Mathf.Max(1e-3f, Mathf.Abs(field.transform.lossyScale.x));
            Vector3 rel = center - ct.position;
            float ballDepth = Vector3.Dot(rel, ct.forward);
            float depth = ballDepth + radius * PlateBehind;
            depth = Mathf.Clamp(depth, cam.nearClipPlane * 1.05f, Mathf.Max(cam.nearClipPlane * 1.05f, cam.farClipPlane * 0.95f));
            bool ortho = cam.orthographic;
            float plateHeight = ortho ? cam.orthographicSize * 2f : 2f * depth * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            float plateWidth = plateHeight * cam.aspect;
            transform.SetPositionAndRotation(ct.position + ct.forward * depth, ct.rotation);
            transform.localScale = new Vector3(plateWidth, plateHeight, 1f);

            // 판 위에서 공의 가운데와 윤곽 반지름(판의 길이 단위).
            float toPlate = ortho ? 1f : depth / Mathf.Max(1e-3f, ballDepth);
            var ballOnPlate = new Vector2(Vector3.Dot(rel, ct.right), Vector3.Dot(rel, ct.up)) * toPlate;
            float distance = rel.magnitude;
            float outline = ortho ? radius : radius * depth / Mathf.Sqrt(Mathf.Max(1e-4f, distance * distance - radius * radius));

            ReadRim(ct, center, ortho);

            float achievement = goal != null ? goal.Achievement : 0f;
            float target = HairWarpLogic.Strength(true, settings.warpStrength, achievement);
            if (shownStrength < 0f) shownStrength = target;
            else shownStrength = Mathf.Lerp(shownStrength, target, 1f - Mathf.Exp(-Mathf.Max(0f, deltaSeconds) / StrengthFollowSeconds));

            float reach = Mathf.Max(0f, settings.warpReach);
            int vx = Columns + 1;
            for (int y = 0; y <= Rows; y++)
            {
                float v = (float)y / Rows;
                for (int x = 0; x <= Columns; x++)
                {
                    float u = (float)x / Columns;
                    var onPlate = new Vector2((u - 0.5f) * plateWidth, (v - 0.5f) * plateHeight);
                    Vector2 p = (onPlate - ballOnPlate) / outline;
                    Vector2 offset = HairWarpLogic.Offset(p, rim, shownStrength, reach) * HairWarpLogic.EdgeHold(u, v, HairWarpLogic.EdgeMargin);
                    // 무늬가 offset만큼 밀려 보이려면 그만큼 뒤쪽 자리를 읽는다.
                    uvs[y * vx + x] = new Vector2(u - offset.x * outline / plateWidth, v - offset.y * outline / plateHeight);
                }
            }
            mesh.uv = uvs;
        }

        // 둘레 표본마다 털 방향을 읽어 화면(카메라의 오른쪽, 위)에 투영한다. 길이는 장의 평균 길이를 1로 보고 1을 넘지 않게 한다.
        // 표본 자리는 화면의 각도에 고정이고 읽는 값은 장에서 이어져 나오므로, 공을 돌려도 값이 이어서 바뀐다.
        void ReadRim(Transform ct, Vector3 center, bool ortho)
        {
            int count = rim.Length;
            float mean = field.MeanLength();
            if (mean < 1e-6f)
            {
                for (int i = 0; i < count; i++) rim[i] = Vector2.zero;
                return;
            }
            Vector3 toCamera = ortho ? -ct.forward : (ct.position - center).normalized;
            Vector3 right = Vector3.ProjectOnPlane(ct.right, toCamera).normalized;
            Vector3 up = Vector3.Cross(right, toCamera);
            float inset = HairWarpLogic.RimInsetDegrees * Mathf.Deg2Rad;
            float cosInset = Mathf.Cos(inset);
            float sinInset = Mathf.Sin(inset);
            Transform ft = field.transform;
            for (int i = 0; i < count; i++)
            {
                Vector2 on = HairWarpLogic.RimPoint(i, count);
                Vector3 normal = (right * on.x + up * on.y) * cosInset + toCamera * sinInset;
                Vector3 local = ft.InverseTransformDirection(normal).normalized;
                Vector3 hair = ft.TransformDirection(field.Evaluate(local));
                var onScreen = new Vector2(Vector3.Dot(hair, ct.right), Vector3.Dot(hair, ct.up)) / mean;
                rim[i] = HairWarpLogic.ClampLength(onScreen, 1f);
            }
        }
    }
}
