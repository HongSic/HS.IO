using HS.IO.Disk;
using System;
using System.Collections.Generic;

namespace HS.IO
{
    /// <summary>
    /// 주소 하나로 저장소 (<see cref="IOAdapter"/>) 를 여는 공급자 — HS.Database 의 DBProvider 와 같은 자리.
    /// <code>
    /// IOAdapter io = IOProvider.Create("s3://minio.example.com:9000/버킷", new IOAuth("액세스 키", "비밀 키"));
    /// IOAdapter io = IOProvider.Create("s3://키:비밀@minio.example.com:9000/버킷");   // 인증을 주소에
    /// IOAdapter io = IOProvider.Create(@"D:\data");                                  // 이 PC
    /// </code>
    /// 종류 ("s3" ...) 마다 공급자가 하나 있다. 알려진 종류는 그 어셈블리 (HS.IO.S3 ...) 가 앱에 있으면 처음 쓸 때 저절로 찾고,
    /// 그 밖의 것은 <see cref="Register"/> 로 넣는다.
    /// </summary>
    public abstract class IOProvider
    {
        /// <summary>이 공급자가 맡는 종류 (소문자) — "s3", "s3+http" ...</summary>
        public abstract string[] Schemes { get; }
        /// <summary>저장소 열기. Auth 가 null 이면 주소에 든 것 (<see cref="IOAddress.Auth"/>) 을 쓴다.</summary>
        public abstract IOAdapter CreateAdapter(IOAddress Address, IOAuth Auth);

        static readonly object Gate = new object();
        static readonly Dictionary<string, IOProvider> Providers = new Dictionary<string, IOProvider>(StringComparer.OrdinalIgnoreCase);
        /// <summary>종류 → 공급자 형식 (어셈블리가 있으면 처음 쓸 때 만든다).</summary>
        static readonly Dictionary<string, string> Known = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "s3", "HS.IO.S3.S3IOProvider, HS.IO.S3" },
            { "s3+http", "HS.IO.S3.S3IOProvider, HS.IO.S3" },
            { "s3+https", "HS.IO.S3.S3IOProvider, HS.IO.S3" },
        };

        static IOProvider() { Register(new DiskIOProvider()); }

        /// <summary>공급자를 넣는다 (같은 종류가 이미 있으면 바꾼다).</summary>
        public static void Register(IOProvider Provider)
        {
            if (Provider == null) throw new ArgumentNullException(nameof(Provider));
            lock (Gate)
                foreach (string scheme in Provider.Schemes) Providers[scheme] = Provider;
        }

        /// <summary>그 종류의 공급자 (없으면 null).</summary>
        public static IOProvider Find(string Scheme)
        {
            if (string.IsNullOrEmpty(Scheme)) return null;
            lock (Gate)
            {
                IOProvider provider;
                if (Providers.TryGetValue(Scheme, out provider)) return provider;
                string name;
                if (!Known.TryGetValue(Scheme, out name)) return null;
                Type type = Type.GetType(name, false);
                if (type == null) return null;
                provider = (IOProvider)Activator.CreateInstance(type);
                foreach (string scheme in provider.Schemes) Providers[scheme] = provider;
                return provider;
            }
        }

        /// <summary>주소로 저장소를 연다. 쓴 뒤에는 Dispose.</summary>
        /// <param name="Address">"종류://서버[:포트]/경로[?이름=값]" 또는 이 PC 의 경로.</param>
        /// <param name="Auth">인증 데이터 (주소에 넣었거나 필요 없으면 null). 주면 주소에 든 것보다 먼저다.</param>
        /// <exception cref="NotSupportedException">그 종류의 공급자가 없음 (어셈블리를 참조하지 않았거나 Register 하지 않음).</exception>
        public static IOAdapter Create(string Address, IOAuth Auth = null)
        {
            var address = IOAddress.Parse(Address);
            var provider = Find(address.Scheme);
            if (provider == null) throw new NotSupportedException("이 종류의 저장소 공급자가 없습니다: " + address.Scheme);
            return provider.CreateAdapter(address, Auth ?? address.Auth);
        }
    }
}
