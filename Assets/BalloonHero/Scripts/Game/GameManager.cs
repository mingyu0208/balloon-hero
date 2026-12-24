using System.Collections.Generic;
using UnityEngine;

namespace BalloonHero
{
    /// <summary>
    /// 씬에 이 컴포넌트 하나만 있으면 게임이 시작된다.
    /// 규칙은 RunModel이 정하고, 여기서는 입력을 전달하고 결과에 맞는 연출을 부른다.
    /// </summary>
    public sealed class GameManager : MonoBehaviour
    {
        const string BestKey = "BalloonHero.Best3D", ClearedKey = "BalloonHero.Cleared", OldUnlockKey = "BalloonHero.Unlocked", ChapterKey = "BalloonHero.Chapter", ViewKey = "BalloonHero.FirstPerson", NameKey = "BalloonHero.Name";
        const float ThrowRange = 11.5f, BoxRange = 7.5f, AimCone = 32f;

        readonly RunModel model = new RunModel();
        readonly List<Villain> targets = new List<Villain>();
        World world;
        Arena arena;
        Hero hero;
        Droplets droplets;
        Crates crates;
        TitleCast cast;
        SplashFx fx;
        CameraRig rig;
        PostEffects post;
        GameAudio sound;
        TimeDirector time;
        GameUI ui;
        SkillCaster skills;
        float danger, ice, popSound;
        bool startAfterName;
        bool wasLocked;

        public RunModel Model => model;
        public Arena Arena => arena;
        public Hero Hero => hero;
        public Droplets Droplets => droplets;
        public CameraRig Rig => rig;
        public Crates Crates => crates;
        public int Best { get; private set; }
        /// <summary>지금까지 열린 단계.</summary>
        int cleared;     // 깬 단계를 비트로 모은 값
        public bool IsCleared(int chapter) => (cleared >> (chapter - 1) & 1) != 0;
        /// <summary>제목 화면에서 고른 단계.</summary>
        public int Selected { get; private set; }
        /// <summary>플레이어가 정한 이름. 아직 안 정했으면 빈 글자. 이 기기에만 저장한다.</summary>
        public string HeroName { get; private set; }

        void Awake()
        {
            // 웹에서는 브라우저가 화면 주기에 맞춰 준다
            if (Application.platform != RuntimePlatform.WebGLPlayer) Application.targetFrameRate = 60;
            if (Application.isMobilePlatform)
            {
                Screen.sleepTimeout = SleepTimeout.NeverSleep;
                LimitResolution();
            }
            GameQuality.Apply();
            HeroName = PlayerPrefs.GetString(NameKey, "");
            Best = PlayerPrefs.GetInt(BestKey, 0);
            // 예전에는 차례로 열렸으므로 열린 단계 앞까지는 깬 것이다
            cleared = PlayerPrefs.GetInt(ClearedKey, (1 << Mathf.Clamp(PlayerPrefs.GetInt(OldUnlockKey, 1), 1, LevelConfig.Chapters) - 1) - 1);
            Selected = Mathf.Clamp(PlayerPrefs.GetInt(ChapterKey, 1), 1, LevelConfig.Chapters);

            var cam = Camera.main;
            if (cam == null)
            {
                var go = new GameObject("Main Camera") { tag = "MainCamera" };
                cam = go.AddComponent<Camera>();
                go.AddComponent<AudioListener>();
            }
            post = cam.gameObject.AddComponent<PostEffects>();
            time = gameObject.AddComponent<TimeDirector>();
            sound = gameObject.AddComponent<GameAudio>();
            sound.Init();
            world = NewChild<World>("World");
            world.Init();
            hero = NewChild<Hero>("Hero");
            hero.Build();
            rig = NewChild<CameraRig>("Camera Rig");
            rig.Init(cam, hero, world);
            rig.SetFirstPerson(PlayerPrefs.GetInt(ViewKey, 0) == 1);
            droplets = NewChild<Droplets>("Droplets");
            droplets.Init();
            droplets.Drunk += OnDrunk;
            arena = NewChild<Arena>("Arena");
            arena.Init(hero, world);
            arena.VillainHit += OnVillainHit;
            arena.Splashed += OnSplashed;
            arena.SpikeDown += OnSpikeDown;
            arena.SpikeThrown += s => { if (!Quiet) sound.Play("miss", 0.4f, 0.7f, 0.06f, Pan(s.Position)); };
            arena.HeroTouched += OnHeroTouched;
            fx = NewChild<SplashFx>("Effects");
            fx.Init();
            crates = NewChild<Crates>("Crates");
            crates.Init(world);
            crates.Opened += OnBoxOpened;
            crates.Taken += OnItemTaken;
            arena.HitsBox = b => crates.Touches(b.Position, b.HitRadius);
            cast = NewChild<TitleCast>("Title Cast");
            skills = NewChild<SkillCaster>("Skills");
            skills.Init(model, arena, hero, rig, fx);
            skills.Cast += OnSkillCast;
            ui = NewChild<GameUI>("UI");
            ui.Init(this, sound, cam);
            model.ChapterStarted += OnChapterStarted;
            model.StateChanged += OnStateChanged;
            EnterChapter(Selected);
            Restart();
            ui.Show(RunState.Title);
        }

