using UnityEngine;

// 적 처치 화면 흔들림 (2026-11-30 사용자: "피 없이도 멈칫과 흔들림으로 타격감 → 해 봐")
//  - 적이 죽을 때마다 화면이 아주 작게 '툭' (kill_shake 그림 칸 · 1칸 = 화면 세로의 1/780, kill_shake_time 초). 0 이면 꺼짐
//  - 많이 죽어도 계속 흔들리지 않게: kill_shake_gap 초 안에 또 죽으면 무시, 세기는 쌓이지 않아요. 보스는 kill_shake_boss 배
//  - 궁극기의 DOTween 흔들림과 섞이지 않게: 프레임 맨 처음(-1000)에 카메라를 원래 자리로 되돌리고, 그리기 직전(LateUpdate)에만 살짝 옮겨요
//    → 다른 코드는 늘 원래 자리의 카메라를 봐요
[DefaultExecutionOrder(-1000)]
public class KillShake : MonoBehaviour
{
    static KillShake inst;
    Transform cam;
    Vector3 applied;      // 이번 프레임에 더한 만큼 (다음 프레임 맨 처음에 빼요)
    float left, dur, amp, lastKick = -99f;
    Vector2 dir;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { inst = null; }

    public static void Kick(bool boss = false)
    {
        float px = Tuning.Get("kill_shake", 0f);
        if(px <= 0f) return;
        float now = Time.unscaledTime;
        if(!boss && now - inst_lastKick() < Tuning.Get("kill_shake_gap", 0.25f)) return;
        var k = Ensure();
        if(k == null) return;
        var c = k.cam.GetComponent<Camera>();
        float worldPerPx = c != null && c.orthographic ? 2f * c.orthographicSize / 780f : 0.02f;
        float a = px * worldPerPx * (boss ? Tuning.Get("kill_shake_boss", 3f) : 1f);
        // 세기는 쌓지 않고 더 센 쪽으로만 (많이 죽어도 같은 세기)
        if(k.left <= 0f || a >= k.amp * (k.left / Mathf.Max(0.0001f, k.dur))) {
            k.amp = a;
            k.dur = k.left = Mathf.Max(0.01f, Tuning.Get("kill_shake_time", 0.08f) * (boss ? 2f : 1f));
            float ang = Random.Range(0f, Mathf.PI * 2f);
            k.dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
        }
        k.lastKick = now;
    }
    static float inst_lastKick() => inst != null ? inst.lastKick : -99f;

    static KillShake Ensure()
    {
        if(inst != null && inst.cam != null) return inst;
        Camera c = GameManager.instance != null && GameManager.instance.mainCamera != null ? GameManager.instance.mainCamera : Camera.main;
        if(c == null) return null;
        inst = c.GetComponent<KillShake>();
        if(inst == null) inst = c.gameObject.AddComponent<KillShake>();
        inst.cam = c.transform;
        return inst;
    }

    // 프레임 맨 처음: 원래 자리로
    void Update()
    {
        if(cam == null) cam = transform;
        if(applied != Vector3.zero) { cam.position -= applied; applied = Vector3.zero; }
    }

    // 그리기 직전: 흔들린 자리로 (방향을 번갈아 뒤집으며 빠르게 줄어요)
    void LateUpdate()
    {
        if(left <= 0f) return;
        left -= Time.unscaledDeltaTime;
        float k = Mathf.Clamp01(left / Mathf.Max(0.0001f, dur));
        dir = -dir;                                     // 툭툭 (한 프레임씩 반대쪽)
        Vector2 o = dir * amp * k;                     // 곧게 줄어요 (k² 는 폰에서 2픽셀쯤이라 안 느껴졌어요)
        applied = new Vector3(o.x, o.y, 0f);
        cam.position += applied;
    }

    void OnDisable()
    {
        if(cam != null && applied != Vector3.zero) { cam.position -= applied; applied = Vector3.zero; }
        left = 0f;
    }
}
