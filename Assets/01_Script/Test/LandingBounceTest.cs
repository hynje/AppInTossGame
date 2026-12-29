#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEngine;

/// <summary>
/// 착지할 때 튀는지, 벽과 발판 옆면·아랫면에서 제대로 반사되는지 측정한다.
/// LandingTestScene의 캐릭터에만 붙인다. FrogController는 Jumping 상태로 만들어 실제 충돌 처리를 그대로 실행한다.
/// 결과는 Logs/landing-bounce-(라벨).csv에 저장한다. 라벨은 명령줄 인자 -bounceLabel로도 지정할 수 있다.
/// </summary>
public class LandingBounceTest : MonoBehaviour
{
    [Header("참조 (씬 생성 스크립트가 채움)")]
    public Platform platform;
    public MovingPlatform movingPlatform;
    public Collider2D wall;
    public PhysicsMaterial2D nonBounceMaterial;

    [Header("측정 조건")]
    public string resultLabel = "editor";
    [Tooltip("물리 스텝 중 닿는 시점을 바꾸기 위한 시작 거리 단계 수")]
    public int phaseSteps = 5;
    [Tooltip("첫 접촉 후 기록할 시간(초)")]
    public float recordSeconds = 1f;
    [Tooltip("이 높이(유닛)를 넘으면 튄 것으로 판정. 접촉 여유값 0.01보다 크게 잡음")]
    public float hopThreshold = 0.02f;
    [Tooltip("반사 속도 허용 오차. 한 스텝 중력분(약 0.2)보다 조금 크게 잡음")]
    public float velocityTolerance = 0.25f;
    [Tooltip("측정 배속. 물리 스텝 간격은 그대로라 결과에 영향 없음")]
    public float measureTimeScale = 4f;

    [Header("눈으로 보기 (켜면 측정 대신 수직 착지를 느리게 반복)")]
    public bool slowMotionView;
    public float viewFallSpeed = 14f;
    public float viewTimeScale = 0.1f;

    private enum Check { Land, LandOnMoving, Reflect, WallJump, Corner }
    private enum Face { Top, Bottom, Right, WallRight, WallCorner, PlatformCorner }

    private class Shot
    {
        public string name;
        public Check check;
        public Face face;
        public Vector2 velocity;
        public bool moving, control;
        public float platformSpeed;
    }

    private struct Sample { public Vector2 pos, vel, platformVel; public int exits; }

    private class Trial
    {
        public Shot shot;
        public int phase, contactIndex = -1, exits;
        public Vector2 normal, vIn, vOut, expected, at01, at03;
        public float hop, settleTime, maxSpeed;
        public bool pass;
        public string note = "";
        public readonly List<Sample> samples = new List<Sample>();
    }

    private const float PlatformLength = 2f;
    private const float MovingY = -4f;
    private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

    private FrogController frog;
    private Rigidbody2D rb, movingBody;
    private BoxCollider2D box;
    private Collider2D platformCollider, movingCollider, target;
    private int enters, exits;
    private Vector2 firstNormal;
    private readonly WaitForFixedUpdate afterPhysics = new WaitForFixedUpdate();

    private IEnumerator Start()
    {
        frog = GetComponent<FrogController>();
        rb = GetComponent<Rigidbody2D>();
        box = GetComponent<BoxCollider2D>();
        platformCollider = platform.GetComponent<Collider2D>();
        movingCollider = movingPlatform.GetComponent<Collider2D>();
        movingBody = movingPlatform.GetComponent<Rigidbody2D>();

        platform.SetCamera(Camera.main);
        platform.Length = PlatformLength;
        movingPlatform.SetCamera(Camera.main);
        movingPlatform.SetCharacter(transform);
        movingPlatform.Length = PlatformLength;

        // 다른 스크립트의 Start와 발판 콜라이더 크기 갱신을 기다린다
        for (int i = 0; i < 5; i++) yield return null;
        for (int i = 0; i < 5; i++) yield return afterPhysics;

        if (slowMotionView)
        {
            Time.timeScale = viewTimeScale;
            var view = new Shot { name = "보기", check = Check.Land, face = Face.Top, velocity = Vector2.down * viewFallSpeed };
            while (true) yield return RunTrial(new Trial { shot = view });
        }

        Time.timeScale = measureTimeScale;
        var trials = new List<Trial>();
        // -bouncePart 1/2 처럼 넘기면 시험을 나눠 여러 에디터에서 동시에 돌릴 수 있다
        string[] part = CommandLineValue("-bouncePart", "1/1").Split('/');
        int partIndex = int.Parse(part[0]) - 1, partCount = int.Parse(part[1]);
        List<Shot> shots = BuildShots();
        for (int n = partIndex; n < shots.Count; n += partCount)
            for (int phase = 0; phase < phaseSteps; phase++)
            {
                var trial = new Trial { shot = shots[n], phase = phase };
                yield return RunTrial(trial);
                trials.Add(trial);
            }
        Time.timeScale = 1f;

        bool allPassed = Report(trials);
        if (Application.isBatchMode) UnityEditor.EditorApplication.Exit(allPassed ? 0 : 1);
    }

