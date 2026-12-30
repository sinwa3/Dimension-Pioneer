using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 고용 가능한 상태, 불가능한 상태를 열거형으로 선언
/// </summary>
public enum ECrewHirableState
{
    NotEnoughCredit,
    Allow,
    NotEnoughBed
}

public class CrewRoster : MonoBehaviour
{
    #region 인스펙터

    [Header("채집원 고용 매니저 참조")]
    [SerializeField] private GatheringAssignmentManager _gatherManager;

    [Header("대원 스폰 포인트")]
    [SerializeField] private GameObject _spawnPoint;

    [Header("테스트용 같은 채집원 고용 인원 수")]
    [SerializeField] private int _gathererHiredCount = 0;

    [Header("테스트용 같은 탐사원 고용 인원 수")]
    [SerializeField] private int _explorerHiredCount = 0;

    [Header("테스트용 현재 크루원 수")]
    [SerializeField] private int _crewCount = 0;

    [Header("크루 업그레이드용")]
    [SerializeField] private CrewUpgrade _crewUpgrade;

    [Header("숙소 스크립트 참조")]
    [SerializeField] private Shelter _shelter;


    #endregion
    // 프로퍼티

    public int BedCount => _shelter.BedCount;
    public int GathererHiredCount => _gathererHiredCount;
    public int ExplorerHiredCount => _explorerHiredCount;
    public int CrewCount => _crewCount;

    /// <summary> GYH : 고용한 대원의 저장 칸. 되살리지 못한 대원도 남긴다 </summary>
    private readonly List<CrewMemberSaveData> _members = new();

    /// <summary>
    /// 크루 데이터와 고용 횟수를 받아서 비용 올리는 함수
    /// </summary>
    /// <param name="data"></param>
    /// <param name="hireCost"></param>
    /// <returns></returns>
    public static int GetHireCost(CrewData data, int hireCount)
    {
        // 기본 고용 비용을 변수로 저장
        int basicCost = data.BaseHireCost;
        int finalCost = 0;

        float raiseRatio = data.HireCostGrowth;
        float multiplyValue = Mathf.Pow(raiseRatio, hireCount);

        // 최종 코스트 계산하기 : 기본 비용 x 증가율 ^ 고용 횟수
        finalCost = Mathf.RoundToInt(basicCost * multiplyValue);

        return finalCost;
    }

    /// <summary>
    /// 현재 대원이 고용 가능한 상태인지 확인하고 값을 계산하여 상태를 반환하는 함수
    /// </summary>
    /// <param name="data"></param>
    /// <returns></returns>
    public ECrewHirableState CheckHirable(CrewData data)
    {
        if(_crewCount >= BedCount)
        {
            CPrint.Log("여유 침대가 없습니다. 고용 불가");

            return ECrewHirableState.NotEnoughBed;
        }

        // 데이터(대원)의 역할을 파악하고, 고용 횟수를 파악하여 코스트 계산
        int cost = GetHireCost(data, GetHiredCount(data.Role));

        if(Managers.Currency.CanSpend(CurrencyType.Credit, cost) == false)
        {
           
            CPrint.Log("크레딧이 부족합니다. 고용 불가");

            return ECrewHirableState.NotEnoughCredit;

        }

        return ECrewHirableState.Allow;
    }

