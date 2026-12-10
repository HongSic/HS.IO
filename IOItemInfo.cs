using System;

namespace HS.IO
{
    public abstract class IOItemInfo
    {
        private IOItemInfo() { }
        public IOItemInfo(string Path) { this.Path = Path; }

        public virtual string Path { get; }
        /// <summary>이름 (경로의 마지막 부분, 끝의 구분 문자는 뺌).</summary>
        public virtual string Name
        {
            get
            {
                if (string.IsNullOrEmpty(Path)) return Path;
                return System.IO.Path.GetFileName(Path.TrimEnd('/', '\\'));
            }
        }
        /// <summary>형식. 기본은 확장자 (점 없이, 없으면 빈 글자) — 저장소에 따라 다른 값 (S3: Content-Type) 일 수 있음.</summary>
        public virtual string Type
        {
            get
            {
                string ext = System.IO.Path.GetExtension(Name ?? "");
                return string.IsNullOrEmpty(ext) ? "" : ext.Substring(1);
            }
        }

        public abstract IOItemKind Kind { get; }
        /// <summary>크기 (바이트). 폴더 / 모르면 -1.</summary>
        public abstract long Length { get; }
        public abstract DateTime? ModifyTime { get; }
        public abstract DateTime? CreateTime { get; }
    }
}
