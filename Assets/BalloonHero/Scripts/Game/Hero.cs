using UnityEngine;

namespace BalloonHero
{
    /// <summary>주인공 물풍선. 어느 쪽으로든 걷고, 뛰고, 물풍선을 던진다. 앞쪽은 +z.</summary>
    public sealed class Hero : MonoBehaviour
    {
        public const float Radius = 0.62f;
        const float FootGap = 0.16f, JumpSpeed = 8.6f, Gravity = 21f;

        static readonly Color Skin = new Color(0.05f, 0.42f, 1f), Red = new Color(1f, 0.20f, 0.24f),
            Boot = new Color(1f, 0.72f, 0.16f), Ink = new Color(0.05f, 0.06f, 0.14f);

        Transform body, face, handL, handR, footL, footR, tailA, tailB, held;
        Renderer[] renderers;
        Vector3 velocity;
        float vy, walk, throwAge = 9f, squash, yaw, lookLeft, lookYaw;
        bool grounded = true;

        public Vector3 Position => transform.position;
        /// <summary>땅 위에서 움직이는 속도.</summary>
        public Vector3 Velocity => velocity;
        public Vector3 HandPosition => transform.TransformPoint(new Vector3(0.42f, 0.7f, 0.35f));
        public float ThrowAge => throwAge;

        public void Build()
        {
            body = Parts.Pivot("Body", transform, Vector3.zero);
            var latex = Parts.Add(body, MeshFactory.Balloon(), Materials.Latex, Vector3.zero, Vector3.one * Radius);
            latex.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            Paint(latex, Skin);

            // 얼굴 부품은 -z를 앞으로 보고 만들었으므로 돌려서 붙인다
            face = Parts.Pivot("Face", body, Vector3.zero);
            face.localRotation = Quaternion.Euler(0f, 180f, 0f);
            face.localScale = Vector3.one * Radius;
            Parts.Eyes(face, 0.08f, 0.33f, 0.25f, Ink, 13f, Ink);
            Parts.Solid(face, MeshFactory.Sphere, new Color(0.45f, 0.04f, 0.12f), new Vector3(0f, -0.36f, -0.89f), new Vector3(0.17f, 0.12f, 0.08f));
            Parts.Solid(face, MeshFactory.Sphere, new Color(1f, 0.45f, 0.5f), new Vector3(0f, -0.42f, -0.92f), new Vector3(0.1f, 0.05f, 0.06f));
            for (int s = -1; s <= 1; s += 2)
                Parts.Solid(face, MeshFactory.Sphere, new Color(1f, 0.50f, 0.66f), new Vector3(s * 0.56f, -0.24f, -0.76f), new Vector3(0.12f, 0.08f, 0.06f), default, 0.4f);
            // 히어로 머리띠와 휘날리는 끈
            Parts.Solid(face, MeshFactory.Ring, Red, new Vector3(0f, 0.52f, 0f), new Vector3(0.87f, 1.15f, 0.87f));
            Parts.Solid(face, MeshFactory.Sphere, Red, new Vector3(0f, 0.5f, 0.9f), Vector3.one * 0.12f);
            tailA = Tail(0.1f); tailB = Tail(-0.12f);

            handL = Limb(Vector3.one * 0.17f, Skin * 1.15f);
            handR = Limb(Vector3.one * 0.17f, Skin * 1.15f);
            footL = Limb(new Vector3(0.2f, 0.15f, 0.26f), Boot);
            footR = Limb(new Vector3(0.2f, 0.15f, 0.26f), Boot);
            held = Parts.Pivot("Held", transform, Vector3.zero);
            Paint(Parts.Add(held, MeshFactory.SmallBalloon, Materials.Latex, Vector3.zero, Vector3.one * WaterBalloon.Radius), new Color(1f, 0.25f, 0.5f));
            renderers = GetComponentsInChildren<Renderer>();
        }

        public static void Paint(Renderer r, Color c)
        {
            var block = new MaterialPropertyBlock();
            block.SetColor("_Color", c);
            block.SetVector("_Pole", Vector3.back);
            r.SetPropertyBlock(block);
        }

        Transform Tail(float y)
        {
            var t = Parts.Pivot("Tail", face, new Vector3(0f, 0.5f + y * 0.3f, 0.92f));
            Parts.Solid(t, MeshFactory.Sphere, Red, new Vector3(0f, y, 0.42f), new Vector3(0.05f, 0.1f, 0.46f));
            return t;
        }

        Transform Limb(Vector3 size, Color c)
        {
            var t = Parts.Pivot("Limb", transform, Vector3.zero);
            Parts.Solid(t, MeshFactory.Sphere, c, Vector3.zero, size);
            return t;
        }

