using UnityEngine;

namespace BalloonHero
{
    /// <summary>
    /// Time.timeScale을 만지는 유일한 곳. 여러 연출이 서로 덮어쓰면
    /// 게임이 멈춘 채 돌아오지 않는 버그가 생기기 쉬워서 한곳에 모았다.
    /// </summary>
    public sealed class TimeDirector : MonoBehaviour
    {
        float hitStopLeft, cinematicLeft, current = 1f;

        public bool Paused { get; set; }

        /// <summary>타격감을 위해 아주 짧게 멈춘다.</summary>
        public void HitStop(float seconds) => hitStopLeft = Mathf.Max(hitStopLeft, seconds);

        /// <summary>승패가 갈린 순간을 느리게 보여준다.</summary>
        public void Cinematic(float seconds) => cinematicLeft = seconds;

        public void ResetAll()
        {
            hitStopLeft = cinematicLeft = 0f;
            Paused = false;
            current = Time.timeScale = 1f;
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (Paused) { Time.timeScale = 0f; return; }
            hitStopLeft -= dt;
            cinematicLeft -= dt;
            float target = cinematicLeft > 0f ? 0.22f : 1f;
            current = Mathf.MoveTowards(current, target, dt * 5f);
            Time.timeScale = hitStopLeft > 0f ? 0.05f : current;
        }

        void OnDestroy() => Time.timeScale = 1f;
    }
}
