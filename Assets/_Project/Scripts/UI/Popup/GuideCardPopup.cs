using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary> GYH : 그림과 글로 된 설명을 한 장씩 넘겨 보는 팝업 </summary>
// 장마다 들어가는 그림과 글은 프리팹에서 입력
public class GuideCardPopup : BasePopup
{
    private enum Buttons
    {
        PrevBtn,
        NextBtn,
    }

    private enum Texts
    {
        TitleText,
        HeadlineText,
        DetailText,
        NextText,
    }

    private enum Images
    {
        PictureImg,
    }

    /// <summary> GYH : 설명 한 장 </summary>
    [Serializable]
    private sealed class GuideCard
    {
        public string Title;
        public Sprite Picture;
        public string Headline;
        public string Detail;
    }

    private const string NextLabel = "다음";
    private const float DisabledAlpha = 0.4f;

    [SerializeField] private GuideCard[] _cards;

    [Header("몇 번째 장인지 보여 주는 점")]
    [SerializeField] private Image[] _dots;
    [SerializeField] private Color _dotColor = Color.gray;
    [SerializeField] private Color _currentDotColor = Color.cyan;

    [Header("다음 버튼")]
    [SerializeField] private Color _nextColor = Color.gray;
    [SerializeField] private Color _nextTextColor = Color.white;
    [SerializeField] private Color _lastColor = Color.yellow;
    [SerializeField] private Color _lastTextColor = Color.black;

    private string _lastLabel = "시작하기";
    private int _index;

    protected override void OnAwake()
    {
        Bind<Button>(typeof(Buttons));
        Bind<TMP_Text>(typeof(Texts));
        Bind<Image>(typeof(Images));
    }

    protected override void OnStart()
    {
        Get<Button>(Buttons.PrevBtn).onClick.AddListener(HandlePrevClicked);
        Get<Button>(Buttons.NextBtn).onClick.AddListener(HandleNextClicked);

        ShowCard(0);

        // 소리에서 예외가 나도 버튼은 동작하게 마지막에 호출
        Managers.Sound.PlaySfx(SoundKey.Name.SfxType.PopupOpen);
    }

    protected override void OnUpdate()
    {
    }

    public override void OnInputKey()
    {
        if (Managers.Input.KeyDown_Enter)
        {
            HandleNextClicked();
        }
        else if (Managers.Input.TryUseEsc())
        {
            Close();
        }
    }

    protected override void DestroyOverride()
    {
        Get<Button>(Buttons.PrevBtn)?.onClick.RemoveAllListeners();
        Get<Button>(Buttons.NextBtn)?.onClick.RemoveAllListeners();
    }

    /// <summary> GYH : 마지막 장의 버튼 글자를 바꾼다 </summary>
    public void SetLastLabel(string label)
    {
        _lastLabel = label;
    }

    private void HandlePrevClicked()
    {
        ShowCard(_index - 1);
    }

    private void HandleNextClicked()
    {
        if (_index == _cards.Length - 1)
        {
            Close();
            return;
        }

        ShowCard(_index + 1);
    }

    private void ShowCard(int index)
    {
        _index = index;
        GuideCard card = _cards[index];

        Get<TMP_Text>(Texts.TitleText).text = card.Title;
        Get<TMP_Text>(Texts.HeadlineText).text = card.Headline;
        Get<TMP_Text>(Texts.DetailText).text = card.Detail;
        Get<Image>(Images.PictureImg).sprite = card.Picture;

        for (int i = 0; i < _dots.Length; i++)
        {
            _dots[i].color = i == index ? _currentDotColor : _dotColor;
        }

        UpdateButtons();
    }

    private void UpdateButtons()
    {
        // 첫 장에서 숨기면 다음 버튼 자리가 움직여서 흐리게만 표시
        Button prevButton = Get<Button>(Buttons.PrevBtn);
        prevButton.interactable = _index > 0;
        prevButton.gameObject.GetOrAddComponent<CanvasGroup>().alpha = _index > 0 ? 1f : DisabledAlpha;

        bool isLast = _index == _cards.Length - 1;
        Get<Button>(Buttons.NextBtn).image.color = isLast ? _lastColor : _nextColor;

        TMP_Text nextText = Get<TMP_Text>(Texts.NextText);
        nextText.text = isLast ? _lastLabel : NextLabel;
        nextText.color = isLast ? _lastTextColor : _nextTextColor;
    }
}
