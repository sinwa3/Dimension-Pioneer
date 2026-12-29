/// <summary> Resources 폴더 경로에 있는 사운드를 가져오기 위한 키 </summary>
public abstract class SoundKey
{
    public static class Path
    {
        public const string Sound = "Sound/";
        public const string SoundMixer = Sound + "Mixer/SoundMixer";

        public const string Bgm = Sound + "Bgm/";
        public const string Sfx = Sound + "Sfx/";
    }

    public static class Name
    {
        #region ===== 사운드 =====
        
        public enum BgmType
        {
            Title,
            Game,
        }

        public enum SfxType
        {
            // 이름이 Resources/Sound/Sfx 안의 파일 이름이다
            // 프리팹에 번호로 저장되니 끝에만 더한다
            ButtonClick,
            Confirm,
            Cancel,
            PopupOpen,
            CreditGet,
            Gathering_Stone,
            Purchase,
            StormWarning,
            ZoneOpen,
            BeaconOn,
        }
        
        #endregion ===== 사운드 =====
    }
}
