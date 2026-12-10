using System;
using System.IO;

namespace HS.IO.Disk
{
    public class DiskIOItemInfo : IOItemInfo
    {
        /// <summary>없는 경로면 Kind 는 <see cref="IOItemKind.None"/>, Length 는 -1.</summary>
        public DiskIOItemInfo(string Path): base(Path)
        {
            if (Directory.Exists(Path))
            {
                DirectoryInfo info = new DirectoryInfo(Path);
                _Kind = IOItemKind.Directory;
                _ModifyTime = info.LastWriteTime;
                _CreateTime = info.CreationTime;
            }
            else if (File.Exists(Path))
            {
                FileInfo info = new FileInfo(Path);
                _Kind = IOItemKind.File;
                _Length = info.Length;
                _ModifyTime = info.LastWriteTime;
                _CreateTime = info.CreationTime;
            }
        }

        readonly IOItemKind _Kind = IOItemKind.None;
        readonly long _Length = -1;
        readonly DateTime? _ModifyTime;
        readonly DateTime? _CreateTime;
        public override IOItemKind Kind => _Kind;

        public override long Length => _Length;

        public override DateTime? ModifyTime => _ModifyTime;
        public override DateTime? CreateTime => _CreateTime;
    }
}
