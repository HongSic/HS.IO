using System;
using System.Collections.Generic;

namespace HS.IO
{
    /// <summary>
    /// 저장소 주소를 나눈 것: "종류://[아이디[:비밀]@]서버[:포트]/경로[?이름=값&amp;...]".
    /// "://" 가 없으면 이 PC 의 경로 (종류 "file").
    /// </summary>
    public class IOAddress
    {
        /// <summary>종류 (소문자) — "s3", "s3+http", "file" ...</summary>
        public string Scheme { get; private set; }
        /// <summary>서버 (없으면 "").</summary>
        public string Host { get; private set; }
        /// <summary>포트 (안 적었으면 -1).</summary>
        public int Port { get; private set; }
        /// <summary>경로 (% 를 푼 것, 앞의 "/" 포함. 없으면 "").</summary>
        public string Path { get; private set; }
        /// <summary>주소에 든 아이디 (% 를 푼 것). 없으면 null.</summary>
        public string ID { get; private set; }
        /// <summary>주소에 든 비밀 값 (% 를 푼 것). 없으면 null.</summary>
        public string Secret { get; private set; }
        /// <summary>"?" 뒤의 이름 → 값 (이름은 대소문자 구분 안 함).</summary>
        public Dictionary<string, string> Query { get; private set; }
        /// <summary>받은 주소 그대로 (아이디 / 비밀 값이 들어 있을 수 있음).</summary>
        public string Original { get; private set; }

        IOAddress() { Query = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase); Port = -1; Host = ""; Path = ""; }

        /// <summary>경로를 "/" 로 나눈 것 (빈 조각은 뺌).</summary>
        public string[] Segments => Path.Split(new[] { '/' }, StringSplitOptions.RemoveEmptyEntries);

        /// <summary>Query 의 값 (없으면 Default).</summary>
        public string Get(string Name, string Default = null) { string v; return Query.TryGetValue(Name, out v) ? v : Default; }
        /// <summary>Query 의 참 / 거짓 값 ("true" / "1" / "yes" / "on" 이면 참). 없으면 null.</summary>
        public bool? GetBool(string Name)
        {
            string v = Get(Name);
            if (string.IsNullOrEmpty(v)) return null;
            v = v.Trim().ToLowerInvariant();
            return v == "true" || v == "1" || v == "yes" || v == "on";
        }

        /// <summary>주소에 든 인증 데이터 (없으면 null).</summary>
        public IOAuth Auth => ID == null && Secret == null ? null : new IOAuth(ID, Secret);

        public static IOAddress Parse(string Address)
        {
            if (Address == null) throw new ArgumentNullException(nameof(Address));
            var a = new IOAddress { Original = Address };

            int mark = Address.IndexOf("://", StringComparison.Ordinal);
            if (mark <= 1) // "://" 가 없거나 "C://" 같은 드라이브 글자
            {
                a.Scheme = "file";
                a.Path = Address;
                return a;
            }
            a.Scheme = Address.Substring(0, mark).ToLowerInvariant();
            string rest = Address.Substring(mark + 3);

            int q = rest.IndexOf('?');
            if (q >= 0)
            {
                foreach (string pair in rest.Substring(q + 1).Split('&'))
                {
                    if (pair.Length == 0) continue;
                    int eq = pair.IndexOf('=');
                    string name = Uri.UnescapeDataString(eq < 0 ? pair : pair.Substring(0, eq));
                    a.Query[name] = eq < 0 ? "" : Uri.UnescapeDataString(pair.Substring(eq + 1).Replace('+', ' '));
                }
                rest = rest.Substring(0, q);
            }

            int slash = rest.IndexOf('/');
            string authority = slash < 0 ? rest : rest.Substring(0, slash);
            if (slash >= 0) a.Path = Uri.UnescapeDataString(rest.Substring(slash));

            int at = authority.LastIndexOf('@'); // 비밀 값에 "@" 가 그대로 있어도 마지막 것이 구분
            if (at >= 0)
            {
                string user = authority.Substring(0, at);
                int colon = user.IndexOf(':');
                a.ID = Uri.UnescapeDataString(colon < 0 ? user : user.Substring(0, colon));
                if (colon >= 0) a.Secret = Uri.UnescapeDataString(user.Substring(colon + 1));
                authority = authority.Substring(at + 1);
            }

            // 서버[:포트] — IPv6 는 "[::1]:9000"
            int end = authority.StartsWith("[", StringComparison.Ordinal) ? authority.IndexOf(']') : -1;
            int port = authority.LastIndexOf(':');
            if (port > end)
            {
                int n;
                if (!int.TryParse(authority.Substring(port + 1), out n) || n <= 0 || n > 65535) throw new FormatException("포트가 잘못되었습니다: " + authority.Substring(port + 1));
                a.Port = n;
                authority = authority.Substring(0, port);
            }
            a.Host = authority;
            return a;
        }

        /// <summary>아이디 / 비밀 값을 뺀 주소.</summary>
        public override string ToString()
        {
            if (Scheme == "file" && Host.Length == 0) return Path;
            return Scheme + "://" + Host + (Port > 0 ? ":" + Port : "") + Path;
        }
    }
}
