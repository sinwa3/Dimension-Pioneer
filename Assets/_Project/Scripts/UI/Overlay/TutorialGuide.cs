using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;

/// <summary> GYH : 채집, 판매, 강화, 고용을 한 단계씩 알려 주는 튜토리얼 </summary>
// 누를 곳만 밝히고 글 한 줄 표시
// 구역 기능은 설명 카드로 안내
public class TutorialGuide : BaseOverlay
{
    // 딤 990보다 위, 토스트 997보다 아래
    public override int SortingOrder => 991;

    private enum GameObjects
    {
        Bar,
        Arrow,
    }

    private enum Texts
    {
        GuideText,
    }

    // Crew.csv의 채집원 ID
    private const int GathererId = 1;

    // Zone.csv의 심장부 ID
    private const int BeaconZoneId = 6;

    // 처음 겪을 때 카드로 설명할 것
    private static readonly GuideTopic[] CardTopics = { GuideTopic.Explore, GuideTopic.Lighthouse, GuideTopic.Beacon, GuideTopic.Storm };

    private const string CardLastLabel = "확인";

    private const string HireButtonName = "HireBtn";
    private const string UpgradeButtonName = "UpgradeBtn";

    // TutorialStep 번호 순서
    private static readonly string[] GuideTexts =
    {
        "수정을 우클릭하면 걸어가서 캡니다",
        "판매대를 우클릭하면 크레딧을 받습니다",
        "크레딧으로 사령관을 강화할 수 있습니다",
        "고용한 채집원은 판매를 맡기면 꺼 둬도 크레딧을 법니다",
    };

    private const string ArrowPrefix = "화살표 쪽으로 가서 ";

    // 안 보이는 것으로 보는 화면 끝 비율
    private const float ScreenMargin = 0.1f;

    // 아래쪽은 안내 글에 가려지지 않는 높이
    private const float BottomMargin = 0.2f;

    [Tooltip("월드에서 밝힐 네모 한 변(화면 높이 대비)")]
    [Range(0.05f, 0.5f)]
    [SerializeField] private float _worldHoleRatio = 0.18f;

    private GameObject _bar;
    private Transform _arrow;

    private NavMeshAgent _player;
    private PlayerMovement _movement;
    private PlayerGathering _gathering;
    private PlayerInventory _inventory;
    private CommanderUpgrades _upgrades;
    private CrewRoster _crewRoster;
    private CrewData _gatherer;
    private InventorySaleStand _saleStand;
    private PlayerMoveTarget _saleTarget;
    private Button _hireButton;
    private Button _upgradeButton;
    private bool _hasFlag;

    private int _lastQuantity;
    private bool _isGathered;
    private bool _isSold;

    private bool _isShown;
    private PlayerMoveTarget _moveTarget;

    private bool _isDimOn;

    private static TutorialSaveData Save => Managers.Data.Current.Tutorial;

    // 채집과 판매는 월드, 강화와 고용은 HUD 버튼
    private static bool IsWorldStep => Save.Step <= TutorialStep.Sell;

    // 바닥이 아니라 몸통을 밝히게 1m 올림
    private Vector3 WorldTarget => _moveTarget.transform.position + Vector3.up;

    protected override void OnAwake()
    {
        Bind<GameObject>(typeof(GameObjects));
        Bind<TMP_Text>(typeof(Texts));

        _bar = Get<GameObject>(GameObjects.Bar);
        _bar.SetActive(false);

        _arrow = Get<GameObject>(GameObjects.Arrow).transform;
        _arrow.gameObject.SetActive(false);
    }

