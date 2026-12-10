using HS.Utils.Text;
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
#if !NET20
using System.Threading.Tasks;
#endif

namespace HS.IO
{
    /// <summary>
    /// 저장소 (디스크, S3 ...) 하나를 경로 문자열로 다루는 공통 API.
    /// <para>약속:</para>
    /// <para>- 없는 경로의 <see cref="GetInfo"/> 는 null (예외 아님).</para>
    /// <para>- <see cref="GetItems"/> / <see cref="GetItemInfos"/> 는 바로 아래 항목만 (하위 폴더 안은 아님).</para>
    /// <para>- <see cref="OpenWrite"/> 는 새로 만들거나 덮어쓴다. 받은 스트림을 닫아야 쓰기가 끝난다.</para>
    /// <para>- 돌려준 스트림은 받은 쪽이 닫는다.</para>
    /// </summary>
    public abstract class IOAdapter : IDisposable
    {
        /// <summary>경로 구분 문자.</summary>
        public abstract char SeparatorChar { get; }
        /// <summary>읽기 가능 여부.</summary>
        public abstract bool CanRead { get; }
        /// <summary>쓰기 가능 여부.</summary>
        public abstract bool CanWrite { get; }
        /// <summary>추가 쓰기(append) 가능 여부.</summary>
        public abstract bool CanAppend { get; }
        /// <summary>타임스탬프 변경 가능 여부.</summary>
        public abstract bool CanChangeTimestamp { get; }
        /// <summary>오타가 있던 옛 이름.</summary>
        [Obsolete("CanChangeTimestamp 를 쓰세요.")]
        public bool CanChangeTimsstamp => CanChangeTimestamp;
        /// <summary><see cref="Open"/> 이 읽기와 쓰기를 한 스트림에서 할 수 있는지 (S3 처럼 안 되는 저장소는 false, 그때 Open 은 읽기 전용).</summary>
        public virtual bool CanOpenReadWrite => CanRead && CanWrite;

        /// <summary>경로의 항목 종류를 반환합니다. 없으면 <see cref="IOItemKind.None"/>.</summary>
        public virtual IOItemKind GetKind(string Path) { var info = GetInfo(Path); return info == null ? IOItemKind.None : info.Kind; }
        /// <summary>크기 (바이트). 없으면 -1.</summary>
        public virtual long GetSize(string Path) { var info = GetInfo(Path); return info == null ? -1 : info.Length; }
        public virtual DateTime? GetModifyTime(string Path) => GetInfo(Path)?.ModifyTime;
        public virtual DateTime? GetCreateTime(string Path) => GetInfo(Path)?.CreateTime;

        /// <summary>경로를 병합하여 IOPath를 생성합니다.</summary>
        public virtual IOPath MergePath(string OriginalPath, string DestinationPath = null, IOPathKind Kind = IOPathKind.Absolute) => new IOPath(StringUtils.PathMaker(OriginalPath, DestinationPath, SeparatorChar), Kind);

        /// <summary>
        /// 목록을 조회합니다 (바로 아래 항목만).
        /// </summary>
        /// <param name="Path">조회 대상 경로.</param>
        /// <param name="Type">조회할 항목 타입.</param>
        /// <param name="Extension">필터링할 확장자 (예: .foo). null 이면 모두.</param>
        /// <returns>경로 목록.</returns>
        public abstract List<string> GetItems(string Path, ItemType Type, string Extension = null);
        /// <summary>
        /// 목록을 비동기로 조회합니다.
        /// </summary>
        /// <param name="cancellationToken">작업 취소 토큰.</param>
#if !NET20
        public virtual Task<List<string>> GetItemsAsync(string Path, ItemType Type, CancellationToken cancellationToken, string Extension = null) => Task.Run(() => GetItems(Path, Type, Extension), cancellationToken);
        public virtual Task<List<string>> GetItemsAsync(string Path, ItemType Type, string Extension = null) => GetItemsAsync(Path, Type, CancellationToken.None, Extension);
#endif

