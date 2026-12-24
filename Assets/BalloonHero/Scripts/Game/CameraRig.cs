using UnityEngine;

namespace BalloonHero
{
    /// <summary>주인공을 따라다니는 3인칭 카메라. 버튼 하나로 1인칭으로 바뀐다.</summary>
    public sealed class CameraRig : MonoBehaviour
    {
        const float Distance = 9.2f, DefaultPitch = 30f;

        Camera cam;
        Hero hero;
        World world;
        Transform arm, held;
        float yaw, pitch = DefaultPitch, distance = Distance, shake, blend;
        Vector3 pivot;

        public bool FirstPerson { get; private set; }
        public float Yaw => yaw;
        public Quaternion Rotation => cam.transform.rotation;
        public Vector3 Forward => cam.transform.forward;
        public Vector3 Eye => cam.transform.position;
        /// <summary>1인칭에서 물풍선이 나가는 자리.</summary>
        public Vector3 Muzzle => cam.transform.TransformPoint(new Vector3(0.34f, -0.18f, 0.9f));

        public void Init(Camera camera, Hero player, World ground)
        {
            cam = camera; hero = player; world = ground;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 1000f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.allowMSAA = true;
            // 1인칭에서 보이는 내 손
            arm = Parts.Pivot("First Person Hand", cam.transform, Vector3.zero);
            Parts.Solid(arm, Hero.Glove(1f), Color.white, new Vector3(0f, -0.02f, 0f), Vector3.one * 0.95f);
            Parts.Solid(arm, MeshFactory.Sphere, new Color(0.06f, 0.40f, 1f), new Vector3(0.05f, -0.30f, -0.13f), new Vector3(0.07f, 0.24f, 0.07f), new Vector3(35f, 0f, 14f));
            held = Parts.Pivot("Held", arm, new Vector3(0f, 0.27f, -0.02f));
            Hero.Paint(Parts.Add(held, MeshFactory.SmallBalloon, Materials.Latex, Vector3.zero, Vector3.one * 0.15f), new Color(1f, 0.25f, 0.5f));
            foreach (var r in arm.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            arm.localScale = Vector3.one * 0.7f;
            arm.gameObject.SetActive(false);
        }

        /// <summary>화면에 보이는 자리인지.</summary>
        public bool Sees(Vector3 p)
        {
            Vector3 v = cam.WorldToViewportPoint(p);
            return v.z > 0f && v.z < 34f && v.x > -0.03f && v.x < 1.03f && v.y > -0.05f && v.y < 1.05f;
        }

        public void SetFirstPerson(bool on)
        {
            FirstPerson = on;
            pitch = on ? 2f : DefaultPitch;
        }

        public void ResetView() { yaw = 0f; pitch = FirstPerson ? 2f : DefaultPitch; shake = 0f; pivot = hero.Position; }

        public void Turn(Vector2 look)
        {
            yaw = Mathf.Repeat(yaw + look.x, 360f);
            pitch = Mathf.Clamp(pitch - look.y, FirstPerson ? -40f : 6f, FirstPerson ? 60f : 72f);
        }

        /// <summary>조이스틱 값을 카메라가 보는 방향 기준의 월드 방향으로 바꾼다.</summary>
        public Vector3 ToWorld(Vector2 stick) => Quaternion.Euler(0f, yaw, 0f) * new Vector3(stick.x, 0f, stick.y);

        public void Shake(float amount) => shake = Mathf.Max(shake, amount);

        /// <param name="title">제목 화면에서는 낮고 가깝게, 주인공이 글자 오른쪽에 보이게 잡는다.</param>
        /// <param name="playing">제목과 결과 화면에서는 늘 3인칭으로 보여준다.</param>
        public void Follow(bool playing, bool title, bool heroVisible, float dt)
        {
            blend = Mathf.MoveTowards(blend, FirstPerson && playing ? 1f : 0f, dt * 4f);
            float k = Mathf.SmoothStep(0f, 1f, blend);
            Vector3 p = hero.Position;
            pivot = new Vector3(p.x, Mathf.Lerp(pivot.y, p.y, 1f - Mathf.Exp(-9f * dt)), p.z);
            var turn = Quaternion.Euler(title ? 7f : pitch, yaw + (title ? Mathf.Sin(Time.unscaledTime * 0.35f) * 3f : 0f), 0f);
            float reach = title ? 5.5f : Distance;
            Vector3 center = pivot + Vector3.up * (title ? 1.35f : 1.0f) + (title ? turn * Vector3.right * 1.7f : Vector3.zero), back = turn * Vector3.back;
            float room = Mathf.Max(2.2f, reach * world.Clear(center, center + back * reach));
            distance = Mathf.Lerp(distance, room, 1f - Mathf.Exp((room < distance ? -14f : -3f) * dt));
            Vector3 third = center + back * distance, first = p + Vector3.up * 0.55f;
            third.y = Mathf.Max(third.y, 0.4f);

            shake = Mathf.MoveTowards(shake, 0f, dt * 1.4f);
            float t = Time.unscaledTime * 32f;
            Vector3 jolt = turn * new Vector3(Mathf.PerlinNoise(t, 0f) - 0.5f, Mathf.PerlinNoise(0f, t) - 0.5f, 0f) * shake * Mathf.Lerp(1f, 0.4f, k);
            cam.transform.SetPositionAndRotation(Vector3.Lerp(third, first, k) + jolt, turn);
            // 세로로 긴 창에서는 좌우가 좁아지지 않게 시야를 넓힌다
            float fov = Mathf.Lerp(56f, 72f, k);
            if (cam.aspect < 1.5f) fov = Mathf.Min(95f, 2f * Mathf.Atan(Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad) * 1.5f / Mathf.Max(0.4f, cam.aspect)) * Mathf.Rad2Deg);
            cam.fieldOfView = fov;

            Shader.SetGlobalVector("_HeroPos", center);
            world.SeeThrough(k > 0.5f ? 0f : distance * 0.72f);
            bool inside = k > 0.75f;
            hero.SetVisible(heroVisible && !inside);
            arm.gameObject.SetActive(inside && heroVisible);
            if (!inside) return;
            float age = hero.ThrowAge, swing = Mathf.Clamp01(1f - age / 0.22f), bob = Mathf.Clamp01(hero.Velocity.magnitude / 4f);
            arm.localPosition = new Vector3(0.62f - 0.3f * swing, -0.44f + 0.14f * swing + Mathf.Sin(Time.time * 11f) * 0.014f * bob, 0.72f + 0.3f * swing);
            held.localScale = Vector3.one * Mathf.Clamp01((age - 0.14f) / 0.12f);
        }
    }
}