    private void Start()
    {
        GameObject.FindGameObjectWithTag(TagKey.Player)?.TryGetComponent(out _player);
        _movement = FindObjectOfType<PlayerMovement>();
        _gathering = FindObjectOfType<PlayerGathering>();
        _inventory = FindObjectOfType<PlayerInventory>();
        _upgrades = FindObjectOfType<CommanderUpgrades>();
        _crewRoster = FindObjectOfType<CrewRoster>();
        _saleStand = FindObjectOfType<InventorySaleStand>();
        _saleStand?.TryGetComponent(out _saleTarget);
        _gatherer = Managers.Table.Crew.Get(GathererId);
        _hasFlag = FindObjectOfType<ExplorationFlag>() != null;

        BaseHUD hud = Managers.UI.CurrentHUD;

        if (hud != null)
        {
            _hireButton = hud.gameObject.FindChild<Button>(HireButtonName, true);
            _upgradeButton = hud.gameObject.FindChild<Button>(UpgradeButtonName, true);
        }

        if (_player == null || _movement == null || _gathering == null || _inventory == null || _upgrades == null
            || _crewRoster == null || _saleTarget == null || _gatherer == null || _hireButton == null || _upgradeButton == null)
        {
            CPrint.Error("[TutorialGuide] 안내할 대상을 찾을 수 없어 튜토리얼과 설명 카드를 끕니다.");
            enabled = false;
            return;
        }

        _lastQuantity = _inventory.TotalQuantity;
        SubscribeEvents();
    }

    private void OnDestroy()
    {
        UnsubscribeEvents();
    }

    // 클릭으로 열린 팝업과 걷기까지 보려고 LateUpdate 사용
    private void LateUpdate()
    {
        // 초기화 직후 옛 씬의 대원을 보고 단계를 넘기는 것 방지
        if (Managers.Scene.IsChanging)
        {
            Hide();
            return;
        }

        UpdateGathered();
        OpenNewCard();

        if (Save.Step >= TutorialStep.Done)
        {
            return;
        }

        if (IsFinished(Save.Step) || IsExperienced(Save.Step))
        {
            Complete();
            return;
        }

        // 팝업이나 로딩이 화면을 가린 동안 숨김
        if (Managers.UI.CurrentPopup != null || !Managers.Input.CanReceivePlayer)
        {
            Hide();
            return;
        }

        if (!_isShown)
        {
            if (!IsReady(Save.Step))
            {
                return;
            }

            Show();
        }

        UpdateView();
    }

    private void SubscribeEvents()
    {
        _saleStand.OnSaleCompleted += HandleSaleCompleted;
    }

    private void UnsubscribeEvents()
    {
        if (_saleStand != null)
        {
            _saleStand.OnSaleCompleted -= HandleSaleCompleted;
        }
    }

    private void HandleSaleCompleted(PlayerInventory seller, IReadOnlyDictionary<string, long> quantities)
    {
        _isSold = true;
    }

    private void UpdateGathered()
    {
        _isGathered = _inventory.TotalQuantity > _lastQuantity;
        _lastQuantity = _inventory.TotalQuantity;
    }

    #region ===== 단계 =====

    /// <summary> GYH : 안내한 일을 했는지 </summary>
    private bool IsFinished(TutorialStep step)
    {
        switch (step)
        {
            case TutorialStep.Gather:
                // 다시 볼 때 이미 꽉 차 있으면 캘 수 없음
                return (_isShown && _isGathered) || IsInventoryFull();

            case TutorialStep.Sell:
                return _isSold;

            case TutorialStep.Upgrade:
                return _isShown && Managers.UI.IsPopupOpen<UpgradePopup>();

            case TutorialStep.Hire:
                return _isShown && Managers.UI.IsPopupOpen<CrewHirePopup>();

            default:
                return false;
        }
    }

    /// <summary> GYH : 이미 해 본 일이라 안내가 필요 없는지 </summary>
    private bool IsExperienced(TutorialStep step)
    {
        if (Save.IsReplay)
        {
            return false;
        }

        bool isUpgraded = Managers.Data.Current.Player.CommanderLevels?.Count > 0;
        bool isHired = _crewRoster.GathererHiredCount > 0;

        switch (step)
        {
            case TutorialStep.Upgrade:
                return isUpgraded;

            case TutorialStep.Hire:
                return isHired;

            default:
                return isUpgraded || isHired;
        }
    }

    /// <summary> GYH : 안내할 때가 됐는지. 월드 단계는 밝힐 곳도 정한다 </summary>
    private bool IsReady(TutorialStep step)
    {
        switch (step)
        {
            case TutorialStep.Gather:
                return TryGetNearestNode(out _moveTarget);

            case TutorialStep.Sell:
                _moveTarget = _saleTarget;
                return IsInventoryFull();

            case TutorialStep.Upgrade:
                // 아직 강화한 적이 없어 모든 강화의 비용이 같음
                return CanPay(_upgrades.Cost(CommanderStat.GatheringInterval));

            case TutorialStep.Hire:
                return CanPay(CrewRoster.GetHireCost(_gatherer, _crewRoster.GathererHiredCount));

            default:
                return false;
        }
    }