        /// <summary>
        /// 목록을 정보 (종류 / 크기 / 시각) 와 함께 조회합니다 (바로 아래 항목만).
        /// 기본 구현은 <see cref="GetItems"/> 뒤 항목마다 <see cref="GetInfo"/> — 목록에서 정보를 같이 주는 저장소 (S3 등) 는 재정의한다.
        /// </summary>
        public virtual List<IOItemInfo> GetItemInfos(string Path, ItemType Type, string Extension = null)
        {
            var items = GetItems(Path, Type, Extension);
            var list = new List<IOItemInfo>(items.Count);
            for (int i = 0; i < items.Count; i++)
            {
                var info = GetInfo(items[i]);
                if (info != null) list.Add(info);
            }
            return list;
        }
#if !NET20
        public virtual Task<List<IOItemInfo>> GetItemInfosAsync(string Path, ItemType Type, CancellationToken cancellationToken, string Extension = null) => Task.Run(() => GetItemInfos(Path, Type, Extension), cancellationToken);
        public Task<List<IOItemInfo>> GetItemInfosAsync(string Path, ItemType Type, string Extension = null) => GetItemInfosAsync(Path, Type, CancellationToken.None, Extension);
#endif

        /// <summary>
        /// 경로 정보를 조회합니다. 없으면 null.
        /// </summary>
        public abstract IOItemInfo GetInfo(string Path);
        /// <summary>
        /// 경로 정보를 비동기로 조회합니다.
        /// </summary>
        /// <param name="cancellationToken">작업 취소 토큰.</param>
#if !NET20
        public virtual Task<IOItemInfo> GetInfoAsync(string Path, CancellationToken cancellationToken) => Task.Run(() => GetInfo(Path), cancellationToken);
        public virtual Task<IOItemInfo> GetInfoAsync(string Path) => GetInfoAsync(Path, CancellationToken.None);
#endif
        #region
        /// <summary>디렉터리 존재 여부를 확인합니다.</summary>
        public abstract bool ExistDirectory(string Path);
        /// <summary>디렉터리 존재 여부를 비동기로 확인합니다.</summary>
#if !NET20
        public virtual Task<bool> ExistDirectoryAsync(string Path, CancellationToken cancellationToken) => Task.Run(() => ExistDirectory(Path), cancellationToken);
        public Task<bool> ExistDirectoryAsync(string Path) => ExistDirectoryAsync(Path, CancellationToken.None);
#endif
        /// <summary>디렉터리를 생성합니다.</summary>
        public abstract void CreateDirectory(string Path);
        /// <summary>디렉터리를 비동기로 생성합니다.</summary>
#if !NET20
        public virtual Task CreateDirectoryAsync(string Path, CancellationToken cancellationToken) => Task.Run(() => CreateDirectory(Path), cancellationToken);
        public Task CreateDirectoryAsync(string Path) => CreateDirectoryAsync(Path, CancellationToken.None);
#endif
        /// <summary>디렉터리를 삭제합니다.</summary>
        public abstract void DeleteDirectory(string Path);
        /// <summary>디렉터리를 비동기로 삭제합니다.</summary>
#if !NET20
        public virtual Task DeleteDirectoryAsync(string Path, CancellationToken cancellationToken) => Task.Run(() => DeleteDirectory(Path), cancellationToken);
        public Task DeleteDirectoryAsync(string Path) => DeleteDirectoryAsync(Path, CancellationToken.None);
#endif
        /// <summary>빈 파일을 생성합니다 (이미 있으면 비움).</summary>
        public abstract void Create(string Path);
        /// <summary>파일을 비동기로 생성합니다.</summary>
#if !NET20
        public virtual Task CreateAsync(string Path, CancellationToken cancellationToken) => Task.Run(() => Create(Path), cancellationToken);
        public Task CreateAsync(string Path) => CreateAsync(Path, CancellationToken.None);
#endif
        #endregion
        /// <summary>
        /// 경로의 항목을 삭제합니다.
        /// </summary>
        /// <param name="Path"></param>
        public abstract void Delete(string Path);
        /// <summary>
        /// 경로의 항목을 비동기로 삭제합니다.
        /// </summary>
        /// <param name="Path"></param>
        /// <param name="cancellationToken"></param>
        /// <returns></returns>
#if !NET20
        public virtual Task DeleteAsync(string Path, CancellationToken cancellationToken) => Task.Run(() => Delete(Path), cancellationToken);
        public Task DeleteAsync(string Path) => DeleteAsync(Path, CancellationToken.None);
#endif
        /// <summary>파일 또는 디렉터리 존재 여부를 확인합니다.</summary>
        public abstract bool Exist(string Path);
        /// <summary>파일 또는 디렉터리 존재 여부를 비동기로 확인합니다.</summary>
#if !NET20
        public virtual Task<bool> ExistAsync(string Path, CancellationToken cancellationToken) => Task.Run(() => Exist(Path), cancellationToken);
        public Task<bool> ExistAsync(string Path) => ExistAsync(Path, CancellationToken.None);
#endif

