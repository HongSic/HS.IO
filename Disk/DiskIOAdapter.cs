using System;
using System.Collections.Generic;
using System.IO;

namespace HS.IO.Disk
{
    public class DiskIOAdapter : IOAdapter
    {
        public override char SeparatorChar => Path.DirectorySeparatorChar;
        public override bool CanRead => true;
        public override bool CanWrite => true;
        public override bool CanAppend => true;
        public override bool CanChangeTimestamp => true;

        public DiskIOAdapter() { }

        public override IOItemKind GetKind(string Path)
        {
            if (Directory.Exists(Path)) return IOItemKind.Directory;
            else if (File.Exists(Path)) return IOItemKind.File;
            else return IOItemKind.None;
        }
        public override long GetSize(string Path) => File.Exists(Path) ? new FileInfo(Path).Length : -1;

        public override bool ExistDirectory(string Path) => Directory.Exists(Path);
        public override void CreateDirectory(string Path) => Directory.CreateDirectory(Path);
        public override void DeleteDirectory(string Path) => Directory.Delete(Path);

        public override void Create(string Path) { using (File.Create(Path)) { } }
        public override void Append(string Path, Stream Data)
        {
            using (var stream = new FileStream(Path, FileMode.Append, FileAccess.Write, FileShare.Read))
                Data.CopyTo(stream);
        }

        public override void Delete(string Path)
        {
            var kind = GetKind(Path);
            if (kind == IOItemKind.Directory) Directory.Delete(Path, true);
            else File.Delete(Path);
        }
        public override bool Exist(string Path) => File.Exists(Path) || Directory.Exists(Path);

        /// <summary>없는 경로면 null.</summary>
        public override IOItemInfo GetInfo(string Path) => Exist(Path) ? new DiskIOItemInfo(Path) : null;

        public override Stream Open(string Path) => new FileStream(Path, FileMode.Open, FileAccess.ReadWrite, FileShare.Read);
        public override Stream OpenRead(string Path) => new FileStream(Path, FileMode.Open, FileAccess.Read, FileShare.Read);
        public override Stream OpenWrite(string Path) => new FileStream(Path, FileMode.Create, FileAccess.Write, FileShare.Read);

        public override void Copy(string OriginalPath, string DestinationPath) => File.Copy(OriginalPath, DestinationPath, true);

        public override void Move(string OriginalPath, string DestinationPath)
        {
            if (File.Exists(OriginalPath)) File.Move(OriginalPath, DestinationPath);
            else if (Directory.Exists(OriginalPath)) Directory.Move(OriginalPath, DestinationPath);
            else throw new FileNotFoundException("Path not found.", OriginalPath);
        }

        public override void SetTimestamp(string Path, DateTime Timestamp, IOItemKind Kind = IOItemKind.None)
        {
            if (Kind == IOItemKind.None)
            {
                var kind = GetKind(Path);
                if (kind == IOItemKind.File) File.SetLastWriteTime(Path, Timestamp);
                else if (kind == IOItemKind.Directory) Directory.SetLastWriteTime(Path, Timestamp);
            }
            else if (Kind == IOItemKind.Directory) Directory.SetLastWriteTime(Path, Timestamp);
            else File.SetLastWriteTime(Path, Timestamp);
        }

        public override List<string> GetItems(string Path, ItemType Type, string Extension = null)
        {
            string pattern = ToPattern(Extension);
            if (Type == ItemType.File) return new List<string>(Directory.GetFiles(Path, pattern));
            else if (Type == ItemType.Directory) return new List<string>(Directory.GetDirectories(Path, pattern));
            else
            {
                var dirs = Directory.GetDirectories(Path, pattern);
                var files = Directory.GetFiles(Path, pattern);
                var all = new List<string>(files.Length + dirs.Length);
                all.AddRange(dirs);
                all.AddRange(files);
                return all;
            }
        }

        /// <summary>확장자 (".foo" / "foo") 또는 와일드카드 ("*.foo") → 검색 패턴. null / 빈 값이면 모두.</summary>
        static string ToPattern(string Extension)
        {
            if (string.IsNullOrEmpty(Extension)) return "*";
            if (Extension.IndexOf('*') >= 0 || Extension.IndexOf('?') >= 0) return Extension;
            return Extension[0] == '.' ? "*" + Extension : "*." + Extension;
        }

        public override void Dispose() { }
    }
}
