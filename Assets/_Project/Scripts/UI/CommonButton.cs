using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary> GYH : 누르면 살짝 줄어들고 클릭 소리가 나는 공용 버튼 </summary>
// 크기를 바꾸는 다른 연출(UIScaleTween 등)과 같이 붙이지 않는다
[RequireComponent(typeof(Button))]
public class CommonButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    #region ===== 설정 =====

    [Header("누름 연출")]
    [Tooltip("누르고 있을 때의 크기 배율")]
    [Range(0.5f, 1f)]
    [SerializeField] private float _pressedScale = 0.95f;
    [Min(0f)]
    [SerializeField] private float _scaleDuration = 0.08f;

    [Header("소리")]
    [Tooltip("코드에서 따로 소리를 내는 버튼은 끈다")]
    [SerializeField] private bool _playSound = true;
    [SerializeField] private SoundKey.Name.SfxType _clickSfx = SoundKey.Name.SfxType.ButtonClick;

    #endregion ===== 설정 =====

    private Button _button;
    private Vector3 _baseScale;
    private Tween _scaleTween;

    private void Awake()
    {
        _button = GetComponent<Button>();
        _baseScale = transform.localScale;

        _button.onClick.AddListener(HandleClicked);
    }

    private void OnDisable()
    {
        // 누른 채 꺼지면 줄어든 크기로 남는다
        _scaleTween?.Kill();
        transform.localScale = _baseScale;
    }

    private void OnDestroy()
    {
        _button.onClick.RemoveListener(HandleClicked);
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (!_button.IsInteractable())
        {
            return;
        }

        PlayScale(_baseScale * _pressedScale);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        PlayScale(_baseScale);
    }

    private void PlayScale(Vector3 scale)
    {
        // 같은 오브젝트에 걸린 남의 트윈은 건드리지 않는다
        _scaleTween?.Kill();
        // 일시정지 중에 뜨는 팝업의 버튼도 움직이게 한다
        _scaleTween = transform.DOScale(scale, _scaleDuration).SetUpdate(true);
    }

    private void HandleClicked()
    {
        if (_playSound)
        {
            Managers.Sound?.PlaySfx(_clickSfx);
        }
    }
}
