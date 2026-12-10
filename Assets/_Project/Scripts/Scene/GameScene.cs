/// <summary> GYH : 실제로 플레이하는 씬. 새 게임과 이어하기 모두 여기로 온다 </summary>
public class GameScene : BaseScene
{
    protected override void OnAwake()
    {
        Managers.Data.Current.IsStarted = true;
    }

    protected override void OnStart()
    {
    }

    protected override void OnUpdate()
    {
    }
}