        #region Append
        /// <summary>지정 경로 끝에 데이터를 추가합니다. <see cref="CanAppend"/> 가 false 면 NotSupportedException.</summary>
        public abstract void Append(string Path, Stream Data);
        /// <summary>데이터를 비동기로 추가합니다.</summary>
#if !NET20
        public virtual Task AppendAsync(string Path, Stream Data, CancellationToken cancellationToken) => Task.Run(() => Append(Path, Data), cancellationToken);
        public Task AppendAsync(string Path, Stream Data) => AppendAsync(Path, Data, CancellationToken.None);
#endif
        #endregion

        #region Open
        /// <summary>스트림으로 있는 파일을 엽니다. (읽기/쓰기 — <see cref="CanOpenReadWrite"/> 가 false 면 읽기 전용)</summary>
        public abstract Stream Open(string Path);
        /// <summary>스트림으로 있는 파일을 엽니다. (읽기 전용)</summary>
        public abstract Stream OpenRead(string Path);
        /// <summary>파일을 새로 만들거나 덮어써서 엽니다. (쓰기 전용) 스트림을 닫아야 쓰기가 끝납니다.</summary>
        public abstract Stream OpenWrite(string Path);

        /// <summary>파일을 비동기로 엽니다. (읽기/쓰기)</summary>
#if !NET20
        public virtual Task<Stream> OpenAsync(string Path, CancellationToken cancellationToken) => Task.Run(() => Open(Path), cancellationToken);
        public virtual Task<Stream> OpenAsync(string Path) => OpenAsync(Path, CancellationToken.None);
#endif

        /// <summary>파일을 비동기로 엽니다. (읽기 전용)</summary>
#if !NET20
        public virtual Task<Stream> OpenReadAsync(string Path, CancellationToken cancellationToken) => Task.Run(() => OpenRead(Path), cancellationToken);
        public virtual Task<Stream> OpenReadAsync(string Path) => OpenReadAsync(Path, CancellationToken.None);
#endif

        /// <summary>파일을 비동기로 엽니다. (쓰기 전용)</summary>
#if !NET20
        public virtual Task<Stream> OpenWriteAsync(string Path, CancellationToken cancellationToken) => Task.Run(() => OpenWrite(Path), cancellationToken);
        public virtual Task<Stream> OpenWriteAsync(string Path) => OpenWriteAsync(Path, CancellationToken.None);
#endif
        #endregion

