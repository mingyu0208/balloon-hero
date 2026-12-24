using UnityEngine;

namespace BalloonHero
{
    /// <summary>주인공 물풍선. 어느 쪽으로든 걷고, 뛰고, 물풍선을 던진다. 앞쪽은 +z.</summary>
    public sealed class Hero : MonoBehaviour
    {
        public const float Radius = 0.62f;
        const float FootGap = 0.16f, JumpSpeed = 8.6f, Gravity = 21f;

        static readonly Color Skin = new Color(0.05f, 0.42f, 1f), Red = new Color(0.96f, 0.13f, 0.19f, 0.5f), Gold = new Color(1f, 0.76f, 0.20f, 3f),
            Shoe = new Color(1f, 0.42f, 0.04f, 1.6f), Ink = new Color(0.04f, 0.05f, 0.14f);

        Transform body, face, handL, handR, footL, footR, tailA, tailB, held;
        readonly Transform[] lids = new Transform[2], limbs = new Transform[4];      // 왼팔, 오른팔, 왼다리, 오른다리
        Cape cape;
        Renderer[] renderers;
        Vector3 velocity;
        float vy, walk, throwAge = 9f, squash, yaw, lookLeft, lookYaw, blink = 2f;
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
            BuildFace();
            tailA = Tail(1f); tailB = Tail(-1f);
            cape = Parts.Pivot("Cape", body, Vector3.zero).gameObject.AddComponent<Cape>();
            cape.Build();

            handL = Part("Hand L", Glove(-1f)); handR = Part("Hand R", Glove(1f));
            footL = Part("Boot L", Boot()); footR = Part("Boot R", Boot());
            for (int i = 0; i < limbs.Length; i++) limbs[i] = Part("Limb", LimbMesh(i < 2 ? 0.075f : 0.085f));
            held = Parts.Pivot("Held", transform, Vector3.zero);
            Paint(Parts.Add(held, MeshFactory.SmallBalloon, Materials.Latex, Vector3.zero, Vector3.one * WaterBalloon.Radius), new Color(1f, 0.25f, 0.5f));
            renderers = GetComponentsInChildren<Renderer>();
        }

        void BuildFace()
        {
            var k = new Kit { Shape = MeshFactory.BodyRadius };
            Color rim = new Color(0.02f, 0.13f, 0.42f), mouth = new Color(0.40f, 0.03f, 0.12f), blush = new Color(1f, 0.46f, 0.62f), white = new Color(1f, 1f, 1f, 1.6f);
            for (int s = -1; s <= 1; s += 2)
            {
                var socket = k.Socket(s * 0.33f, 0.07f, new Vector3(0.265f, 0.33f, 0.17f));
                k.Eye(socket, rim, new Color(0.12f, 0.50f, 1f), new Vector2(s * -7f, -3f), 44f);
                lids[s < 0 ? 0 : 1] = Lid(socket);
                // 끝이 올라간 씩씩한 눈썹
                k.Tube(new[] { k.On(s * 0.12f, 0.335f, 1.07f), k.On(s * 0.32f, 0.425f, 1.08f), k.On(s * 0.55f, 0.43f, 1.05f) }, 0.062f, 0.024f, Ink, Ink, 8, 4);
                k.Decal(Kit.Oval(s * 0.60f, -0.20f, 0.13f, 0.085f), 1.012f, blush, new Color(0.45f, 0.45f, 0.95f), 0.25f, 0.45f);
                // 망토를 잡아 주는 금단추
                k.Ball(new Vector3(s * 0.83f, 0.50f, 0.34f), new Vector3(0.10f, 0.10f, 0.07f), Gold, Kit.Still, 0f, 9);
            }
            // 이를 보이며 웃는 입
            k.Decal(Kit.Mouth(-0.255f, 0.235f, 0.245f, 0.045f), 1.010f, new Color(0.02f, 0.10f, 0.35f));
            k.Decal(Kit.Mouth(-0.268f, 0.210f, 0.215f, 0.040f), 1.017f, mouth);
            k.Decal(Kit.Oval(0f, -0.425f, 0.115f, 0.050f), 1.024f, new Color(1f, 0.42f, 0.48f), 0.2f);
            k.Decal(Kit.Mouth(-0.268f, 0.185f, 0.060f, 0.034f), 1.030f, white, 0.5f);

            // 머리띠: 두 줄 테두리와 물방울 휘장
            k.Band(48f, 64f, 0.055f, Red, 48);
            k.Band(47f, 49.5f, 0.072f, Gold, 48).Band(62.5f, 65f, 0.072f, Gold, 48);
            var old = k.Root;
            Vector3 n = k.NormalOn(0f, 0.56f);
            k.Root = old * Matrix4x4.TRS(k.On(0f, 0.56f, 1.06f), Quaternion.LookRotation(-n), Vector3.one);
            k.Ball(Vector3.zero, new Vector3(0.20f, 0.19f, 0.055f), Gold, Kit.Still, 0f, 14);
            k.Ball(new Vector3(0f, 0f, -0.02f), new Vector3(0.155f, 0.148f, 0.050f), new Color(0.98f, 0.98f, 1f, 1.5f), Kit.Still, 0f, 12);
            k.Add(MeshFactory.Drop, new Vector3(0f, -0.022f, -0.055f), new Vector3(0.072f, 0.072f, 0.035f), new Color(0.10f, 0.60f, 1f, 3f), default, Kit.Still, 0.2f);
            k.Root = old;
            // 뒤통수의 매듭
            k.Ball(new Vector3(0f, 0.56f, 0.90f), new Vector3(0.12f, 0.12f, 0.10f), Red, Kit.Still, 0f, 9);
            for (int s = -1; s <= 1; s += 2) k.Tube(new[] { new Vector3(0f, 0.56f, 0.93f), new Vector3(s * 0.17f, 0.67f, 0.98f), new Vector3(s * 0.30f, 0.58f, 0.95f), new Vector3(s * 0.10f, 0.52f, 0.95f) }, 0.055f, 0.045f, Red, Red, 8, 4, 0.55f);
            // 풍선 꼭지를 묶은 끈
            k.Add(MeshFactory.Ring, new Vector3(0f, 1.19f, 0f), new Vector3(0.075f, 0.42f, 0.075f), Gold);
            Parts.Solid(face, k.Bake("Face"), Color.white, Vector3.zero, Vector3.one);
        }

