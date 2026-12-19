// 털난 공 앞면에 픽셀 얼굴을 띄운다. 자리는 BallFaceLogic(눈 둘, 입, 볼 둘)이나 BallCatFaceLogic(고양이 꼴: 작은 눈 둘, 코, 리본)이 세고,
// 여기서는 얼굴의 면에 누운 작은 사각형을 한 메시로 매 프레임 다시 놓는다(화면을 향해 따로 서지 않는다).
// 그림은 코드로 만든 Texture2D(Point 필터)이고, 깊이 판정을 꺼 털 위에 그린다. 동그라미와 화살표보다는 먼저 그려 그 아래에 온다.
// 어느 꼴인지와 리본을 다는지는 값 에셋(HairyBallSettings.catFace, ribbon)이 정한다. 털 색과 두 색 나눔도 여기서 매 프레임 셰이더에 넘긴다(HairyBallLook.Apply).
// 씬 파일은 고치지 않는다. BallFaceBootstrap이 씬이 열릴 때 털난 공을 찾아 붙인다. 고양이 씬(HairSurface가 있는 씬)에는 붙이지 않는다.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace BeforeJam.HairyBall
{
    [DefaultExecutionOrder(1000)] // 공 돌리기가 끝난 뒤에 따라간다
    public class BallFaceLayer : MonoBehaviour
    {
        /// <summary>털(불투명)보다 뒤에, 화살표와 동그라미(Transparent 3000부터, 동그라미 3020)보다 먼저 그린다.</summary>
        public const int RenderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent - 10;
        static readonly Color32 White = new Color32(255, 255, 255, 255);
        static readonly Color32 Dark = new Color32(0x1A, 0x20, 0x35, 255);
        static readonly Color32 Pink = new Color32(0xF2, 0x8B, 0x9B, 255);
        static readonly Color32 Clear = new Color32(0x1A, 0x20, 0x35, 0);

        Transform ball;
        HairyBallGoal goal;
        bool cat;
        // 별똥별이 닿을 때의 놀란 표정: 닿은 수가 늘면 남은 시간을 채우고 프레임마다 줄인다(MeteorFaceLogic).
        MeteorTangle meteor;
        int meteorLookFrame = -1000;
        int lastFallen;
        float startled;

        /// <summary>놀란 표정이 남은 시간(초). 0이면 평소 얼굴이다. 얼굴이 카메라 반대쪽이어도 센다.</summary>
        public float StartledRemaining => startled;
        /// <summary>지금 놀란 표정인지.</summary>
        public bool IsStartled => MeteorFaceLogic.IsStartled(startled);

        void StepStartled(float deltaTime)
        {
            if (meteor == null && Time.frameCount - meteorLookFrame >= 30)
            {
                meteorLookFrame = Time.frameCount;
                meteor = FindFirstObjectByType<MeteorTangle>();
                lastFallen = meteor != null ? meteor.Fallen : 0;
            }
            int now = meteor != null ? meteor.Fallen : lastFallen;
            HairyBallSettings settings = Settings();
            startled = MeteorFaceLogic.Step(startled, deltaTime, lastFallen, now, settings != null ? settings.meteorFaceSeconds : 0.5f);
            lastFallen = now;
        }
        Mesh mesh;
        Material material;
        Texture2D texture;
        readonly BallFaceSpot[] spots = new BallFaceSpot[BallFaceLogic.PartCount];
        readonly Vector3[] corners = new Vector3[4];
        readonly List<Vector3> vertices = new List<Vector3>();
        readonly List<Vector2> uvs = new List<Vector2>();
        readonly List<Color32> colors = new List<Color32>();
        readonly List<int> triangles = new List<int>();
        // 빗는 동안의 나른한 표정: 빗기를 멈춘 뒤 지난 시간을 프레임마다 센다(CombFaceLogic).
        HairyBallBrush brush;
        int brushLookFrame = -1000;
        bool combing;
        float sinceComb = CombFaceLogic.NotYet;

        /// <summary>빗기를 멈춘 뒤 지난 시간(초). 빗는 중이면 0이다.</summary>
        public float SinceComb => sinceComb;
        /// <summary>지금 나른한 표정인지(빗는 중이거나 멈춘 뒤 combFaceHoldSeconds 안).</summary>
        public bool IsDrowsy => CombFaceLogic.IsDrowsy(combing, sinceComb, CombHold());

        float CombHold()
        {
            HairyBallSettings settings = Settings();
            return settings != null ? settings.combFaceHoldSeconds : 0.3f;
        }

        // 왼쪽 단추로 끌어 실제로 빗는 중인지는 붓(HairyBallBrush.IsCombing)이 안다. 오른쪽 끌기로 돌릴 때와 꼬리를 당길 때는 거짓이다.
        void StepComb(float deltaTime)
        {
            if (brush == null && Time.frameCount - brushLookFrame >= 30)
            {
                brushLookFrame = Time.frameCount;
                brush = ball != null ? ball.GetComponentInChildren<HairyBallBrush>() : null;
                if (brush == null) brush = FindFirstObjectByType<HairyBallBrush>();
            }
            combing = brush != null && brush.isActiveAndEnabled && brush.IsCombing;
            sinceComb = CombFaceLogic.Step(sinceComb, deltaTime, combing);
        }

        // 나른한 표정이면 이미 놓인 두 눈(메시의 첫 두 사각형)을 나른한 눈으로 바꿔 놓는다. 코, 볼, 리본은 그대로다.
        // 놀란 표정(별똥별)이 들어오면 Look 의 마지막 인자에 그 표정 중인지를 넘겨, 겹칠 때 놀란 표정이 이기게 한다.
        void DrowsyEyes(float radius)
        {
            if (!cat || !spots[0].visible || vertices.Count < 8) return;
            if (CombFaceLogic.Look(combing, sinceComb, CombHold(), IsStartled) != CombFaceLogic.Drowsy) return;
            RectInt cells = CombFaceLogic.DrowsyEyeCells;
            float u0 = (float)cells.xMin / BallCatFaceLogic.AtlasWidth, u1 = (float)cells.xMax / BallCatFaceLogic.AtlasWidth;
            float v0 = (float)cells.yMin / BallCatFaceLogic.AtlasHeight, v1 = (float)cells.yMax / BallCatFaceLogic.AtlasHeight;
            for (int i = 0; i <= 1; i++)
            {
                CombFaceLogic.EyeQuad(BallCatFaceLogic.Local(i), cells, ball.position, ball.rotation, radius, corners);
                int start = i * 4;
                for (int k = 0; k < 4; k++) vertices[start + k] = corners[k];
                uvs[start] = new Vector2(u0, v0);
                uvs[start + 1] = new Vector2(u0, v1);
                uvs[start + 2] = new Vector2(u1, v1);
                uvs[start + 3] = new Vector2(u1, v0);
            }
        }

        /// <summary>얼굴이 붙은 공.</summary>
        public Transform Ball => ball;
        /// <summary>지금 부분마다의 자리와 보이는지.</summary>
        public IReadOnlyList<BallFaceSpot> Spots => spots;
        /// <summary>재질이 쓰는 셰이더 이름. 확인용이다.</summary>
        public string ShaderName => material != null && material.shader != null ? material.shader.name : string.Empty;
        /// <summary>지금 고양이 꼴 얼굴(작은 눈 둘, 코, 값이 켜져 있으면 리본)을 그리는지.</summary>
        public bool IsCatFace => cat;

        /// <summary>얼굴 구역을 월드 방향으로 알려 준다: 공 중심에서 본 얼굴 가운데 방향(단위 벡터)과 각반경(도). 화살표 겹이 이 안에는 화살표를 띄우지 않는다.
        /// 공이 없으면 false다.</summary>
        public bool TryZone(out Vector3 worldCenter, out float radiusDegrees)
        {
            worldCenter = Vector3.zero;
            radiusDegrees = 0f;
            if (ball == null) return false;
            // 얼굴이 먼저다: 꼬리 자리는 얼굴의 정반대(BallFaceLogic.TailDirection)라 얼굴을 올리지 않는다.
            BallFaceLogic.Zone(BallFaceLogic.TailDirection, out Vector3 local, out radiusDegrees);
            worldCenter = ball.rotation * local;
            return true;
        }

        public void Init(Transform ball)
        {
            this.ball = ball;
            Build();
        }

        void Build()
        {
            if (mesh != null) return;
            texture = BuildTexture();
            mesh = new Mesh { name = "BallFace" };
            mesh.MarkDynamic();
            material = BuildMaterial(texture);
            var filter = gameObject.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            var meshRenderer = gameObject.AddComponent<MeshRenderer>();
            meshRenderer.sharedMaterial = material;
            meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
            meshRenderer.receiveShadows = false;
            meshRenderer.lightProbeUsage = LightProbeUsage.Off;
            meshRenderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }

        /// <summary>눈(모서리를 깎은 어두운 #1A2035 점에 흰 반짝이), 입(양 끝이 올라간 어두운 선), 볼(모서리를 깎은 분홍 #F28B9B 점)을 나란히 둔 그림. 나머지는 투명하고 필터는 Point다.</summary>
        public static Texture2D BuildTexture()
        {
            int w = BallFaceLogic.AtlasWidth, h = BallFaceLogic.AtlasHeight;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                name = "BallFace",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
            };
            var pixels = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    int kind = BallFaceLogic.Texel(x, y);
                    pixels[y * w + x] = kind == 1 ? Dark : kind == 2 ? White : kind == 3 ? Pink : Clear;
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            return tex;
        }

        /// <summary>고양이 꼴 얼굴의 그림: 반짝임 없는 세로 타원 눈, 점 하나인 코, 흰 리본(그늘은 옅은 분홍빛 HairyBallLook.RibbonShade)을 나란히 둔다. 나머지는 투명하고 필터는 Point다.</summary>
        public static Texture2D BuildCatTexture()
        {
            int w = BallCatFaceLogic.AtlasWidth, h = BallCatFaceLogic.AtlasHeight;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                name = "BallCatFace",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
            };
            var pixels = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    int kind = BallCatFaceLogic.Texel(x, y);
                    pixels[y * w + x] = kind == 1 ? Dark : kind == 2 ? White : kind == 3 ? Pink : kind == 4 ? HairyBallLook.RibbonShade : Clear;
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            return tex;
        }

        // 깊이 판정을 끈 투명 재질. UI/Default는 ZTest를 unity_GUIZTestMode로 읽으니 재질에서 Always로 준다.
        static Material BuildMaterial(Texture2D tex)
        {
            Shader shader = Shader.Find("UI/Default");
            if (shader == null) shader = Shader.Find("Hidden/Internal-GUITexture");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            var mat = new Material(shader) { name = "BallFace", mainTexture = tex };
            mat.SetFloat("unity_GUIZTestMode", (float)CompareFunction.Always);
            mat.renderQueue = RenderQueue;
            return mat;
        }

        void LateUpdate()
        {
            if (mesh == null) return;
            if (ball == null)
            {
                Destroy(gameObject); // 공이 사라졌다
                return;
            }
            StepStartled(Time.deltaTime);
            Camera cam = ViewCamera();
            if (cam == null)
            {
                mesh.Clear();
                return;
            }
            StepComb(Time.deltaTime);
            Refresh(cam);
        }

        // 이 공의 값 에셋. 목표(HairyBallGoal)가 들고 있다. 없으면 null이고 예전 꼴(주황 털, 눈과 입과 볼)이다.
        HairyBallSettings Settings()
        {
            if (goal == null && ball != null) goal = ball.GetComponent<HairyBallGoal>();
            if (goal == null) goal = FindFirstObjectByType<HairyBallGoal>();
            return goal != null ? goal.Settings : null;
        }

        /// <summary>지금 공의 돌림과 카메라로 얼굴을 다시 놓는다. LateUpdate가 매 프레임 부른다.</summary>
        public void Refresh(Camera cam)
        {
            if (mesh == null || ball == null || cam == null) return;
            HairyBallSettings settings = Settings();
            // 털 색과 두 색 나눔, 화면 팔레트를 값 에셋대로 셰이더에 넘긴다. 값이 비어 있으면(2층) 셰이더의 주황으로 되돌린다.
            HairyBallLook.Apply(settings);
            bool wantCat = settings != null && settings.catFace;
            if (wantCat != cat)
            {
                cat = wantCat;
                if (texture != null)
                {
                    if (Application.isPlaying) Destroy(texture);
                    else DestroyImmediate(texture);
                }
                texture = cat ? BuildCatTexture() : BuildTexture();
                if (material != null) material.mainTexture = texture;
            }
            float radius = ball.lossyScale.x;
            Transform view = cam.transform;
            // 얼굴 자리는 꼬리 값에 기대지 않는다. 꼬리 자리가 얼굴의 정반대(BallFaceLogic.TailDirection)로 정해진다.
            Vector3 tail = BallFaceLogic.TailDirection;
            BallFaceLogic.Place(ball.position, ball.rotation, radius, tail, view.position, view.forward, cam.orthographic, spots);

            vertices.Clear();
            uvs.Clear();
            colors.Clear();
            triangles.Clear();
            // 사각형은 카메라가 아니라 얼굴의 틀을 따른다(BallFaceLogic.Quad). 카메라의 오른쪽과 위쪽으로 세우면 자리만 공을 따라 돌고
            // 조각은 화면에 똑바로 선 채라, 공을 돌렸을 때 눈, 입, 볼이 따로 놀아 보인다.
            float raise = BallFaceLogic.RaiseDegrees(tail);
            if (cat)
            {
                // 고양이 꼴: 눈 둘, 코, 리본이 같은 틀에 놓여 함께 돌고, 얼굴 한 장의 보임(spots[0].visible)을 따라 함께 숨는다.
                bool ribbon = settings != null && settings.ribbon;
                // 별똥별이 닿은 뒤 잠깐은 눈만 놀란 꼴로 바꿔 그린다(꼴 2는 작은 입도). 코, 볼, 리본은 그대로다.
                int look = MeteorFaceLogic.Look(startled, settings != null ? settings.meteorFaceStyle : MeteorFaceLogic.Squeeze);
                for (int i = 0; i < BallCatFaceLogic.PartCount && spots[0].visible; i++)
                {
                    if (i == BallCatFaceLogic.Ribbon && !ribbon) continue;
                    if (i <= 1 && look != MeteorFaceLogic.Normal)
                    {
                        RectInt eye = look == MeteorFaceLogic.Round ? BallCatFaceLogic.RoundEyeCells : BallCatFaceLogic.SqueezeEyeCells;
                        BallCatFaceLogic.Quad(BallCatFaceLogic.Local(i), eye, ball.position, ball.rotation, radius, corners);
                        // 꼭 감은 눈은 왼눈이 '>', 오른눈은 좌우를 뒤집어 '<'다.
                        AddQuad(eye, BallCatFaceLogic.AtlasWidth, BallCatFaceLogic.AtlasHeight, look == MeteorFaceLogic.Squeeze && i == 1);
                        continue;
                    }
                    if (i == BallCatFaceLogic.Nose && look == MeteorFaceLogic.Round)
                    {
                        BallCatFaceLogic.Quad(BallCatFaceLogic.MouthLocal, BallCatFaceLogic.MouthCells, ball.position, ball.rotation, radius, corners);
                        AddQuad(BallCatFaceLogic.MouthCells, BallCatFaceLogic.AtlasWidth, BallCatFaceLogic.AtlasHeight);
                    }
                    BallCatFaceLogic.Quad(i, ball.position, ball.rotation, radius, corners);
                    AddQuad(BallCatFaceLogic.Cells(i), BallCatFaceLogic.AtlasWidth, BallCatFaceLogic.AtlasHeight);
                }
            }
            else
            {
                for (int i = 0; i < spots.Length; i++)
                {
                    if (!spots[i].visible) continue;
                    BallFaceLogic.Quad(spots[i].part, ball.position, ball.rotation, radius, raise, corners);
                    AddQuad(BallFaceLogic.Cells(spots[i].part), BallFaceLogic.AtlasWidth, BallFaceLogic.AtlasHeight);
                }
            }
            mesh.Clear();
            DrowsyEyes(radius);
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
        }

        // corners에 놓인 사각형 하나를 메시에 더한다. cells는 그림에서 그 조각의 칸이다.
        void AddQuad(RectInt cells, int atlasWidth, int atlasHeight, bool flip = false)
        {
            float u0 = (float)cells.xMin / atlasWidth, u1 = (float)cells.xMax / atlasWidth;
            if (flip) { float swap = u0; u0 = u1; u1 = swap; }
            float v0 = (float)cells.yMin / atlasHeight, v1 = (float)cells.yMax / atlasHeight;
            int start = vertices.Count;
            vertices.Add(corners[0]);
            vertices.Add(corners[1]);
            vertices.Add(corners[2]);
            vertices.Add(corners[3]);
            uvs.Add(new Vector2(u0, v0));
            uvs.Add(new Vector2(u0, v1));
            uvs.Add(new Vector2(u1, v1));
            uvs.Add(new Vector2(u1, v0));
            for (int k = 0; k < 4; k++) colors.Add(White);
            triangles.Add(start);
            triangles.Add(start + 1);
            triangles.Add(start + 2);
            triangles.Add(start);
            triangles.Add(start + 2);
            triangles.Add(start + 3);
        }

        // 공과 같은 씬의 켜진 카메라를 먼저 쓴다(VN 위에 더해 열릴 때 VN 카메라를 잡지 않게). 없으면 Camera.main.
        Camera ViewCamera()
        {
            Scene scene = ball.gameObject.scene;
            Camera[] all = Camera.allCameras;
            for (int i = 0; i < all.Length; i++)
                if (all[i] != null && all[i].gameObject.scene == scene) return all[i];
            return Camera.main;
        }

        void OnDestroy()
        {
            if (mesh != null) Destroy(mesh);
            if (material != null) Destroy(material);
            if (texture != null) Destroy(texture);
        }
    }

    /// <summary>고양이 꼴 얼굴(작은 세로 타원 눈 둘, 점 하나인 코, 얼굴 밑의 리본)의 자리와 그림 셈. 씬도 카메라도 만지지 않는 순수 함수다.
    /// 조각은 모두 BallFaceLogic.Frame의 한 틀에 놓여, 얼굴과 리본의 서로 자리는 공을 어떻게 돌려도 같다. 부분 번호: 0 왼눈, 1 오른눈, 2 코, 3 리본.</summary>
    public static class BallCatFaceLogic
    {
        public const int PartCount = 6;
        public const int Nose = 2;
        public const int Ribbon = 3;
        public const int LeftCheek = 4;
        public const int RightCheek = 5;
        /// <summary>볼의 로컬 가로 벌림. 예전 얼굴의 볼과 같고(BallFaceLogic.CheekX) 눈보다 바깥이다.</summary>
        public const float CheekX = BallFaceLogic.CheekX;
        /// <summary>볼의 로컬 높이. 예전 얼굴에서 눈과 볼의 높이 차(0.145)를 새 눈 높이에서 그대로 내린 자리라, 눈 바로 아래 바깥쪽이고 리본 고리보다 위다.</summary>
        public const float CheekY = EyeY - 0.145f;

        /// <summary>눈 중심의 로컬 가로 벌림(공 반지름 1 기준). 두 눈이 넓게 떨어져 있다.</summary>
        public const float EyeX = 0.19f;
        /// <summary>눈 중심의 로컬 높이. 밝은 털 쪽(나눔 높이보다 위)이다.</summary>
        public const float EyeY = 0.18f;
        /// <summary>코의 로컬 높이. 두 눈 사이 가운데에서 조금 아래다.</summary>
        public const float NoseY = 0.10f;
        /// <summary>리본 그림 가운데의 로컬 높이. 매듭은 그림 가운데보다 위라, 얼굴 바로 밑 두 색의 경계쯤에 온다.</summary>
        public const float RibbonY = -0.34f;
        /// <summary>리본 사각형을 키우는 배수. 기준 그림에서 리본 너비가 두 눈 사이의 두 배쯤이라 그림 칸은 그대로 두고 사각형만 키운다.</summary>
        public const float RibbonScale = 1.25f;

        /// <summary>그림(한 장에 눈, 코, 리본을 나란히 둔다)의 가로 세로 칸 수.</summary>
        public const int AtlasWidth = 60;

        // 별똥별이 닿을 때의 놀란 표정에 쓰는 칸들. 리본 오른쪽(가로 40칸부터)에 둔다. 평소 조각의 칸은 그대로다.
        /// <summary>꼴 1의 눈: 꼭 감은 '&gt;' 5x7(굵기 두 칸). 오른눈은 좌우를 뒤집어 그린다.</summary>
        public static readonly RectInt SqueezeEyeCells = new RectInt(40, 0, 5, 7);
        /// <summary>꼴 2의 눈: 평소(4x7)보다 크고 동그란 7x8, 왼쪽 위에 흰 반짝임 2x2.</summary>
        public static readonly RectInt RoundEyeCells = new RectInt(46, 0, 7, 8);
        /// <summary>꼴 2의 작은 입: 가운데가 빈 동그라미 4x4.</summary>
        public static readonly RectInt MouthCells = new RectInt(54, 0, 4, 4);
        /// <summary>꼴 2의 입의 로컬 높이. 코 바로 아래다.</summary>
        public const float MouthY = 0.015f;
        /// <summary>꼴 2의 입의 방향(공 로컬 단위 구 위).</summary>
        public static Vector3 MouthLocal => new Vector3(0f, MouthY, -Mathf.Sqrt(1f - MouthY * MouthY));

        /// <summary>방향 local에 칸 cells 크기의 사각형 네 모서리(월드). 틀과 차례는 부분의 Quad와 같다. 놀란 눈과 입을 평소 눈 자리와 코 아래에 놓는 데 쓴다.</summary>
        public static void Quad(Vector3 local, RectInt cells, Vector3 center, Quaternion rotation, float radius, Vector3[] corners)
        {
            if (corners == null || corners.Length < 4) return;
            BallFaceLogic.Frame(rotation, 0f, out Vector3 right, out Vector3 up, out _);
            Vector3 c = center + rotation * local * (radius * (1f + BallFaceLogic.Lift));
            float texel = radius * BallFaceLogic.TexelPerRadius;
            Vector3 hx = right * (cells.width * texel * 0.5f);
            Vector3 hy = up * (cells.height * texel * 0.5f);
            corners[0] = c - hx - hy;
            corners[1] = c - hx + hy;
            corners[2] = c + hx + hy;
            corners[3] = c + hx - hy;
        }
        public const int AtlasHeight = 20;
        // 리본의 매듭 가운데(리본 칸 안의 가로, 세로).
        const int KnotX = 15;
        const int KnotY = 13;

        /// <summary>부분의 방향(공 로컬 단위 구 위). 왼쪽은 화면 왼쪽(로컬 -x)이다.</summary>
        public static Vector3 Local(int part)
        {
            float x = part == 0 ? -EyeX : part == 1 ? EyeX : part == LeftCheek ? -CheekX : part == RightCheek ? CheekX : 0f;
            float y = part <= 1 ? EyeY : part == Nose ? NoseY : part >= LeftCheek ? CheekY : RibbonY;
            return new Vector3(x, y, -Mathf.Sqrt(Mathf.Max(0f, 1f - x * x - y * y)));
        }

        /// <summary>부분의 그림 자리(칸): 눈 4x7, 코 2x2, 리본 31x20.</summary>
        public static RectInt Cells(int part)
        {
            if (part <= 1) return new RectInt(0, 0, 4, 7);
            // 코는 2x2다. 2x1 일 때는 세로가 화면 한 칸(픽셀 격자)을 겨우 넘어, 어느 칸도 다 덮지 못하고 털 색과 평균돼
            // 중간 보라의 얼룩이 됐고 더 많이 덮인 한쪽 칸만 어두워 치우쳐 보였다. 2x2 면 가로세로 화면 두 칸 반이라 적어도 한 칸은 온전히 어둡다.
            if (part == Nose) return new RectInt(5, 0, 2, 2);
            if (part >= LeftCheek) return new RectInt(0, 9, 5, 4); // 볼: 예전 볼과 같은 5x4
            return new RectInt(8, 0, 31, 20);
        }

        /// <summary>리본 너비 / 두 눈 중심 사이. 1보다 조금 크다.</summary>
        public static float RibbonWidthPerEyeGap()
        {
            return Cells(Ribbon).width * BallFaceLogic.TexelPerRadius * RibbonScale / (2f * EyeX * (1f + BallFaceLogic.Lift));
        }

        /// <summary>부분의 사각형 네 모서리(월드). 차례와 틀은 BallFaceLogic.Quad와 같다(왼쪽 아래, 왼쪽 위, 오른쪽 위, 오른쪽 아래).</summary>
        public static void Quad(int part, Vector3 center, Quaternion rotation, float radius, Vector3[] corners)
        {
            if (corners == null || corners.Length < 4) return;
            BallFaceLogic.Frame(rotation, 0f, out Vector3 right, out Vector3 up, out _);
            Vector3 c = center + rotation * Local(part) * (radius * (1f + BallFaceLogic.Lift));
            RectInt cells = Cells(part);
            float texel = radius * BallFaceLogic.TexelPerRadius * (part == Ribbon ? RibbonScale : 1f);
            Vector3 hx = right * (cells.width * texel * 0.5f);
            Vector3 hy = up * (cells.height * texel * 0.5f);
            corners[0] = c - hx - hy;
            corners[1] = c - hx + hy;
            corners[2] = c + hx + hy;
            corners[3] = c + hx - hy;
        }

        /// <summary>그림의 칸 (x, y)가 무엇인지(y는 아래에서 위로): 0 투명, 1 어두운 색(눈과 코), 2 흰색(리본), 3 분홍(볼), 4 리본의 그늘.</summary>
        public static int Texel(int x, int y)
        {
            if (x < 0 || y < 0 || x >= AtlasWidth || y >= AtlasHeight) return 0;
            // 나른한 눈(빗는 동안): 왼쪽 위 빈 자리의 아래로 굽은 선. 꼴은 CombFaceLogic.DrowsyTexel 이 정한다.
            if (CombFaceLogic.DrowsyEyeCells.Contains(new Vector2Int(x, y)))
                return CombFaceLogic.DrowsyTexel(x - CombFaceLogic.DrowsyEyeCells.x, y - CombFaceLogic.DrowsyEyeCells.y);
            if (x <= 4 && y >= 9 && y <= 12)
            {
                // 볼: 네 모서리를 깎은 가로로 긴 분홍 점. 예전 얼굴의 볼(BallFaceLogic.Texel)과 같은 꼴이다.
                return (x == 0 || x == 4) && (y == 9 || y == 12) ? 0 : 3;
            }
            if (x <= 3)
            {
                // 눈: 네 모서리를 한 칸씩 깎은 세로 타원 4x7. 반짝임이 없다.
                if (y > 6) return 0;
                return (x == 0 || x == 3) && (y == 0 || y == 6) ? 0 : 1;
            }
            if (x == 5 || x == 6) return y <= 1 ? 1 : 0; // 코: 어두운 점 하나(2x2)
            if (x >= 8 && x <= 38) return RibbonTexel(Mathf.Abs(x - 8 - KnotX), y);
            if (x >= 40 && x <= 44)
            {
                // 꼭 감은 눈 '>': 위아래 끝에서 가운데 줄로 갈수록 오른쪽으로 가는 굵기 두 칸의 꺾은선.
                if (y > 6) return 0;
                int start = 3 - Mathf.Abs(y - 3);
                int lx = x - 40;
                return lx == start || lx == start + 1 ? 1 : 0;
            }
            if (x >= 46 && x <= 52)
            {
                // 동그래진 눈 7x8: 위아래 두 줄을 둥글게 깎고, 왼쪽 위에 흰 반짝임 2x2.
                if (y > 7) return 0;
                int inset = y == 0 || y == 7 ? 2 : y == 1 || y == 6 ? 1 : 0;
                int lx = x - 46;
                if (lx < inset || lx > 6 - inset) return 0;
                return (lx == 1 || lx == 2) && (y == 5 || y == 6) ? 2 : 1;
            }
            if (x >= 54 && x <= 57)
            {
                // 작은 입 4x4: 네 모서리를 깎고 가운데 2x2가 빈 동그라미.
                if (y > 3) return 0;
                int lx = x - 54;
                bool edgeX = lx == 0 || lx == 3, edgeY = y == 0 || y == 3;
                return edgeX && edgeY ? 0 : edgeX || edgeY ? 1 : 0;
            }
            return 0;
        }

        // 리본: 가운데 매듭, 좌우 큰 고리 둘, 아래로 벌어져 늘어진 끈 둘. dx는 매듭 가운데에서의 가로 거리라 좌우가 같다.
        static int RibbonTexel(int dx, int y)
        {
            int dy = Mathf.Abs(y - KnotY);
            if (dx <= 2 && dy <= 2) return y == KnotY - 2 ? 4 : 2; // 매듭, 아래 줄은 그늘
            if (dx >= 3 && dx <= 15)
            {
                // 고리의 세로 반: 매듭 옆에서 좁고 밖으로 갈수록 넓어졌다가 끝에서 둥글게 준다.
                int half = dx <= 3 ? 2 : dx <= 5 ? 3 : dx <= 7 ? 4 : dx <= 9 ? 5 : dx <= 13 ? 6 : dx == 14 ? 5 : 3;
                if (dy <= half)
                {
                    if (y - KnotY == -half) return 4;       // 고리 아래 가장자리의 그늘
                    if (dx <= 7 && y == KnotY) return 4;    // 매듭에서 나가는 주름
                    return 2;
                }
            }
            if (y <= KnotY - 3)
            {
                // 끈: 매듭 밑에서 아래로 갈수록 바깥으로 벌어진다. 안쪽 가장자리가 그늘이다.
                float off = dx - (2f + (KnotY - 3 - y) * 0.6f);
                if (Mathf.Abs(off) <= 1.8f) return off < -0.9f ? 4 : 2;
            }
            return 0;
        }
    }

    /// <summary>값 에셋의 털 색(furRamp 아홉 색)과 두 색 나눔을 털 셰이더(FurBody, FurStrand)와 픽셀 처리 셰이더(HairyBallPixelCells)에 전역 값으로 넘긴다.
    /// furRamp가 아홉 색보다 적으면(2층 HairyBallSettings) 끄고, 셰이더는 제 주황 여섯 색과 14색 팔레트를 그대로 쓴다.</summary>
    public static class HairyBallLook
    {
        /// <summary>털 색의 수. 밝은 쪽부터 어두운 쪽으로 아홉이다.</summary>
        public const int RampCount = 9;
        /// <summary>리본의 그늘(옅은 분홍빛 흰색, E8D6EC).</summary>
        public static readonly Color32 RibbonShade = new Color32(0xE8, 0xD6, 0xEC, 255);
        // 체력 막대의 주황(FFBC72). 털 색이 바뀌어도 막대가 제 색으로 남게 화면 팔레트에 둔다.
        static readonly Color32 BarOrange = new Color32(0xFF, 0xBC, 0x72, 255);
        const int PixelSlots = 16;
        static readonly Vector4[] ramp = new Vector4[RampCount];
        static readonly Vector4[] pixel = new Vector4[PixelSlots];
        static readonly int RampOnId = Shader.PropertyToID("_HairyFurRampOn");
        static readonly int RampId = Shader.PropertyToID("_HairyFurRamp");
        static readonly int SplitId = Shader.PropertyToID("_HairySplit");
        static readonly int SplitBandsId = Shader.PropertyToID("_HairySplitBands");
        static readonly int EarInnerId = Shader.PropertyToID("_HairyEarInner");
        static readonly int PixelId = Shader.PropertyToID("_HairyPixelPalette");
        static readonly int PixelCountId = Shader.PropertyToID("_HairyPixelCount");
        static readonly Vector4[] backdrop = new Vector4[PixelSlots];
        static readonly int BackdropId = Shader.PropertyToID("_HairyBackdropPalette");
        static readonly int BackdropCountId = Shader.PropertyToID("_HairyBackdropCount");

        /// <summary>값 에셋이 털 색을 넘기는지(furRamp가 아홉 색 넘게 찼는지).</summary>
        public static bool HasRamp(HairyBallSettings settings)
        {
            return settings != null && settings.furRamp != null && settings.furRamp.Length >= RampCount;
        }

        public static void Apply(HairyBallSettings settings)
        {
            bool on = HasRamp(settings);
            // 배경의 색 변환이 쓰는 색 띠는 털 색과 따로 넘긴다: 털이 보라여도 방은 주황으로 물든다. 비어 있으면 셰이더의 주황 팔레트를 쓴다.
            int backCount = settings != null && settings.backdropRamp != null ? Mathf.Min(settings.backdropRamp.Length, PixelSlots) : 0;
            for (int i = 0; i < PixelSlots; i++)
            {
                Color b = i < backCount ? settings.backdropRamp[i] : Color.clear;
                backdrop[i] = new Vector4(b.r, b.g, b.b, 0f);
            }
            Shader.SetGlobalVectorArray(BackdropId, backdrop);
            Shader.SetGlobalFloat(BackdropCountId, backCount);
            Shader.SetGlobalFloat(RampOnId, on ? 1f : 0f);
            if (!on)
            {
                Shader.SetGlobalFloat(PixelCountId, 0f);
                Shader.SetGlobalVector(SplitId, Vector4.zero);
                return;
            }
            // 색은 에셋에 적힌 sRGB 값 그대로 넘긴다(셰이더가 제 팔레트와 같은 셈으로 다룬다).
            for (int i = 0; i < RampCount; i++)
            {
                Color c = settings.furRamp[i];
                ramp[i] = new Vector4(c.r, c.g, c.b, 0f);
                pixel[i] = ramp[i];
            }
            // 화면 팔레트의 나머지: 귀 안쪽 분홍, 리본의 그늘, 체력 막대의 주황. w 1은 '그 색에 아주 가까운 칸만 그 색이 된다'는 표시라
            // (볼 분홍과 같은 규칙) 털 칸의 점묘에 이 색들이 섞여 찍히지 않는다.
            Color inner = settings.earInnerColor;
            pixel[RampCount] = new Vector4(inner.r, inner.g, inner.b, 1f);
            pixel[RampCount + 1] = Near(RibbonShade);
            pixel[RampCount + 2] = Near(BarOrange);
            // 다 모인 꼬리의 빛 색 넷(TailGlow, FurBody와 FurStrand의 TailGlowColor): 꼬리만 이 색으로 칠하므로 같은 '아주 가까운 칸만' 규칙으로 둔다.
            int count = RampCount + 3;
            count = AddNear(count, settings.tailGlowLight);
            count = AddNear(count, settings.tailGlowMid);
            count = AddNear(count, settings.tailGlowDeep);
            count = AddNear(count, settings.tailGlowRimColor);
            for (int i = count; i < PixelSlots; i++) pixel[i] = Vector4.zero;
            Shader.SetGlobalVectorArray(RampId, ramp);
            Shader.SetGlobalVectorArray(PixelId, pixel);
            Shader.SetGlobalFloat(PixelCountId, count);
            Shader.SetGlobalVector(SplitId, new Vector4(settings.furSplit ? 1f : 0f, settings.furSplitHeight, settings.furSplitBump, settings.furSplitBumpCells));
            Shader.SetGlobalFloat(SplitBandsId, settings.furSplitBands);
            Shader.SetGlobalVector(EarInnerId, new Vector4(inner.r, inner.g, inner.b, 1f));
        }

        static Vector4 Near(Color32 c)
        {
            return new Vector4(c.r / 255f, c.g / 255f, c.b / 255f, 1f);
        }

        // 화면 팔레트의 다음 칸에 '아주 가까운 칸만' 색 하나를 둔다. 칸이 다 찼으면 넣지 않는다. 다음 칸 번호를 돌려준다.
        static int AddNear(int at, Color c)
        {
            if (at >= PixelSlots) return at;
            pixel[at] = new Vector4(c.r, c.g, c.b, 1f);
            return at + 1;
        }
    }

    /// <summary>씬이 열릴 때 털난 공이 있고 고양이 겉(HairSurface)이 없으면 얼굴 겹을 만들어 붙인다. 같은 공에 두 번 붙이지 않는다.</summary>
    public static class BallFaceBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void OnLoad()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            Attach();
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Attach();

        /// <summary>털난 공(HairyBallBrush, 없으면 ZeroFinder가 붙은 오브젝트)에 얼굴 겹이 없으면 붙인다. 붙였거나 이미 있으면 그 겹을,
        /// 공이 없거나 씬에 HairSurface라는 이름의 컴포넌트가 있으면(고양이는 제 얼굴이 있다) null을 돌려준다.</summary>
        public static BallFaceLayer Attach()
        {
            Transform ball = FindBall();
            if (ball == null) return null;
            if (HasHairSurface()) return null;
            BallFaceLayer[] layers = Object.FindObjectsByType<BallFaceLayer>(FindObjectsSortMode.None);
            for (int i = 0; i < layers.Length; i++)
                if (layers[i] != null && layers[i].Ball == ball) return layers[i];
            var go = new GameObject("Ball Face");
            SceneManager.MoveGameObjectToScene(go, ball.gameObject.scene);
            var layer = go.AddComponent<BallFaceLayer>();
            layer.Init(ball);
            return layer;
        }

        static Transform FindBall()
        {
            HairyBallBrush brush = Object.FindFirstObjectByType<HairyBallBrush>();
            if (brush != null) return brush.transform;
            ZeroFinder finder = Object.FindFirstObjectByType<ZeroFinder>();
            return finder != null ? finder.transform : null;
        }

        // 고양이 씬의 겉(BeforeJam.HairyCat.HairSurface)을 형 이름으로 찾는다. 그 형을 직접 가리키지 않아 고양이 쪽 코드가 바뀌어도 여기는 그대로다.
        static bool HasHairSurface()
        {
            MonoBehaviour[] all = Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None);
            for (int i = 0; i < all.Length; i++)
                if (all[i] != null && all[i].GetType().Name == "HairSurface") return true;
            return false;
        }
    }
}
