using System;

namespace HS.IO.Disk
{
    /// <summary>
    /// 이 PC 의 디스크 — "file:///D:/data" 또는 "://" 없는 경로. <see cref="DiskIOAdapter"/> 는 경로를 통째로 받으므로 주소의 경로는 쓰지 않는다.
    /// </summary>
    public class DiskIOProvider : IOProvider
    {
        public override string[] Schemes => new[] { "file" };
        public override IOAdapter CreateAdapter(IOAddress Address, IOAuth Auth)
        {
            if (!string.IsNullOrEmpty(Address.Host) && !string.Equals(Address.Host, "localhost", StringComparison.OrdinalIgnoreCase))
                throw new NotSupportedException("다른 PC 의 파일은 열 수 없습니다: " + Address.Host);
            return new DiskIOAdapter();
        }
    }
}
