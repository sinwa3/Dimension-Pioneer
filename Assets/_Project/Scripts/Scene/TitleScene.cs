/// <summary> GYH : 게임을 켜면 처음 열리는 씬. 버튼은 씬에 든 TitleHUD가 맡는다 </summary>
public class TitleScene : BaseScene
{
    protected override void OnAwake()
    {
    }

    protected override void OnStart()
    {
        Managers.Sound?.PlayBgm(SoundKey.Name.BgmType.Title, fadeTime: 1f);
    }

    protected override void OnUpdate()
    {
    }
}
