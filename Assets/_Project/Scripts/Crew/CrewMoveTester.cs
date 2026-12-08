using System.Collections;
using System.Collections.Generic;
using UnityEngine;


public enum ECrewStatus
{
    Idle,
    Move,
    Work,
    Report,
    Return
}


public class CrewMoveTester : MonoBehaviour
{
    #region 인스펙터
    [Header("대원 종류")]
    [SerializeField] private ECrewType _crewType;

    [Header("대기 포인트")]
    [SerializeField] private Transform _originPoint;

    [Header("이동 포인트1")]
    [SerializeField] private Transform _targetPoint1;

    [Header("이동 포인트2")]
    [SerializeField] private Transform _targetPoint2;

    [Header("도착 후 작업 시간")]
    [SerializeField] private float _workLimitTime = 5f;


    #endregion

    // 내부 변수
    CrewMover _crewMover;
    ECrewStatus _currentStatus = ECrewStatus.Idle;
    private float _workDurationTime = 0f;
    private bool isreporting = false;


    private void Awake()
    {
        _crewMover = GetComponent<CrewMover>();

        if( _crewMover == null )
        {
            CPrint.Error("[CrewMoveTester] CrewMover가 비어있다. 인스펙터 확인");
            return;
        }
    }

    void Start()
    {
        if(_originPoint == null)
        {
            CPrint.Error("[CrewMoveTester] originPoint가 비어있다. 인스펙터 확인");
            return;
        }

        if(_targetPoint1 == null)
        {
            CPrint.Error("[CrewMoveTester] targetPoint1이 비어있다. 인스펙터 확인");
            return;
        }

        if(_targetPoint2 == null)
        {
            CPrint.Error("[CrewMoveTester] targetPoint2가 비어있다. 인스펙터 확인");
            return;
        }
    }

    void Update()
    {
        switch (_currentStatus)
        {
            case ECrewStatus.Idle:
                break;
            case ECrewStatus.Move:
                MoveStatus();
                break;
            case ECrewStatus.Work:
                WorkStatus();
                break;
            case ECrewStatus.Report:
                ReportStatus();
                break;
            case ECrewStatus.Return:
                ReturnStatus();
                break;

            default:
                break;
        }

    }

    /// <summary>
    /// 테스트용 버튼 누르면 대원이 정해진 포인트로 탐사하러 이동 시작
    /// </summary>
    public void OnClickMember1MoveButton()
    {
        if(_crewType != ECrewType.Explorer)
        {
            return;
        }

        if(_currentStatus != ECrewStatus.Idle)
        {
            return;
        }

        _crewMover.MoveTo(_targetPoint1.position);
        _currentStatus = ECrewStatus.Move;
    }

    public void OnClickMember2MoveButton()
    {
        if (_crewType != ECrewType.Gatherer)
        {
            return;
        }

        if (_currentStatus != ECrewStatus.Idle)
        {
            return;
        }

        _crewMover.MoveTo(_targetPoint1.position);
        _currentStatus = ECrewStatus.Move;
    }

    private void MoveStatus()
    {
        if(_crewMover.IsArrived)
        {
            if(_crewType == ECrewType.Explorer)
            {
                _crewMover.OnFlashLight(true);
            }

            _crewMover.SetWork(true);
            _workDurationTime = 0f;
            _currentStatus = ECrewStatus.Work;
        }

    }

    private void WorkStatus()
    {
        _workDurationTime += Time.deltaTime;

        if (_workDurationTime >= _workLimitTime)
        {
            _crewMover.SetWork(false);

            if (_crewType == ECrewType.Explorer)
            {
                _crewMover.OnFlashLight(false);
                _crewMover.MoveTo(_originPoint.position);
                _currentStatus = ECrewStatus.Return;
            }

            else
            {
                _crewMover.MoveTo(_targetPoint2.position);
                _workDurationTime = 0f;
                _currentStatus = ECrewStatus.Report;
            }
        }
    }
    
    private void ReportStatus()
    {
        if (!_crewMover.IsArrived)
        {
            return;
        }

        if (!isreporting)
        {
            isreporting = true;
            _crewMover.SetReport(true);
        }

        _workDurationTime += Time.deltaTime;

        if( _workDurationTime >= _workLimitTime)
        {
            isreporting = false;
            _crewMover.SetReport(false);
            _crewMover.MoveTo(_originPoint.position);
            _currentStatus = ECrewStatus.Return;    
        }

    }

    private void ReturnStatus()
    {


        if (_crewMover.IsArrived)
        {
            _currentStatus = ECrewStatus.Idle;
        }
    }

}