    private static List<Shot> BuildShots()
    {
        var shots = new List<Shot>();
        void Add(string name, Check check, Face face, float vx, float vy, bool moving = false, float platformSpeed = 0f, bool control = false) =>
            shots.Add(new Shot { name = name, check = check, face = face, velocity = new Vector2(vx, vy), moving = moving, platformSpeed = platformSpeed, control = control });

        foreach (float speed in new[] { 3f, 6f, 10f, 14f }) Add("수직 착지", Check.Land, Face.Top, 0f, -speed);
        foreach (float speed in new[] { 3f, 6f, 10f, 14f }) Add("수직 착지(대조군)", Check.Land, Face.Top, 0f, -speed, control: true);
        foreach (float side in new[] { -1f, 1f })
        {
            Add("비스듬한 착지", Check.Land, Face.Top, side * 3f, -5f);
            Add("비스듬한 착지", Check.Land, Face.Top, side * 6f, -10f);
        }
        foreach (float speed in new[] { 3f, 6f, 10f })
        {
            Add("벽 반사(상승)", Check.Reflect, Face.WallRight, speed, 5f);
            Add("벽 반사(하강)", Check.Reflect, Face.WallRight, speed, -5f);
        }
        Add("옆면 반사(상승)", Check.Reflect, Face.Right, -6f, 3f);
        Add("옆면 반사(하강)", Check.Reflect, Face.Right, -6f, -3f);
        Add("옆면 반사(하강)", Check.Reflect, Face.Right, -10f, -3f);
        Add("아랫면 반사", Check.Reflect, Face.Bottom, 2f, 5f);
        Add("아랫면 반사", Check.Reflect, Face.Bottom, -2f, 10f);
        Add("이동 발판 착지", Check.LandOnMoving, Face.Top, 0f, -6f, true, 2f);
        Add("이동 발판 착지", Check.LandOnMoving, Face.Top, 0f, -10f, true, -2f);
        Add("이동 발판 옆면(마주 옴)", Check.Reflect, Face.Right, -6f, 2f, true, 2f);
        Add("이동 발판 옆면(멀어짐)", Check.Reflect, Face.Right, -6f, 2f, true, -2f);
        Add("이동 발판 옆면(따라옴)", Check.Reflect, Face.Right, 0.5f, 2f, true, 2f);
        Add("벽에 붙은 점프", Check.WallJump, Face.WallCorner, 6f, 6f);
        Add("벽에 붙은 점프", Check.WallJump, Face.WallCorner, 3f, 9f);
        Add("벽+윗면 동시 착지", Check.Land, Face.WallCorner, 6f, -10f);
        Add("벽+윗면 동시 착지", Check.Land, Face.WallCorner, 3f, -5f);
        Add("발판 모서리", Check.Corner, Face.PlatformCorner, -6f, -6f);
        Add("발판 모서리", Check.Corner, Face.PlatformCorner, -3f, -10f);
        return shots;
    }