        /// <summary>스트림 내용을 지정된 경로에 기록합니다 (새로 만들거나 덮어씀). Data 는 닫지 않습니다.</summary>
        public virtual void Write(string Path, Stream Data)
        {
            using (var stream = OpenWrite(Path)) Data.CopyTo(stream);
        }
        /// <summary>스트림을 비동기로 기록합니다.</summary>
#if !NET20
        public virtual async Task WriteAsync(string Path, Stream Data, CancellationToken cancellationToken)
        {
            using (var stream = await OpenWriteAsync(Path, cancellationToken).ConfigureAwait(false))
                await Data.CopyToAsync(stream, 81920, cancellationToken).ConfigureAwait(false);
        }
        public Task WriteAsync(string Path, Stream Data) => WriteAsync(Path, Data, CancellationToken.None);
#endif
        /// <summary>파일을 이동합니다.</summary>
        public virtual void Move(string OriginalPath, string DestinationPath) { Copy(OriginalPath, DestinationPath); Delete(OriginalPath); }
        /// <summary>파일을 비동기로 이동합니다.</summary>
#if !NET20
        public virtual async Task MoveAsync(string OriginalPath, string DestinationPath, CancellationToken cancellationToken)
        {
            await CopyAsync(OriginalPath, DestinationPath, cancellationToken).ConfigureAwait(false);
            await DeleteAsync(OriginalPath, cancellationToken).ConfigureAwait(false);
        }
        public Task MoveAsync(string OriginalPath, string DestinationPath) => MoveAsync(OriginalPath, DestinationPath, CancellationToken.None);
#endif
        /// <summary>파일을 복사합니다.</summary>
        public virtual void Copy(string OriginalPath, string DestinationPath) => Copy(this, OriginalPath, this, DestinationPath);
        /// <summary>파일을 비동기로 복사합니다.</summary>
#if !NET20
        public virtual Task CopyAsync(string OriginalPath, string DestinationPath, CancellationToken cancellationToken) => CopyAsync(this, OriginalPath, this, DestinationPath, cancellationToken);
        public Task CopyAsync(string OriginalPath, string DestinationPath) => CopyAsync(OriginalPath, DestinationPath, CancellationToken.None);
#endif

        /// <summary>파일 또는 디렉터리 타임스탬프를 설정합니다. <see cref="CanChangeTimestamp"/> 가 false 면 NotSupportedException.</summary>
        public abstract void SetTimestamp(string Path, DateTime Timestamp, IOItemKind Kind = IOItemKind.None);
        /// <summary>타임스탬프를 비동기로 설정합니다.</summary>
#if !NET20
        public virtual Task SetTimestampAsync(string Path, DateTime Timestamp, CancellationToken cancellationToken, IOItemKind Kind = IOItemKind.None) => Task.Run(() => SetTimestamp(Path, Timestamp, Kind), cancellationToken);
        public Task SetTimestampAsync(string Path, DateTime Timestamp, IOItemKind Kind = IOItemKind.None) => SetTimestampAsync(Path, Timestamp, CancellationToken.None, Kind);
#endif

        /// <summary>자원을 해제합니다.</summary>
        public abstract void Dispose();

        /// <summary>경로 조회/필터링에 사용되는 항목 종류.</summary>
        [Flags]
        public enum ItemType
        {
            All = File | Directory,
            File = 2,
            Directory = 4,
        }

        #region Static Class
        /// <summary>동기 복사 유틸리티 (서로 다른 저장소 사이도 됨). 실패하면 만들다 만 대상은 지운다.</summary>
        public static void Copy(IOAdapter Original, string OriginalPath, IOAdapter Destination, string DestinationPath)
        {
            using (var orig = Original.OpenRead(OriginalPath))
            {
                try { Destination.Write(DestinationPath, orig); }
                catch
                {
                    try { Destination.Delete(DestinationPath); } catch { }
                    throw;
                }
            }
        }
        /// <summary>비동기 복사 유틸리티.</summary>
#if !NET20
        public static Task CopyAsync(IOAdapter Original, string OriginalPath, IOAdapter Destination, string DestinationPath) => CopyAsync(Original, OriginalPath, Destination, DestinationPath, CancellationToken.None);
        public static async Task CopyAsync(IOAdapter Original, string OriginalPath, IOAdapter Destination, string DestinationPath, CancellationToken cancellationToken)
        {
            using (var orig = await Original.OpenReadAsync(OriginalPath, cancellationToken).ConfigureAwait(false))
            {
                try { await Destination.WriteAsync(DestinationPath, orig, cancellationToken).ConfigureAwait(false); }
                catch
                {
                    try { await Destination.DeleteAsync(DestinationPath).ConfigureAwait(false); } catch { }
                    throw;
                }
            }
        }
#endif
        #endregion
    }
}
