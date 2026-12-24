using System.Text;

namespace BalloonHero
{
    /// <summary>주인공 이름을 다듬고 부르는 법, 그리고 마지막 대장이 이름을 부르며 하는 말.</summary>
    public static class BossTalk
    {
        public const int MaxName = 8;
        public const string DefaultName = "물방울이";

        // {0}에는 "민규야"처럼 부르는 말이 들어간다. 앞은 나타날 때, 뒤는 쓰러질 때
        static readonly string[][] Lines =
        {
            new[] { "{0}! 너같이 약한 녀석은 나를 쓰러뜨릴 수 없다!", "으윽… {0}, 제법이구나…!" },
            new[] { "{0}! 네 물풍선쯤은 내 여덟 다리로 다 막아 주마!", "내 보물이… {0}, 두고 보자!" },
            new[] { "삐빅! {0}, 네가 이길 확률은 0퍼센트다!", "삐비빅… 계산… 오류… {0}, 강하다…" },
            new[] { "{0}! 내 숲에 들어온 이상 살아서 못 나간다!", "내 포자가… {0}, 네가 이겼다…" },
            new[] { "{0}! 꽁꽁 얼려서 내 성에 세워 두마!", "녹는다, 녹아…! {0}, 너 뜨겁구나!" },
            new[] { "감히 내 잠을 깨우다니! {0}, 모래 속에 묻어 주마!", "천 년 만에… 지다니… {0}…" },
            new[] { "크르르… {0}, 이 늪이 너를 삼킬 것이다!", "꼬르륵… {0}… 무서운 녀석…" },
            new[] { "{0}! 물 따위로 내 불꽃을 끌 수 있을 것 같으냐!", "내 불꽃이 꺼지다니…! {0}, 대단하다!" },
            new[] { "작은 별의 {0}! 우주 끝까지 날려 보내 주마!", "별이 진다… {0}, 네가 새로운 별이다…" },
            new[] { "드디어 왔구나, {0}! 여기가 너의 마지막이다!", "말도 안 돼… 내가 {0}한테 지다니!" }
        };

        public static string Hello(int chapter, string name) => string.Format(Lines[chapter - 1][0], Call(name));
        public static string Goodbye(int chapter, string name) => chapter == 10 ? Lines[9][1].Replace("{0}", name) : string.Format(Lines[chapter - 1][1], Call(name));

        /// <summary>받침이 있으면 "아", 없으면 "야"를 붙인다. 한글이 아니면 이름만 부른다.</summary>
        public static string Call(string name)
        {
            if (string.IsNullOrEmpty(name)) return "";
            char c = name[name.Length - 1];
            if (c < '가' || c > '힣') return name;
            return name + ((c - '가') % 28 > 0 ? "아" : "야");
        }

        /// <summary>글꼴에 없거나 화면을 망가뜨릴 글자를 빼고 길이를 맞춘다. 남는 것이 없으면 기본 이름.</summary>
        public static string Clean(string raw, System.Func<char, bool> known)
        {
            var b = new StringBuilder();
            foreach (char c in (raw ?? "").Normalize(NormalizationForm.FormC).Trim())
            {
                if (b.Length == MaxName) break;
                if (c == ' ' ? b.Length > 0 : !char.IsControl(c) && c != '<' && c != '>' && c != '{' && c != '}' && known(c)) b.Append(c);
            }
            string s = b.ToString().Trim();
            return s.Length > 0 ? s : DefaultName;
        }
    }
}