    /* ---------- 시험 실행 ---------- */
    private IEnumerator RunTrial(Trial trial)
    {
        Shot shot = trial.shot;
        float dt = Time.fixedDeltaTime;

        // 이전 접촉을 끊고 상태를 초기화한다
        target = null;
        SetFrogState("Idle");
        rb.linearVelocity = Vector2.zero;
        rb.position = new Vector2(0f, 4f);
        // 벽 모서리 시험에서는 발판을 오른쪽 벽에 붙인다
        float wallX = WallInnerRight();
        platform.transform.position = new Vector3(shot.face == Face.WallCorner ? wallX - PlatformLength / 2f : 0f, 0f, 0f);
        Physics2D.SyncTransforms();
        yield return afterPhysics;
        yield return afterPhysics;
        SetHidden(frog, "isGrounded", false);
        SetHidden(frog, "stayTime", 0f);

        if (shot.moving)
        {
            movingBody.position = new Vector2(0f, MovingY);
            SetHidden(movingPlatform, "isMove", true);
            SetHidden(movingPlatform, "flag", 1);
            movingPlatform.Velocity = shot.platformSpeed;
            movingBody.linearVelocity = new Vector2(shot.platformSpeed, 0f);
            Physics2D.SyncTransforms();
        }

        Collider2D surface = shot.moving ? movingCollider : platformCollider;
        target = shot.face == Face.WallRight || shot.check == Check.WallJump ? wall : surface;
        Vector2 half = box.size / 2f;

        if (shot.check == Check.WallJump)
        {
            // 벽과 발판에 모두 닿은 채로 멈춘 뒤 벽 쪽으로 점프한다
            rb.position = new Vector2(wallX - half.x - 0.005f - box.offset.x, surface.bounds.max.y + half.y - box.offset.y + 0.005f);
            for (int i = 0; i < 10 + trial.phase; i++) yield return afterPhysics;
            if (!rb.IsTouching(wall)) trial.note = "시작할 때 벽에 닿지 않음";
            // FrogController의 점프와 같은 순서
            rb.linearVelocity = Vector2.zero;
            rb.AddForce(shot.velocity * rb.mass, ForceMode2D.Impulse);
            SetFrogState("Jumping");
            trial.contactIndex = 0;
            trial.vIn = shot.velocity;
            trial.normal = Vector2.left;
        }
        else
        {
            // 닿을 때의 중심 위치에서 속도 반대 방향으로 2~3스텝 물러난 곳에서 출발한다
            Bounds b = surface.bounds;
            Vector2 contact;
            switch (shot.face)
            {
                case Face.Top: contact = new Vector2(b.center.x, b.max.y + half.y); break;
                case Face.Bottom: contact = new Vector2(b.center.x, b.min.y - half.y); break;
                case Face.Right: contact = new Vector2(b.max.x + half.x, b.center.y); break;
                case Face.WallRight: contact = new Vector2(wallX - half.x, 3f); break;
                case Face.WallCorner: contact = new Vector2(wallX - half.x, b.max.y + half.y); break;
                default: contact = new Vector2(b.max.x + half.x, b.max.y + half.y); break;
            }
            Vector2 relative = shot.velocity - new Vector2(shot.moving ? shot.platformSpeed : 0f, 0f);
            float stepsBack = 2f + (float)trial.phase / phaseSteps;
            rb.position = contact - relative * dt * stepsBack - box.offset;
            SetFrogState("Jumping");
            rb.linearVelocity = shot.velocity;
        }
        if (shot.control) rb.sharedMaterial = nonBounceMaterial;

        enters = exits = 0;
        Record(trial);
        for (int i = 0; i < 50 && trial.contactIndex < 0; i++)
        {
            yield return afterPhysics;
            Record(trial);
            if (enters > 0)
            {
                trial.contactIndex = trial.samples.Count - 1;
                trial.normal = firstNormal;
                trial.vIn = trial.samples[trial.contactIndex - 1].vel;
            }
        }
        if (trial.contactIndex < 0)
        {
            trial.note = "닿지 않음";
            yield break;
        }

        int recordSteps = Mathf.CeilToInt(recordSeconds / dt);
        for (int i = 0; i < recordSteps; i++)
        {
            yield return afterPhysics;
            Record(trial);
        }
        Analyze(trial);
    }

    private void Record(Trial trial)
    {
        trial.samples.Add(new Sample
        {
            pos = rb.position,
            vel = rb.linearVelocity,
            platformVel = trial.shot.moving ? movingBody.linearVelocity : Vector2.zero,
            exits = exits
        });
    }