        public void ResetTo(Vector3 ground)
        {
            transform.position = new Vector3(ground.x, Radius + FootGap, ground.z);
            velocity = Vector3.zero;
            vy = squash = yaw = lookLeft = 0f;
            throwAge = 9f;
            grounded = true;
            SetVisible(true);
        }

        public void SetVisible(bool on) { foreach (var r in renderers) r.enabled = on; }

        public bool Jump()
        {
            if (!grounded) return false;
            vy = JumpSpeed;
            grounded = false;
            squash = -0.22f;
            return true;
        }

        /// <summary>던지는 동작. 잠깐 던지는 쪽을 바라본다.</summary>
        public void ThrowPose(Vector3 target)
        {
            Vector3 d = target - Position;
            lookYaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            lookLeft = 0.35f;
            throwAge = 0f;
            squash = 0.10f;
        }

        /// <param name="move">월드 기준 이동 방향(길이 0~1)</param>
        public void Step(Vector3 move, float speed, World world, float dt)
        {
            velocity = Vector3.MoveTowards(velocity, move * speed, 48f * dt);
            var p = Position + velocity * dt;
            const float floor = Radius + FootGap;
            vy -= Gravity * dt;
            p.y += vy * dt;
            if (p.y <= floor)
            {
                if (!grounded) squash = 0.24f;
                p.y = floor; vy = 0f; grounded = true;
            }
            transform.position = world.PushOut(p, Radius * 0.8f);

            lookLeft -= dt;
            if (lookLeft > 0f) yaw = Mathf.LerpAngle(yaw, lookYaw, 1f - Mathf.Exp(-24f * dt));
            else if (velocity.sqrMagnitude > 0.3f) yaw = Mathf.LerpAngle(yaw, Mathf.Atan2(velocity.x, velocity.z) * Mathf.Rad2Deg, 1f - Mathf.Exp(-12f * dt));
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            Animate(dt);
        }

        void Animate(float dt)
        {
            throwAge += dt;
            squash = Mathf.Lerp(squash, 0f, 1f - Mathf.Exp(-9f * dt));
            Vector3 local = transform.InverseTransformDirection(velocity);
            bool moving = grounded && velocity.magnitude > 0.5f;
            walk += dt * (moving ? 15f : 3.2f);
            float breathe = Mathf.Sin(walk) * (moving ? 0.04f : 0.02f), sq = squash + breathe;
            body.localScale = new Vector3(1f + sq, 1f - sq, 1f + sq);
            body.localPosition = Vector3.up * (-sq * Radius + (moving ? Mathf.Abs(Mathf.Sin(walk)) * 0.08f : 0f));
            float swing = Mathf.Clamp01(1f - throwAge / 0.24f);
            body.localRotation = Quaternion.Euler(local.z * 1.8f + swing * 16f, 0f, -local.x * 1.8f + (moving ? Mathf.Sin(walk) * 4f : 0f));

            // 던지는 손은 머리 위 뒤쪽에서 앞으로 휘두른다
            float reload = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((throwAge - 0.10f) / 0.2f));
            handR.localPosition = Vector3.Lerp(new Vector3(0.34f, 0.18f, 0.86f), new Vector3(0.56f, 0.6f, -0.22f), reload) + Vector3.up * breathe;
            handL.localPosition = new Vector3(-0.68f, -0.1f + breathe * 2f, 0.22f - (moving ? Mathf.Sin(walk) * 0.22f : 0f));
            held.localPosition = handR.localPosition + new Vector3(0f, 0.32f, 0f);
            held.localScale = Vector3.one * Mathf.Clamp01((throwAge - 0.16f) / 0.12f);

            // 발은 움직이는 방향으로 내딛는다
            Vector3 dir = moving ? local.normalized : Vector3.zero;
            float stride = Mathf.Sin(walk) * 0.26f, tuck = grounded ? 0f : 0.10f, foot = -Radius - 0.03f;
            footL.localPosition = new Vector3(-0.24f, foot + (moving ? Mathf.Max(0f, Mathf.Cos(walk)) * 0.13f : 0f) + tuck, 0.05f) + dir * stride;
            footR.localPosition = new Vector3(0.24f, foot + (moving ? Mathf.Max(0f, -Mathf.Cos(walk)) * 0.13f : 0f) - tuck * 0.5f, 0.05f) - dir * stride;
            float wave = Time.time * 7f, blow = Mathf.Clamp01(velocity.magnitude / 6f);
            tailA.localRotation = Quaternion.Euler(Mathf.Lerp(34f, -6f, blow) + Mathf.Sin(wave) * 13f, 12f, 0f);
            tailB.localRotation = Quaternion.Euler(Mathf.Lerp(48f, 10f, blow) + Mathf.Sin(wave + 1.3f) * 13f, -10f, 0f);
        }
    }
}