        /// <summary>깜빡이는 눈꺼풀.</summary>
        Transform Lid(Matrix4x4 socket)
        {
            var hold = Parts.Pivot("Lid", face, socket.GetColumn(3));
            hold.localRotation = socket.rotation;
            hold.localScale = socket.lossyScale;
            var lid = Parts.Pivot("Turn", hold, Vector3.zero);
            Parts.Solid(lid, MeshFactory.Cap(88f), new Color(0.04f, 0.34f, 0.92f), Vector3.zero, Vector3.one * 1.17f);
            return lid;
        }

        public static void Paint(Renderer r, Color c)
        {
            var block = new MaterialPropertyBlock();
            block.SetColor("_Color", c);
            block.SetVector("_Pole", Vector3.back);
            r.SetPropertyBlock(block);
        }

        /// <summary>끝이 갈라진 머리띠 끈.</summary>
        Transform Tail(float side)
        {
            var t = Parts.Pivot("Tail", face, new Vector3(0f, 0.55f, 0.94f));
            var k = new Kit();
            k.Tube(new[] { Vector3.zero, new Vector3(side * 0.10f, 0.05f, 0.20f), new Vector3(side * 0.24f, -0.02f, 0.38f), new Vector3(side * 0.34f, 0.02f, 0.56f) }, 0.05f, 0.115f, Red, new Color(0.78f, 0.06f, 0.14f, 0.45f), 8, 4, 0.16f);
            for (int s = -1; s <= 1; s += 2) k.Tube(new[] { new Vector3(side * 0.33f, 0.02f + s * 0.05f, 0.54f), new Vector3(side * 0.37f, 0.03f + s * 0.085f, 0.62f), new Vector3(side * 0.41f, 0.03f + s * 0.12f, 0.70f) }, 0.06f, 0.01f, new Color(0.78f, 0.06f, 0.14f, 0.45f), Gold, 8, 2, 0.25f);
            Parts.Solid(t, k.Bake("Tail"), Color.white, Vector3.zero, Vector3.one);
            return t;
        }

        /// <summary>흰 장갑. 손가락이 +y, 손목이 -y. side는 엄지 방향을 정한다.</summary>
        public static Mesh Glove(float side)
        {
            var k = new Kit();
            Color white = new Color(0.98f, 0.98f, 1f, 1.1f);
            k.Hand(Matrix4x4.Scale(new Vector3(-side, 1f, 1f) * 0.105f), white, white, 0f);
            k.Add(MeshFactory.Ring, new Vector3(0f, -0.095f, 0f), new Vector3(0.075f, 0.30f, 0.075f), white);
            k.Add(MeshFactory.Ring, new Vector3(0f, -0.125f, 0f), new Vector3(0.070f, 0.16f, 0.070f), Gold);
            for (int i = -1; i <= 1; i++) k.Tube(new[] { new Vector3(i * 0.032f, 0.035f, 0.072f), new Vector3(i * 0.030f, -0.03f, 0.076f) }, 0.007f, 0.007f, new Color(0.55f, 0.60f, 0.75f), new Color(0.55f, 0.60f, 0.75f), 5, 1);
            return k.Bake("Glove");
        }