    /* ---------- 판정 ---------- */
    private void Analyze(Trial trial)
    {
        float dt = Time.fixedDeltaTime;
        List<Sample> s = trial.samples;
        int c = trial.contactIndex;
        Sample last = s[s.Count - 1];
        trial.exits = last.exits;
        trial.at01 = s[Mathf.Min(s.Count - 1, c + Mathf.RoundToInt(0.1f / dt))].pos;
        trial.at03 = s[Mathf.Min(s.Count - 1, c + Mathf.RoundToInt(0.3f / dt))].pos;

        int lastMoving = c;
        for (int i = c; i < s.Count; i++)
        {
            float height = s[i].pos.y - last.pos.y;
            trial.hop = Mathf.Max(trial.hop, height);
            if (Mathf.Abs(height) > 0.002f) lastMoving = i + 1;
        }
        trial.settleTime = (lastMoving - c) * dt;
        bool settled = Mathf.Abs(last.vel.y) < 0.01f;

        switch (trial.shot.check)
        {
            case Check.Land:
                trial.vOut = s[c].vel;
                trial.pass = settled && trial.hop <= hopThreshold && trial.exits == 0;
                break;

            case Check.LandOnMoving:
                // 발판은 약 0.34초마다 벽 앞에서 방향을 바꾸므로 그 전에 따라가는지 본다
                Sample riding = s[c + Mathf.RoundToInt(0.2f / dt)];
                trial.vOut = riding.vel;
                trial.expected = riding.platformVel;
                trial.pass = settled && trial.hop <= hopThreshold && trial.exits == 0
                             && Mathf.Abs(riding.vel.x - riding.platformVel.x) <= velocityTolerance;
                break;

            case Check.Reflect:
            {
                Vector2 surfaceVel = s[c - 1].platformVel;
                Vector2 before = trial.vIn + Physics2D.gravity * (rb.gravityScale * dt);
                trial.expected = Vector2.Reflect(before - surfaceVel, trial.normal) + surfaceVel;
                trial.vOut = s[c].vel;
                trial.pass = Near(trial.vOut, trial.expected, velocityTolerance);
                break;
            }

            case Check.WallJump:
            {
                const int steps = 3;
                trial.vOut = s[steps].vel;
                trial.expected = new Vector2(-trial.vIn.x, trial.vIn.y) + Physics2D.gravity * (rb.gravityScale * dt * steps);
                trial.pass = trial.note == "" && Near(trial.vOut, trial.expected, velocityTolerance);
                break;
            }

            case Check.Corner:
            {
                trial.vOut = s[c].vel;
                // 에너지로 비교한다. 떨어지며 빨라지는 것은 정상이다
                float start = 0.5f * s[0].vel.sqrMagnitude - Physics2D.gravity.y * s[0].pos.y;
                float limit = 0.5f * s[0].vel.magnitude * velocityTolerance * 2f + 0.5f;
                trial.pass = true;
                for (int i = c; i < s.Count; i++)
                {
                    trial.maxSpeed = Mathf.Max(trial.maxSpeed, s[i].vel.magnitude);
                    if (0.5f * s[i].vel.sqrMagnitude - Physics2D.gravity.y * s[i].pos.y > start + limit)
                    {
                        trial.pass = false;
                        trial.note = "비정상 가속";
                    }
                }
                ColliderDistance2D d = box.Distance(platformCollider);
                if (d.isValid && d.distance < -0.03f)
                {
                    trial.pass = false;
                    trial.note = "발판에 끼임";
                }
                break;
            }
        }
    }

    private static bool Near(Vector2 a, Vector2 b, float tolerance) =>
        Mathf.Abs(a.x - b.x) <= tolerance && Mathf.Abs(a.y - b.y) <= tolerance;