    private void Complete()
    {
        Hide();

        Save.Step++;
        _isSold = false;

        if (Save.Step == TutorialStep.Done)
        {
            Save.IsReplay = false;
        }
    }

    private bool IsInventoryFull()
    {
        return _inventory.TotalQuantity >= _inventory.GetCapacity();
    }

    // 다시 볼 때는 크레딧이 모자라도 안내
    private static bool CanPay(double cost)
    {
        return Save.IsReplay || Managers.Currency.CanSpend(CurrencyType.Credit, cost);
    }

    private bool TryGetNearestNode(out PlayerMoveTarget target)
    {
        target = null;
        float nearest = float.MaxValue;

        foreach (GatheringNode node in GatheringNode.ActiveNodes)
        {
            float distance = (node.transform.position - _inventory.transform.position).sqrMagnitude;

            if (node.CanGather && distance < nearest && node.TryGetComponent(out PlayerMoveTarget moveTarget))
            {
                nearest = distance;
                target = moveTarget;
            }
        }

        return target != null;
    }

    #endregion ===== 단계 =====

    #region ===== 설명 카드 =====

    /// <summary> GYH : 처음 열린 기능이 있으면 설명 카드를 연다 </summary>
    private void OpenNewCard()
    {
        if (Managers.UI.CurrentPopup != null || !Managers.Input.CanReceivePlayer)
        {
            return;
        }

        foreach (GuideTopic topic in CardTopics)
        {
            if (Save.SeenTopics.Contains(topic) || !IsUnlocked(topic))
            {
                continue;
            }

            if (IsOtherViewOpen())
            {
                return;
            }

            // 못 열어도 매 프레임 다시 열지 않게 먼저 저장
            Save.SeenTopics.Add(topic);

            GuideCardPopup popup = Managers.UI.OpenPopup<GuideCardPopup>();

            if (popup != null)
            {
                popup.SetTopics(new[] { topic });
                popup.SetLastLabel(CardLastLabel);
                Managers.Sound?.PlaySfx(SoundKey.Name.SfxType.PopupOpen);
            }

            return;
        }
    }

    /// <summary> GYH : 깃발 창이나 구역 개방 컷신이 나오는 중인지 </summary>
    // 둘 다 UIManager가 모르는 화면이라 직접 확인
    private static bool IsOtherViewOpen()
    {
        ZoneOpenDirector director = FindObjectOfType<ZoneOpenDirector>();

        return FindObjectOfType<UI_ExplorationFlagPopup>() != null || (director != null && director.IsPlaying);
    }

    /// <summary> GYH : 카드로 설명할 기능이 열렸는지 </summary>
    private bool IsUnlocked(GuideTopic topic)
    {
        switch (topic)
        {
            case GuideTopic.Explore:
                return _hasFlag && Save.Step == TutorialStep.Done;

            case GuideTopic.Lighthouse:
                return IsAnyZoneExplored();

            case GuideTopic.Beacon:
                return Managers.Zone.IsOpened(BeaconZoneId);

            case GuideTopic.Storm:
                return IsAnyZoneStormy();

            default:
                return false;
        }
    }