        /// <summary>고해상도 휴대폰에서 버벅이거나 뜨거워지지 않게 그리는 크기를 줄인다.</summary>
        static void LimitResolution()
        {
            const int MaxShort = 900;
            int small = Mathf.Min(Screen.width, Screen.height);
            if (Application.platform != RuntimePlatform.Android || small <= MaxShort) return;
            float k = (float)MaxShort / small;
            Screen.SetResolution(Mathf.RoundToInt(Screen.width * k), Mathf.RoundToInt(Screen.height * k), true);
        }

        T NewChild<T>(string n) where T : Component
        {
            var go = new GameObject(n);
            go.transform.SetParent(transform, false);
            return go.AddComponent<T>();
        }

        // ---- 버튼에서 부르는 명령 ----
        /// <summary>첫 화면의 시작 버튼. 이름을 아직 안 정했으면 먼저 묻는다.</summary>
        public void Play() { if (HeroName.Length == 0) AskName(true); else StartGame(); }
        public void AskName(bool thenStart) { startAfterName = thenStart; ui.AskName(HeroName); }
        public void SetName(string text)
        {
            HeroName = BossTalk.Clean(text, UiFactory.Knows);
            PlayerPrefs.SetString(NameKey, HeroName);
            PlayerPrefs.Save();
            if (startAfterName && model.State == RunState.Title) StartGame();
            startAfterName = false;
        }

        public void StartGame() => model.StartChapter(Selected);
        public void NextChapter() { SelectChapter(Selected + 1); StartGame(); }
        public void Resume() => model.Resume();
        public void Pause() => model.Pause();
        public void ToTitle() => model.ToTitle();

        public void Choose(int index)
        {
            if (!ui.CardsOpen) return;     // 카드가 보이기 전에 잘못 눌리지 않게 한다
            if (index < 0 || index >= model.Choices.Count) return;
            SkillChoice pick = model.Choices[index];
            if (!model.Choose(index)) return;
            sound.Play("gold", 0.6f, 1.1f, 0f);
            if (pick.Id == SkillId.Heal || !Skills.Awake(pick.Level)) return;
            // 각성: 크게 알리고 둘레의 악당을 물기둥으로 밀어낸다
            ui.Banner("각성!  " + Skills.AwakeName(pick.Id), UiFactory.Gold);
            sound.Play("win", 0.8f, 1.3f, 0f);
            rig.Shake(0.6f);
            fx.Burst(hero.Position, 1f, new Color(1f, 0.85f, 0.35f), 90, 9f);
            skills.StartWave(hero.Position, 6f, 2.2f);
        }

        /// <summary>어느 단계든 마음대로 고른다.</summary>
        public void SelectChapter(int chapter)
        {
            Selected = Mathf.Clamp(chapter, 1, LevelConfig.Chapters);
            PlayerPrefs.SetInt(ChapterKey, Selected);
            EnterChapter(Selected);
            Restart();
        }

        public void ToggleView()
        {
            rig.SetFirstPerson(!rig.FirstPerson);
            PlayerPrefs.SetInt(ViewKey, rig.FirstPerson ? 1 : 0);
            sound.Play("click", 0.5f, 1.3f);
        }

        void EnterChapter(int chapter) { world.SetChapter(chapter); Villain.UseChapter(chapter); }