    private bool Report(List<Trial> trials)
    {
        string label = CommandLineValue("-bounceLabel", resultLabel);

        var csv = new StringBuilder("test,vx,vy,platformSpeed,phase,pass,normalX,normalY,outX,outY,expectedX,expectedY,hop,exits,settleSeconds,x01,y01,x03,y03,maxSpeed,note\n");
        var order = new List<Shot>();
        var passed = new Dictionary<Shot, int>();
        var worst = new Dictionary<Shot, Trial>();
        int total = 0;
        foreach (Trial t in trials)
        {
            Shot q = t.shot;
            if (!passed.ContainsKey(q)) { passed[q] = 0; order.Add(q); worst[q] = t; }
            if (t.pass) { passed[q]++; total++; }
            if (Badness(t) > Badness(worst[q])) worst[q] = t;
            csv.AppendLine(FormattableString.Invariant(
                $"{q.name},{q.velocity.x},{q.velocity.y},{q.platformSpeed},{t.phase},{t.pass},{t.normal.x:F2},{t.normal.y:F2},{t.vOut.x:F3},{t.vOut.y:F3},{t.expected.x:F3},{t.expected.y:F3},{t.hop:F4},{t.exits},{t.settleTime:F2},{t.at01.x:F3},{t.at01.y:F3},{t.at03.x:F3},{t.at03.y:F3},{t.maxSpeed:F2},{t.note}"));
        }

        var table = new StringBuilder($"[착지·반사 측정] {label}: {total}/{trials.Count} 통과\n시험\t속도\t통과\t가장 나쁜 시험\n");
        foreach (Shot q in order)
        {
            Trial w = worst[q];
            bool landing = q.check == Check.Land || q.check == Check.LandOnMoving;
            string detail = landing ? $"튐 {w.hop:F3}, Exit {w.exits}, 멈춤 {w.settleTime:F2}초" : $"결과 {w.vOut}, 기대 {w.expected}, 노멀 {w.normal}";
            table.AppendLine($"{q.name}\t{q.velocity}\t{passed[q]}/{phaseSteps}\t{detail} {w.note}");
        }
        Debug.Log(table.ToString());

        string dir = Path.Combine(Application.dataPath, "..", "Logs");
        Directory.CreateDirectory(dir);
        string path = Path.GetFullPath(Path.Combine(dir, $"landing-bounce-{label}.csv"));
        File.WriteAllText(path, csv.ToString());
        Debug.Log("[착지·반사 측정] 시험별 결과: " + path);
        return total == trials.Count;
    }

    private static float Badness(Trial t)
    {
        if (t.contactIndex < 0) return float.MaxValue;
        bool landing = t.shot.check == Check.Land || t.shot.check == Check.LandOnMoving;
        return (t.pass ? 0f : 1000f) + (landing ? t.hop : (t.vOut - t.expected).magnitude);
    }

    /* ---------- 도우미 ---------- */
    private static string CommandLineValue(string name, string fallback)
    {
        string[] args = Environment.GetCommandLineArgs();
        int index = Array.IndexOf(args, name);
        return index >= 0 && index + 1 < args.Length ? args[index + 1] : fallback;
    }

    // 벽은 좌우 두 덩어리인 하나의 콜라이더라 안쪽 면을 레이캐스트로 찾는다
    private float WallInnerRight()
    {
        RaycastHit2D hit = Physics2D.Raycast(new Vector2(0f, 6f), Vector2.right, 20f, 1 << wall.gameObject.layer);
        if (hit.collider == null) throw new InvalidOperationException("오른쪽 벽을 찾을 수 없음");
        return hit.point.x;
    }

    // 게임 코드에 테스트용 함수를 넣지 않으려고 리플렉션으로 상태를 바꾼다
    private void SetFrogState(string stateName)
    {
        Type stateType = typeof(FrogController).GetNestedType("State", BindingFlags.NonPublic);
        typeof(FrogController).GetMethod("SetState", Hidden).Invoke(frog, new[] { Enum.Parse(stateType, stateName) });
    }

    private static void SetHidden(object owner, string field, object value)
    {
        FieldInfo info = owner.GetType().GetField(field, Hidden);
        if (info == null) throw new MissingFieldException(owner.GetType().Name, field);
        info.SetValue(owner, value);
    }

    private void OnCollisionEnter2D(Collision2D other)
    {
        if (other.collider != target) return;
        if (enters == 0) firstNormal = other.GetContact(0).normal;
        enters++;
    }

    private void OnCollisionExit2D(Collision2D other)
    {
        if (other.collider == target) exits++;
    }
}
#endif
