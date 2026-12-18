// temp: 주문 208 봇 탐침. Player의 높이와 자리를 bool로 내보이기만 하고 입력과 이동은 건드리지 않는다. 끝에 치운다.
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;

public class Probe208 : MonoBehaviour
{
    const string Trace = "C:/Users/robor/Documents/GitHub/DJ/tmp/orders/nst-3f57ea23d5a1/208d_probe.txt";

    public bool Grounded;
    public bool Airborne;
    public bool WalkedForward;
    public bool AtRampX;
    public bool OnLedge;
    public bool FellFromLedge;
    public bool AtMiddleX;
    public bool BackSouth;
    public bool AtStairsX;
    public bool OnLanding;

    bool wasOnLedge;
    float next;
    CharacterController cc;
    MonoBehaviour spc;
    MethodInfo isGroundedMethod;

    // 플레이는 디스크의 씬을 다시 읽으므로, 씬을 저장하지 않고 플레이가 씬을 읽은 뒤에 붙인다.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Attach()
    {
        if (SceneManager.GetActiveScene().name != "ThirdPerson3D") return;
        var found = UnityEngine.Object.FindFirstObjectByType<CharacterController>();
        if (found == null)
        {
            File.WriteAllText(Trace, "no CharacterController in the scene\n");
            return;
        }
        found.gameObject.AddComponent<Probe208>();
    }

    void Awake()
    {
        cc = GetComponent<CharacterController>();
        File.WriteAllText(Trace, "probe on " + gameObject.name + " slope " + cc.slopeLimit + " step " + cc.stepOffset + "\n");
    }

    void LateUpdate()
    {
        Vector3 p = transform.position;
        // 샘플 SimplePlayerController는 땅에서 아래 속도를 0으로 두고 Move하므로 cc.isGrounded가 서 있어도 false다. 샘플 자신의 IsGrounded()를 읽는다.
        if (spc == null)
        {
            spc = GetComponents<MonoBehaviour>().FirstOrDefault(m => m != null && m.GetType().Name == "SimplePlayerController");
            if (spc != null) isGroundedMethod = spc.GetType().GetMethod("IsGrounded", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null);
        }
        Grounded = isGroundedMethod != null ? (bool)isGroundedMethod.Invoke(spc, null) : cc.isGrounded;
        Airborne = !Grounded;
        WalkedForward = p.z > -5f;
        AtRampX = p.x < -5.7f;
        OnLedge = p.y > 1.4f;
        if (OnLedge) wasOnLedge = true;
        if (wasOnLedge && p.y < 0.1f) FellFromLedge = true;
        AtMiddleX = p.x > -0.5f;
        BackSouth = p.z < -1f;
        AtStairsX = p.x > 5.7f;
        OnLanding = p.y > 0.75f && p.x > 5f;
        if (Time.time >= next)
        {
            next = Time.time + 0.25f;
            Camera cam = Camera.main;
            string fwd = cam != null ? cam.transform.forward.ToString("F2") : "none";
            File.AppendAllText(Trace, Time.time.ToString("F2") + " pos " + p.ToString("F2") + " grounded " + Grounded + " cc " + cc.isGrounded + " spc " + (isGroundedMethod != null) + " camfwd " + fwd + "\n");
        }
    }
}