        void Restart()
        {
            time.ResetAll();
            arena.Clear();
            skills.ResetAll();
            droplets.Clear();
            crates.Clear();
            cast.Clear();
            fx.Clear();
            hero.ResetTo(world.PushOut(new Vector3(0f, 0.7f, 0f), 1.5f));
            rig.ResetView();
            ice = 0f;
        }

        void OnChapterStarted()
        {
            Selected = model.Chapter;
            EnterChapter(model.Chapter);
            Restart();
            ui.Banner(model.Chapter + "단계  " + Theme.Of(model.Chapter).Name, Color.white);
            sound.Play("start", 0.7f, 1f, 0f);
        }

        void OnStateChanged(RunState s)
        {
            time.Paused = s == RunState.Paused || s == RunState.Picking;
            sound.Ducked = s == RunState.Paused;
            LockMouse(s == RunState.Playing);
            if (s == RunState.Title) Restart();
            if (s == RunState.Picking) sound.Play("win", 0.55f, 1.15f, 0f);
            if (s == RunState.Won)
            {
                sound.Play("win", 0.8f, 1f, 0f);
                for (int i = arena.Villains.Count - 1; i >= 0; i--) arena.Remove(arena.Villains[i], (arena.Villains[i].Position - hero.Position).normalized);
                arena.ClearSpikes();
                skills.ResetAll();
                cleared |= 1 << (model.Chapter - 1);
                PlayerPrefs.SetInt(ClearedKey, cleared);
            }
            if (s == RunState.Lost) { skills.Hide(); sound.Play("lose", 0.9f, 1f, 0f); }
            if (s == RunState.Won || s == RunState.Lost)
            {
                bool record = model.Score > Best;
                if (record) { Best = model.Score; PlayerPrefs.SetInt(BestKey, Best); }
                PlayerPrefs.Save();
                time.Cinematic(1.1f);
                ui.SetRecord(record);
            }
            ui.Show(s);
        }

        void LockMouse(bool on)
        {
            on &= !GameInput.TouchMode;
            Cursor.lockState = on ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !on;
            wasLocked = false;
        }

        void Update()
        {
            if (GameInput.PauseKey)
            {
                if (model.State == RunState.Playing) Pause();
                else if (model.State == RunState.Paused) Resume();
                else if (model.State == RunState.Title && Application.platform == RuntimePlatform.Android) Application.Quit();
            }
            float dt = Time.deltaTime, real = Time.unscaledDeltaTime;
            model.Tick(dt);

            RunState now = model.State;
            if (now == RunState.Playing) Play(dt);
            else if (now == RunState.Title) cast.Step(hero, rig, world, dt);
            else if (now == RunState.Picking) { int key = GameInput.PickKey; if (key >= 0) Choose(key); }
            else if (now != RunState.Paused)
            {
                hero.Step(Vector3.zero, 0f, world, dt);
                arena.Step(dt);
            }

            // 무적 시간에는 깜박인다. 졌을 때는 이미 터져서 보이지 않는다.
            bool playing = now != RunState.Title && now != RunState.Won && now != RunState.Lost;
            bool visible = model.State != RunState.Lost && (model.State != RunState.Playing || model.SafeLeft <= RunModel.SafeAfterPick || Mathf.Repeat(Time.time * 9f, 1f) < 0.62f);
            rig.Follow(playing, now == RunState.Title, visible, real);
            world.Follow(hero.Position, rig.Eye);
            danger = Mathf.MoveTowards(danger, playing && model.Lives == 1 ? 1f : 0f, real);
            ice = Mathf.MoveTowards(ice, 0f, dt * 0.8f);
            popSound -= real;
            post.Danger = danger * (0.6f + 0.25f * Mathf.Sin(Time.unscaledTime * 4f));
            post.Ice = ice;
        }