    /// <summary> GYH : 탐사를 마치고 아직 열지 않은 구역이 있는지 </summary>
    private static bool IsAnyZoneExplored()
    {
        // Zone.csv의 ID는 1부터 차례로
        for (int zoneId = 1; zoneId <= Managers.Zone.TotalCount; zoneId++)
        {
            if (Managers.Exploration.GetFogState(zoneId) == FogState.ReadyToOpen)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary> GYH : 폭풍 징후나 폭풍이 온 구역이 있는지 </summary>
    private static bool IsAnyZoneStormy()
    {
        for (int zoneId = 1; zoneId <= Managers.Zone.TotalCount; zoneId++)
        {
            if (Managers.Exploration.FogStorm.GetState(zoneId) != FogStormState.None)
            {
                return true;
            }
        }

        return false;
    }

    #endregion ===== 설명 카드 =====

    #region ===== 표시 =====

    private void Show()
    {
        _isShown = true;
        Get<TMP_Text>(Texts.GuideText).text = GuideTexts[(int)Save.Step];
    }

    private void Hide()
    {
        if (!_isShown)
        {
            return;
        }

        _isShown = false;
        _bar.SetActive(false);
        _arrow.gameObject.SetActive(false);
        HideDim();
    }

    /// <summary> GYH : 시킨 일을 하러 가거나 하는 동안 글과 딤을 숨긴다 </summary>
    private void UpdateView()
    {
        bool isBusy = IsMoving() || IsWorking();
        Vector3 point = GetTargetPoint();
        bool isVisible = IsInScreen(point);

        // 대상이 안 보이면 걷는 중에도 갈 곳을 알려 줌
        _bar.SetActive(!isBusy || !isVisible);
        UpdateArrow(!isVisible, point);

        if (isBusy || !isVisible)
        {
            HideDim();
        }
        else if (!_isDimOn)
        {
            ShowDim();
        }
    }

    /// <summary> GYH : 화면 밖 대상이 있는 쪽을 화살표로 가리킨다 </summary>
    private void UpdateArrow(bool isOn, Vector3 point)
    {
        if (_arrow.gameObject.activeSelf != isOn)
        {
            _arrow.gameObject.SetActive(isOn);

            string text = GuideTexts[(int)Save.Step];
            Get<TMP_Text>(Texts.GuideText).text = isOn ? ArrowPrefix + text : text;
        }

        if (!isOn)
        {
            return;
        }

        // 카메라 뒤에 있으면 좌우와 위아래가 뒤집혀 나옴
        Vector2 direction = new Vector2((point.x - 0.5f) * Screen.width, (point.y - 0.5f) * Screen.height);
        _arrow.right = direction * Mathf.Sign(point.z);
    }

    // 도착 뒤 감속하는 0.3초쯤도 걷는 중으로 판정
    // 딤이 켜진 뒤에는 깜빡임 방지로 속도 확인 X
    private bool IsMoving()
    {
        return _player.hasPath || (!_isDimOn && _player.velocity.sqrMagnitude > 0.0001f);
    }

    /// <summary> GYH : 도착해서 캐거나 파는 중인지 </summary>
    private bool IsWorking()
    {
        switch (Save.Step)
        {
            case TutorialStep.Gather:
                return _gathering.IsGathering;

            case TutorialStep.Sell:
                return _saleStand.ReadySeller != null;

            default:
                return false;
        }
    }

    /// <summary> GYH : 대상의 화면 위치(0~1)를 반환한다 </summary>
    // HUD 버튼은 늘 보이니 화면 가운데로 처리
    private Vector3 GetTargetPoint()
    {
        if (!IsWorldStep)
        {
            return new Vector3(0.5f, 0.5f, 1f);
        }

        return Camera.main != null ? Camera.main.WorldToViewportPoint(WorldTarget) : Vector3.zero;
    }

    // 화면 밖을 밝히면 전체가 어두워져 클릭이 다 막힘
    private static bool IsInScreen(Vector3 point)
    {
        return point.z > 0f && point.x > ScreenMargin && point.x < 1f - ScreenMargin
            && point.y > BottomMargin && point.y < 1f - ScreenMargin;
    }

    private void ShowDim()
    {
        _isDimOn = true;

        if (IsWorldStep)
        {
            Managers.UI.ShowSpotlightWorld(WorldTarget, Screen.height * _worldHoleRatio, HandleTargetClicked);
            return;
        }

        Button button = Save.Step == TutorialStep.Upgrade ? _upgradeButton : _hireButton;
        Managers.UI.ShowSpotlightUI(button.transform as RectTransform);
    }

    // 밝은 네모 안의 바닥을 눌러도 대상까지 걸어감
    private void HandleTargetClicked()
    {
        if (_moveTarget.TryGetApproachPosition(out Vector3 position) && _movement.TryMoveTo(position))
        {
            return;
        }

        // 직접 걸을 수 있게 딤만 끔
        // _isDimOn은 유지
        CPrint.Warning("[TutorialGuide] 안내한 곳으로 갈 수 없어 딤을 끕니다.");
        Managers.UI.HideSpotlight();
    }

    private void HideDim()
    {
        if (_isDimOn)
        {
            _isDimOn = false;
            Managers.UI.HideSpotlight();
        }
    }

    #endregion ===== 표시 =====
}