    /// <summary>
    /// 고용 시도했을 때, 대원을 스폰시키고 비용을 차감하는 함수
    /// </summary>
    /// <param name="data"></param>
    public bool TryHire(CrewData data)
    {
        GatherAgent spawnedAgent = null;

        // 데이터가 들어오지 않았을 경우
        if (data == null)
        {
            return false;
        }

        // 탐사원도, 채집원도 아닐경우
        if (data.Role != ECrewType.Explorer && data.Role != ECrewType.Gatherer)
        {
            return false;
        }

        // 고용 불가능한 상태일경우
        if (CheckHirable(data) != ECrewHirableState.Allow)
        {
            CPrint.Log("고용 불가능한 상태");
            return false;
        }

        // 스폰 포인트가 안들어가 있을 경우
        if (_spawnPoint == null)
        {
            CPrint.Warning("[CrewRoster] 대원 스폰 포인트 참조가 비어있다.");
            return false;
        }

        // 키값이 없거나 빈공백일 경우
        if (data.PrefabKey == null || string.IsNullOrWhiteSpace(data.PrefabKey))
        {
            return false;
        }

        //TODO : NevMash 위에 있는지도 확인하기

        // 매니저가 비어있으면서 채집원을 고용하려고 할 때만 종료
        if (_gatherManager == null && data.Role == ECrewType.Gatherer)
        {
            CPrint.Warning("[CrewRoster] 매니저 참조가 비어있다. 인스펙터 확인");
            return false;
        }

        int hireCost = GetHireCost(data, GetHiredCount(data.Role));

        if (Managers.Currency.TrySpend(CurrencyType.Credit, hireCost) == false)
        {
            return false;
        }

        // GYH : 스폰에 실패하면 돈을 돌려준다
        if (SpawnCrew(data, out spawnedAgent) == false)
        {
            Managers.Currency.Add(CurrencyType.Credit, hireCost);
            return false;
        }

        AddHired(data, new CrewMemberSaveData { CrewId = data.ID });

        if(spawnedAgent != null)
        {
            _gatherManager.ResisterGatherer(spawnedAgent);
        }

        CPrint.Log("대원 고용 및 스폰 성공");

        return true;
    }

    /// <summary> GYH : 해고할 수 있는 쉬는 탐사원이 있는지 </summary>
    public bool HasIdleExplorer()
    {
        return FindIdleExplorer() != null;
    }

    /// <summary> GYH : 쉬는 탐사원 한 명을 해고한다. 해고했으면 true </summary>
    // 크레딧 환불 X
    public bool TryDismissExplorer(CrewData data)
    {
        if (data == null || data.Role != ECrewType.Explorer)
        {
            CPrint.Warning("[CrewRoster] 탐사원 데이터가 아니라 해고하지 않습니다.");
            return false;
        }

        int index = _members.FindIndex(member => member != null && member.CrewId == data.ID);
        ExploreAgent target = FindIdleExplorer();

        if (index < 0 || _explorerHiredCount <= 0 || target == null)
        {
            CPrint.Warning($"[CrewRoster] 해고할 쉬는 탐사원이 없습니다. 고용 {_explorerHiredCount}, 저장 칸 {index}, 쉬는 탐사원 {target != null}");
            return false;
        }

        // 같은 프레임에 다시 찾는 것 방지
        target.gameObject.SetActive(false);
        Destroy(target.gameObject);

        _members.RemoveAt(index);
        _explorerHiredCount--;
        _crewCount--;

        CPrint.Log($"[CrewRoster] 탐사원을 해고했습니다. 남은 탐사원 {_explorerHiredCount}");

        return true;
    }

    /// <summary> GYH : 쉬는 탐사원 하나를 찾는다. 없으면 null </summary>
    // 탐사 포인트가 없으면 쉬는 탐사원
    private static ExploreAgent FindIdleExplorer()
    {
        return System.Array.Find(FindObjectsOfType<ExploreAgent>(), explorer => explorer.ExplorePoint == null);
    }

    /// <summary> GYH : 대원 프리팹을 스폰 포인트에 세우고 채집원이면 초기화한다 </summary>
    // 스폰 포인트와 프리팹 키는 부르는 쪽이 먼저 확인한다. 돈과 고용 횟수는 건드리지 않는다
    private bool SpawnCrew(CrewData data, out GatherAgent agent)
    {
        string path = ResourceKey.Path.Prefab + data.PrefabKey;
        GameObject crew = Managers.Resource.Spawn(path, _spawnPoint.transform.position, Quaternion.identity);
        agent = null;

        if (crew == null)
        {
            CPrint.Error($"[CrewRoster] 대원 프리팹을 스폰하지 못했습니다. {path}");
            return false;
        }

        if (data.Role == ECrewType.Gatherer)
        {
            agent = crew.GetComponent<GatherAgent>();

            if (agent == null)
            {
                CPrint.Error($"[CrewRoster] {data.PrefabKey}에 GatherAgent가 없습니다.");
                Destroy(crew);
                return false;
            }

            agent.Initialize(data, _crewUpgrade);
        }

        return true;
    }