        void Play(float dt)
        {
            // 웹 브라우저에서는 Esc가 마우스 잠금만 풀고 게임에는 오지 않는다. 풀린 순간 멈춘다.
            bool locked = Cursor.lockState == CursorLockMode.Locked;
            if (wasLocked && !locked && !GameInput.TouchMode) { Pause(); return; }
            wasLocked = locked;
            if (!locked && GameInput.Clicked) LockMouse(true);

            if (model.TrySpawn(arena.Villains.Count, out var kind))
            {
                var v = arena.Spawn(kind, model.Config.Speed, model.Config.HpOf(kind));
                if (kind == VillainKind.Boss)
                {
                    v.Final = model.IsMaxLevel;
                    if (v.Final) ui.Talk(VillainShape.NameOf(model.Chapter, kind), BossTalk.Hello(model.Chapter, HeroName));
                    else ui.Banner("대장 등장  " + VillainShape.NameOf(model.Chapter, kind), UiFactory.Red);
                    sound.Play("bomb", 0.8f, 0.7f, 0f);
                    rig.Shake(0.5f);
                }
            }
            if (GameInput.ToggleView) ToggleView();
            if (GameInput.Jump && hero.Jump()) sound.Play("click", 0.5f, 1.5f);
            Vector2 stick = GameInput.Move;
            rig.Turn(GameInput.Look);
            // 휴대폰에서는 옆으로 걸으면 카메라도 천천히 따라 돈다
            if (GameInput.TouchMode && !GameInput.Swiping) rig.Turn(new Vector2(stick.x * (rig.FirstPerson ? 75f : 42f) * dt, 0f));
            hero.Step(rig.ToWorld(stick), Skills.MoveSpeed(model.LevelOf(SkillId.Boots)), world, dt);
            if (GameInput.Bomb) UseBomb();
            if (model.State != RunState.Playing) return;
            crates.Step(hero.Position, hero.Velocity, dt);
            AutoThrow();
            skills.Step(dt);
            if (model.State == RunState.Playing) arena.Step(dt);
            // 레벨이 오르면 상태가 바뀌므로 맨 마지막에 한다
            if (model.State == RunState.Playing) droplets.Step(hero.Position, Skills.DrinkRange(model.LevelOf(SkillId.Magnet)), world, dt);
        }

        /// <summary>3인칭은 가까운 악당부터, 1인칭은 조준점에 가까운 악당부터 저절로 던진다.</summary>
        void AutoThrow()
        {
            arena.Collect(hero.Position, ThrowRange, targets);
            if (rig.FirstPerson)
            {
                targets.RemoveAll(v => Off(v) > AimCone);
                targets.Sort((a, b) => Off(a).CompareTo(Off(b)));
            }
            bool box = crates.Near(hero.Position, BoxRange, out var boxAt);
            if (targets.Count == 0 && !box || !model.TryThrow()) return;
            if (targets.Count > 0) Throw(Skills.ThrowCount(model.LevelOf(SkillId.Multi)), model.LevelOf(SkillId.Big), 0.3f);
            // 지나가는 길의 상자에는 한 발을 더 던진다
            if (!box) return;
            if (targets.Count == 0) { hero.ThrowPose(boxAt); sound.Play("miss", 0.3f, 1.35f); }
            Vector3 from = rig.FirstPerson ? rig.Muzzle : hero.HandPosition;
            arena.Throw(from, boxAt, model.Damage, Skills.SplashRadius(0), 1f);
        }

        float Off(Villain v) => Vector3.Angle(rig.Forward, v.Position - rig.Eye);

        void Throw(int count, int big, float volume)
        {
            bool first = rig.FirstPerson && !Quiet;
            hero.ThrowPose(targets[0].Position);
            Vector3 from = first ? rig.Muzzle : hero.HandPosition;
            for (int i = 0; i < count; i++)
            {
                // 여러 발이면 서로 다른 악당을 노리고, 모자라면 부채꼴로 퍼뜨린다
                var v = targets[i % targets.Count];
                Vector3 to = v.Position + v.Velocity * (v.Frozen ? 0f : (v.Position - from).magnitude / WaterBalloon.Speed) - from;
                int round = i / targets.Count;
                to = Quaternion.Euler(0f, round * 11f * (i % 2 == 0 ? 1f : -1f), 0f) * to;
                var b = arena.Throw(from, from + to, model.Damage, Skills.SplashRadius(big), 1f + 0.16f * big);
                b.Splits = i == 0 && Skills.Awake(big);
                if (Skills.Awake(model.LevelOf(SkillId.Power))) b.Gild();
            }
            if (Skills.Awake(model.LevelOf(SkillId.Rapid))) fx.Burst(from, 0.12f, new Color(0.75f, 1f, 1f), 5, 6f);
            if (volume > 0f) sound.Play("miss", volume, 1.35f);
        }

