using System.Collections.Generic;
using UnityEngine;

// 맞았을 때 숨 돌리기 (2026-11-30 사용자 "적한테 맞았을 때 다음 적이 어차피 또 오니까 연속으로 다 닳아서 죽어 — 시간을 벌게" → C = 충격파 + 짧은 무적)
//  원정에서 실드가 깎이면 (InfiniteStage.LoseShield):
//   · 충격파: 우주선 둘레 hit_push_radius (2.5) 안의 적을 hit_push_dist (1.5) 만큼 뒤로 0.15초에 밀고 hit_stun (0.5초) 멈춰요. 보스는 밀지 않고 멈추기만 (보스 넉백 0 결정)
//   · 짧은 무적: hit_invuln (1초) 동안 닿는 적은 실드를 깎지 않아요 (그냥 사라져요). 그동안 우주선 둘레에 하늘색 막이 깜빡여요
//  hit_guard 0 = 끔 (예전처럼 연달아 깎여요)
public class HitGuard : MonoBehaviour
{
    public static float InvulnUntil;
    public static bool Invulnerable => Time.time < InvulnUntil;
    static HitGuard inst;
    readonly List<(Enemy e, Vector3 from, Vector3 to, float t0)> pushes = new List<(Enemy, Vector3, Vector3, float)>();
    SpriteRenderer bubble;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { InvulnUntil = 0f; inst = null; }

    static HitGuard Get()
    {
        if(inst == null) { var go = new GameObject("HitGuard"); inst = go.AddComponent<HitGuard>(); }
        return inst;
    }

    // 실드가 실제로 깎인 뒤 불러요
    public static void Trigger()
    {
        if(Tuning.Get("hit_guard", 1f) <= 0f) return;
        var wm = WeaponManager.instance;
        if(wm == null || wm.mainWeapon == null) return;
        var g = Get();
        InvulnUntil = Time.time + Tuning.Get("hit_invuln", 1f);
        Vector3 c = wm.mainWeapon.transform.position; c.z = 0f;
        float r = Tuning.Get("hit_push_radius", 2.5f), dist = Tuning.Get("hit_push_dist", 1.5f), stun = Tuning.Get("hit_stun", 0.5f);
        RemasterFx.Ring(c, r, new Color(0.55f, 0.9f, 1f, 0.9f), 0.35f);
        RemasterFx.Burst(c, r * 0.35f, new Color(0.8f, 0.95f, 1f, 0.6f));
        foreach(var e in AugmentManager.EnemiesNear(c, r)) {
            if(e == null || e._state == Enemy.EnemyState.dead) continue;
            e.Stun(stun);
            if(e.IsBoss) continue;
            Vector3 p = e.transform.position, d = p - c; d.z = 0f;
            if(d.sqrMagnitude < 1e-4f) d = Vector3.up;
            g.pushes.Add((e, p, p + d.normalized * dist, Time.time));
        }
    }

    // 증강 반격 (2026-12-02 4단계): 무적 없이 밀쳐내기 고리만 (둘레 r 안 적을 멈추고 뒤로, 보스는 멈추기만)
    public static void PushRing(Vector3 c, float r)
    {
        var g = Get();
        float dist = Tuning.Get("hit_push_dist", 1.5f), stun = Tuning.Get("hit_stun", 0.5f);
        RemasterFx.Ring(c, r, new Color(1f, 0.95f, 0.75f, 0.9f), 0.35f);
        foreach(var e in AugmentManager.EnemiesNear(c, r)) {
            if(e == null || e._state == Enemy.EnemyState.dead) continue;
            e.Stun(stun);
            if(e.IsBoss) continue;
            Vector3 p = e.transform.position, d = p - c; d.z = 0f;
            if(d.sqrMagnitude < 1e-4f) d = Vector3.up;
            g.pushes.Add((e, p, p + d.normalized * dist, Time.time));
        }
    }

    void Update()
    {
        // 밀기 (0.15초에 걸쳐 · 빨리 시작해서 천천히)
        const float dur = 0.15f;
        for(int i = pushes.Count - 1; i >= 0; i--) {
            var (e, from, to, t0) = pushes[i];
            float k = Mathf.Clamp01((Time.time - t0) / dur);
            if(e == null || !e.gameObject.activeInHierarchy || e._state == Enemy.EnemyState.dead) { pushes.RemoveAt(i); continue; }
            float ease = 1f - (1f - k) * (1f - k);
            var p = Vector3.Lerp(from, to, ease); p.z = e.transform.position.z;
            e.transform.position = p;
            if(k >= 1f) pushes.RemoveAt(i);
        }
        // 무적 막 (우주선 둘레 하늘색 원 · 깜빡)
        var wm = WeaponManager.instance;
        bool on = Invulnerable && wm != null && wm.mainWeapon != null;
        if(on && bubble == null) {
            var go = new GameObject("HitGuardBubble");
            bubble = go.AddComponent<SpriteRenderer>();
            bubble.sprite = RemasterFx.CircleSprite;
            bubble.sortingLayerName = RemasterFx.FxLayer; bubble.sortingOrder = 450;
        }
        if(bubble == null) return;
        bubble.enabled = on;
        if(!on) return;
        bubble.transform.position = wm.mainWeapon.transform.position;
        float s = Tuning.Get("hit_bubble_size", 1.6f);
        bubble.transform.localScale = new Vector3(s, s, 1f);
        float left = InvulnUntil - Time.time;
        float blink = Mathf.PingPong(Time.time * 8f, 1f);
        bubble.color = new Color(0.55f, 0.9f, 1f, (0.12f + 0.18f * blink) * Mathf.Clamp01(left / 0.3f + 0.3f));
    }
}
