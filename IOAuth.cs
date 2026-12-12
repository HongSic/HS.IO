namespace HS.IO
{
    /// <summary>
    /// 저장소에 들어갈 때 쓰는 인증 데이터. <see cref="IOProvider.Create(string, IOAuth)"/> 의 끝에 얹는다
    /// — 주소 ("s3://아이디:비밀@...") 에 넣을 수도 있지만, 비밀 값에 "/" 나 "+" 가 있으면 % 로 바꿔 써야 하고 주소가 기록에 남기 쉬워서 따로 주는 쪽이 낫다.
    /// 뜻은 저장소마다 다르다 (S3: 액세스 키 / 비밀 키 / 세션 토큰).
    /// </summary>
    public class IOAuth
    {
        public IOAuth() { }
        public IOAuth(string ID, string Secret, string Token = null)
        {
            this.ID = ID;
            this.Secret = Secret;
            this.Token = Token;
        }

        /// <summary>아이디 (S3: 액세스 키).</summary>
        public string ID { get; set; }
        /// <summary>비밀 값 (S3: 비밀 키).</summary>
        public string Secret { get; set; }
        /// <summary>토큰 (S3: 임시 자격 증명의 세션 토큰). 없으면 null.</summary>
        public string Token { get; set; }

        /// <summary>비밀 값은 보이지 않게.</summary>
        public override string ToString() => string.IsNullOrEmpty(ID) ? "(auth)" : ID + ":***";
    }
}