        float Pan(Vector3 p)
        {
            Vector3 d = Quaternion.Inverse(rig.Rotation) * (p - hero.Position);
            return Mathf.Clamp(d.x / 9f, -1f, 1f) * 0.6f;
        }

        bool Quiet => model.State == RunState.Title;

        void OnDrunk(int amount)
        {
            if (Quiet) return;
            sound.Play("click", 0.28f, 1.7f + 0.6f * model.Xp / model.Config.XpNeed, 0.02f);
            int before = model.Level;
            model.Drink(amount);
            if (model.Level == before) return;
            fx.Splash(hero.Position, Hero.Radius * 1.5f, new Color(0.45f, 0.85f, 1f), 1.2f);
            arena.Blast(hero.Position, 5f, 9f);
        }

        void OnVillainHit(Villain v, int damage, bool thrown)
        {
            Vector3 pos = v.Position;
            bool boss = v.Kind == VillainKind.Boss, killed = v.Damage(damage);
            Vector3 push = pos - hero.Position;
            push.y = 0f;
            push.Normalize();
            if (!killed) v.Knock(push * 3f);
            else
            {
                arena.Remove(v, push);
                fx.Splash(pos, v.Radius, Color.Lerp(VillainShape.MainColor(model.State == RunState.Title ? Selected : model.Chapter, v.Kind), Color.white, 0.2f), boss ? 3f : 0.6f);
                if (model.State != RunState.Lost) droplets.Burst(pos, RunModel.Drops(v.Kind));
            }
            if (Quiet) return;
            // 한꺼번에 여럿을 맞혀도 소리가 뭉개지지 않게 한다
            if (popSound <= 0f) { popSound = 0.045f; sound.Play("pop", killed ? 0.6f : 0.25f, killed ? 1f : 1.3f, 0.12f, Pan(pos)); }
            if (!killed) return;
            if (boss)
            {
                rig.Shake(1f);
                time.HitStop(0.12f);
                if (v.Final) ui.Talk(VillainShape.NameOf(model.Chapter, v.Kind), BossTalk.Goodbye(model.Chapter, HeroName));
                sound.Play("gold", 0.8f, 1f, 0f);
                ui.FloatText(pos + Vector3.up * v.Radius, model.Lives < RunModel.MaxLives ? "대장 처치!  목숨 +1" : "대장 처치!", UiFactory.Gold);
            }
            // 규칙 적용은 연출 뒤에 한다. 승리하면 상태 변경 이벤트가 바로 나가기 때문이다.
            model.Kill(v.Kind, v.Final);
        }

        void OnSplashed(WaterBalloon b, int hits)
        {
            crates.Splash(b.Position, b.Splash);
            Vector3 p = b.Position;
            bool meteor = !b.Thrown && !b.Homing;
            fx.Splash(p, Mathf.Max(WaterBalloon.Radius * 1.4f, b.Splash * 0.5f), b.WaterTint, meteor ? 0.9f : 0.4f);
            if (Quiet) return;
            if (b.Splits)
                for (int i = 0; i < 3; i++)
                {
                    Vector3 d = Quaternion.Euler(0f, i * 120f + Random.Range(0f, 90f), 0f) * Vector3.forward;
                    arena.Throw(p + Vector3.up * 0.5f, p + d * 2.6f, b.Damage, b.Splash * 0.6f, 1.1f);
                }
            if (meteor && Skills.Awake(model.LevelOf(SkillId.Meteor))) skills.StartWave(p, 4.5f, 1.5f);
            if (meteor) rig.Shake(0.22f);
            sound.Play("splash", meteor ? 0.6f : 0.26f, meteor ? 0.8f : 1.15f, 0.15f, Pan(p));
        }

        void OnBoxOpened(Vector3 p)
        {
            fx.Burst(p, 0.4f, new Color(0.85f, 0.58f, 0.30f), 26, 6f);
            sound.Play("pop", 0.7f, 0.7f, 0.05f, Pan(p));
            ItemKind item = model.OpenBox();
            if (item == ItemKind.Drops) droplets.Burst(p, 6); else crates.Drop(item, new Vector3(p.x, 0.5f, p.z));
        }