        /// <summary>목이 접힌 장화. 앞쪽은 +z.</summary>
        static Mesh Boot()
        {
            var k = new Kit();
            Color sole = new Color(1f, 0.97f, 0.90f, 0.8f), cap = Kit.Shine(Color.Lerp(Shoe, Color.white, 0.12f), 2f);
            k.Tube(new[] { new Vector3(0f, 0.13f, -0.04f), new Vector3(0f, 0.02f, -0.03f) }, 0.105f, 0.12f, Shoe, Shoe, 12, 2);
            k.Ball(new Vector3(0f, -0.045f, 0.05f), new Vector3(0.145f, 0.095f, 0.20f), Shoe, Kit.Still, 0f, 12);
            k.Ball(new Vector3(0f, -0.050f, 0.13f), new Vector3(0.140f, 0.088f, 0.135f), cap, Kit.Still, 0f, 11);
            k.Ball(new Vector3(0f, -0.110f, 0.055f), new Vector3(0.160f, 0.032f, 0.225f), sole, Kit.Still, 0f, 10);
            k.Add(MeshFactory.Ring, new Vector3(0f, 0.125f, -0.04f), new Vector3(0.115f, 0.42f, 0.115f), Red);
            k.Ball(new Vector3(0f, 0.045f, 0.095f), new Vector3(0.034f, 0.034f, 0.018f), Gold, Kit.Still, 0f, 7);
            return k.Bake("Boot");
        }

        /// <summary>어깨와 손, 몸과 장화를 잇는 고무 팔다리. 길이 1, +z로 뻗는다.</summary>
        static Mesh LimbMesh(float r)
        {
            var k = new Kit();
            var blue = new Color(0.06f, 0.40f, 1f, 2f);
            k.Tube(new[] { Vector3.zero, Vector3.forward * 0.5f, Vector3.forward }, r, r * 0.8f, blue, blue, 10, 2);
            return k.Bake("Limb");
        }

        Transform Part(string name, Mesh mesh)
        {
            var t = Parts.Pivot(name, transform, Vector3.zero);
            Parts.Solid(t, mesh, Color.white, Vector3.zero, Vector3.one);
            return t;
        }

        void Stretch(Transform limb, Vector3 from, Vector3 to)
        {
            limb.localPosition = from;
            limb.localRotation = Quaternion.LookRotation(to - from);
            limb.localScale = new Vector3(1f, 1f, (to - from).magnitude);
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
            held.localPosition = handR.localPosition + new Vector3(0f, 0.36f, -0.03f);
            held.localScale = Vector3.one * Mathf.Clamp01((throwAge - 0.16f) / 0.12f);

            // 발은 움직이는 방향으로 내딛는다
            Vector3 dir = moving ? local.normalized : Vector3.zero;
            float stride = Mathf.Sin(walk) * 0.26f, tuck = grounded ? 0f : 0.10f, foot = -Radius - 0.03f;
            footL.localPosition = new Vector3(-0.24f, foot + (moving ? Mathf.Max(0f, Mathf.Cos(walk)) * 0.13f : 0f) + tuck, 0.05f) + dir * stride;
            footR.localPosition = new Vector3(0.24f, foot + (moving ? Mathf.Max(0f, -Mathf.Cos(walk)) * 0.13f : 0f) - tuck * 0.5f, 0.05f) - dir * stride;
            float wave = Time.time * 7f, blow = Mathf.Clamp01(velocity.magnitude / 6f);
            tailA.localRotation = Quaternion.Euler(Mathf.Lerp(34f, -6f, blow) + Mathf.Sin(wave) * 13f, 12f, 0f);
            tailB.localRotation = Quaternion.Euler(Mathf.Lerp(48f, 10f, blow) + Mathf.Sin(wave + 1.3f) * 13f, -10f, 0f);

            // 장갑은 팔이 뻗은 쪽을 따라가고, 오른손은 물풍선을 받친다
            Vector3 lift = body.localPosition;
            Vector3 shoulderL = lift + new Vector3(-0.52f, 0.02f, 0.10f), shoulderR = lift + new Vector3(0.52f, 0.06f, 0.06f);
            handL.localRotation = Quaternion.FromToRotation(Vector3.up, (handL.localPosition - shoulderL).normalized + Vector3.down * 0.3f + Vector3.forward * 0.4f);
            handR.localRotation = Quaternion.Slerp(Quaternion.Euler(70f, 0f, 0f), Quaternion.identity, reload);
            Stretch(limbs[0], shoulderL, handL.localPosition - handL.localRotation * Vector3.up * 0.11f);
            Stretch(limbs[1], shoulderR, handR.localPosition - handR.localRotation * Vector3.up * 0.11f);
            Stretch(limbs[2], lift + new Vector3(-0.22f, -0.44f, 0f), footL.localPosition + new Vector3(0f, 0.12f, -0.03f));
            Stretch(limbs[3], lift + new Vector3(0.22f, -0.44f, 0f), footR.localPosition + new Vector3(0f, 0.12f, -0.03f));
            cape.Step(Mathf.Clamp01(velocity.magnitude / 6f), -vy * 0.06f, dt);

            blink -= dt;
            if (blink < 0f) blink = Random.Range(1.8f, 4.5f);
            float shut = Mathf.Clamp01(1f - Mathf.Abs(blink - 0.09f) / 0.09f);
            for (int i = 0; i < 2; i++) lids[i].localRotation = Quaternion.Euler(0f, 0f, (i == 0 ? -7f : 7f) * (1f - shut)) * Quaternion.Euler(Mathf.Lerp(36f, -62f, shut), 0f, 0f);
        }
    }
}