    /// <summary> GYH : 직군별 고용 횟수, 대원 수, 저장할 목록을 같이 올린다 </summary>
    private void AddHired(CrewData data, CrewMemberSaveData member)
    {
        if (data.Role == ECrewType.Explorer)
        {
            _explorerHiredCount++;
        }

        else if (data.Role == ECrewType.Gatherer)
        {
            _gathererHiredCount++;
        }

        _crewCount++;
        _members.Add(member);
    }

    /// <summary> GYH : 저장 칸에 지금 고용된 대원을 적는다 </summary>
    public void Export(CrewSaveData saveData)
    {
        if (saveData == null)
        {
            CPrint.Error("[CrewRoster] 적을 저장 칸이 null입니다.");
            return;
        }

        // 새 리스트로 적어 저장 뒤 고용이 저장 칸에 섞이지 않게 한다. 안의 대원 칸은 같은 객체다
        saveData.Members = new List<CrewMemberSaveData>(_members);
    }

    /// <summary> GYH : 저장된 대원을 비용 없이 다시 스폰한다 </summary>
    // 게임씬 시작할 때 한 번만 부른다. 이미 스폰한 대원은 지우지 않아 두 번 부르면 겹친다
    public void Import(CrewSaveData saveData)
    {
        // 인스펙터 테스트 값 대신 저장된 목록으로 처음부터 센다
        _gathererHiredCount = 0;
        _explorerHiredCount = 0;
        _crewCount = 0;
        _members.Clear();

        // SaveData가 칸을 늘 채우니 null이면 버그다
        if (saveData == null)
        {
            CPrint.Error("[CrewRoster] 불러올 저장 칸이 null입니다.");
            return;
        }

        // 옛 저장 파일은 null이 아니라 빈 목록으로 온다
        if (saveData.Members == null)
        {
            return;
        }

        if (_spawnPoint == null)
        {
            CPrint.Error("[CrewRoster] 스폰 포인트가 비어 저장된 대원을 되살리지 못합니다.");
        }

        foreach (CrewMemberSaveData member in saveData.Members)
        {
            if (member == null)
            {
                continue;
            }

            // 표에 없는 ID면 Get이 에러를 남기고 null을 준다
            CrewData data = Managers.Table.Crew.Get(member.CrewId);

            if (data != null && CanRestore(data) && SpawnCrew(data, out GatherAgent agent))
            {
                AddHired(data, member);

                // 대원 등록
                if(agent != null && _gatherManager != null)
                {
                    _gatherManager.ResisterGatherer(agent);
                }

                else if(agent != null && _gatherManager == null)
                {
                    CPrint.Warning("[CrewRoster] 매니저 참조가 비어있다. 인스펙터 확인");
                }

                continue;
            }

            // 되살리지 못해도 목록과 침대에는 남긴다. 고용 횟수에는 안 세어 다음 고용 비용이 그만큼 싸다
            CPrint.Error($"[CrewRoster] 저장된 대원을 되살리지 못해 목록에만 남깁니다. {member.CrewId}");
            _crewCount++;
            _members.Add(member);
        }
    }

    /// <summary> GYH : 저장된 대원을 스폰할 수 있는지 확인한다 </summary>
    // 이미 고용한 대원이라 침대와 크레딧은 보지 않는다
    private bool CanRestore(CrewData data)
    {
        if (_spawnPoint == null || string.IsNullOrWhiteSpace(data.PrefabKey))
        {
            return false;
        }

        return data.Role == ECrewType.Explorer || data.Role == ECrewType.Gatherer;
    }

    /// <summary>
    /// 대원의 ECrewType 받아서 현재 고용된 횟수의 값을 반환한다. 
    /// </summary>
    /// <param name="role"></param>
    /// <returns></returns>
    private int GetHiredCount(ECrewType role)
    {
        if (role == ECrewType.Explorer)
        {
            return _explorerHiredCount;
        }

        else if(role == ECrewType.Gatherer)
        {
            return _gathererHiredCount;
        }

        return 0;
    }
}