        void OnItemTaken(ItemKind item, Vector3 p)
        {
            bool got = model.PickUp(item);
            Vector3 over = hero.Position + Vector3.up + (rig.FirstPerson ? rig.Forward * 3f : Vector3.zero);
            sound.Play("gold", 0.7f, 1.25f, 0f);
            fx.Burst(p, 0.4f, new Color(1f, 0.92f, 0.55f), 24, 5f);
            if (!got) ui.FloatText(over, "가득 참!  +500점", UiFactory.Gold);
            else if (item == ItemKind.Magnet) { droplets.PullAll(); ui.FloatText(over, "자석!", UiFactory.Gold); }
            else if (item == ItemKind.Bomb) ui.FloatText(over, "폭탄 +1", UiFactory.Gold);
            else ui.FloatText(over, "목숨 +1", UiFactory.Red);
        }

        /// <summary>화면에 보이는 악당을 모두 쓰러뜨린다. 대장은 한 번에 죽지 않고 최대 체력의 절반을 잃는다.</summary>
        public void UseBomb()
        {
            if (!model.UseBomb()) return;
            ui.Flash(new Color(0.75f, 0.95f, 1f, 0.85f));
            sound.Play("bomb", 1f, 0.8f, 0f);
            rig.Shake(1f);
            time.HitStop(0.08f);
            skills.StartWave(hero.Position, 13f, 3.2f);
            fx.Burst(hero.Position, 1f, new Color(0.6f, 0.9f, 1f), 120, 14f);
            arena.ClearSpikes();
            foreach (var v in new List<Villain>(arena.Villains))
            {
                // 마지막 대장이 쓰러지면 나머지는 이미 치워져 있다
                if (model.State != RunState.Playing) return;
                if (v.Alive && rig.Sees(v.Position)) OnVillainHit(v, v.Kind == VillainKind.Boss ? (v.MaxHp + 1) / 2 : v.Hp, false);
            }
        }

        void OnSpikeDown(Spike s) => fx.Splash(s.Position, Spike.Radius, new Color(1f, 0.55f, 0.35f), 0.3f);

        void OnHeroTouched(Villain v, Spike s)
        {
            if (Quiet) { if (v != null) arena.Remove(v, (v.Position - hero.Position).normalized); return; }
            if (model.State != RunState.Playing) return;
            HurtResult result = model.Hurt();
            if (result == HurtResult.Ignored) return;      // 무적 시간
            Vector3 over = hero.Position + Vector3.up + (rig.FirstPerson ? rig.Forward * 3f : Vector3.zero);
            if (result == HurtResult.Blocked)
            {
                arena.Blast(hero.Position, 4f, 12f);
                if (Skills.Awake(model.LevelOf(SkillId.Shield))) skills.StartWave(hero.Position, 7.5f, 2.1f);
                sound.Play("splash", 0.9f, 0.8f);
                rig.Shake(0.3f);
                fx.Splash(hero.Position, Hero.Radius * 1.6f, new Color(0.5f, 0.9f, 1f), 1f);
                ui.FloatText(over, "막았다!", UiFactory.Cyan);
                return;
            }
            // 둘러싸여 연달아 맞지 않게 둘레를 밀어낸다
            arena.Blast(hero.Position, 6f, 15f);
            rig.Shake(0.8f);
            time.HitStop(0.09f);
            sound.Play("escape", 0.9f);
            ui.Flash(new Color(1f, 0.1f, 0.15f, 0.42f));
            fx.Splash(hero.Position, Hero.Radius, new Color(0.3f, 0.65f, 1f), model.Lives > 0 ? 0.9f : 3f);
            if (model.Lives > 0) ui.FloatText(over, "으악!  목숨 " + model.Lives + "개", UiFactory.Red);
            else sound.Play("bomb", 1f);
        }

        void OnSkillCast(SkillId id)
        {
            ui.PulseSkill(id);
            if (id == SkillId.Freeze) { ice = 0.9f; sound.Play("gold", 0.4f, 1.7f, 0f); }
            else if (id == SkillId.Wave) sound.Play("splash", 0.7f, 0.6f);
            else sound.Play("miss", 0.25f, 1.1f);
        }

        // 창을 벗어나면 자동으로 멈춘다
        void OnApplicationFocus(bool focused) { if (!focused) model.Pause(); }
        void OnApplicationPause(bool paused) { if (paused) model.Pause(); }
    }
}
