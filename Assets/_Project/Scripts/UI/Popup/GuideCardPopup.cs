using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary> GYH : 그림과 글로 된 설명을 한 장씩 넘겨 보는 팝업 </summary>
// 장마다 들어가는 주제, 그림, 글은 프리팹에서 입력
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
        public GuideTopic Topic;
        public string Title;
        public Sprite Picture;
        public string Headline;
        public string Detail;
    }

    private const string NextLabel = "다음";
    private const float DisabledAlpha = 0.4f;
    private const float DotInterval = 34f;

    [SerializeField] private GuideCard[] _cards;

    [Header("몇 번째 장인지 보여 주는 점")]
    [SerializeField] private List<Image> _dots;
    [SerializeField] private Color _dotColor = Color.gray;
    [SerializeField] private Color _currentDotColor = Color.cyan;

    [Header("다음 버튼")]
    [SerializeField] private Color _nextColor = Color.gray;
    [SerializeField] private Color _nextTextColor = Color.white;
    [SerializeField] private Color _lastColor = Color.yellow;
    [SerializeField] private Color _lastTextColor = Color.black;

    private GuideCard[] _shownCards;
    private string _lastLabel = "시작하기";
    private int _index;

    protected override void OnAwake()
    {
        Bind<Button>(typeof(Buttons));
        Bind<TMP_Text>(typeof(Texts));
        Bind<Image>(typeof(Images));

        SetTopics(new[] { GuideTopic.Intro });
    }

    protected override void OnStart()
    {
        Get<Button>(Buttons.PrevBtn).onClick.AddListener(HandlePrevClicked);
        Get<Button>(Buttons.NextBtn).onClick.AddListener(HandleNextClicked);

        if (_shownCards.Length == 0)
        {
            Close();
            return;
        }

        ArrangeDots();
        ShowCard(0);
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

    /// <summary> GYH : 보여 줄 주제를 정한다. 정하지 않으면 게임 초기 설명 </summary>
    // 팝업을 연 직후에 호출 (순서는 프리팹의 카드 순서)
    public void SetTopics(IEnumerable<GuideTopic> topics)
    {
        _shownCards = _cards.Where(card => topics.Contains(card.Topic)).ToArray();

        foreach (GuideTopic topic in topics)
        {
            if (_shownCards.All(card => card.Topic != topic))
            {
                CPrint.Error($"[GuideCardPopup] 프리팹에 {topic} 카드가 없습니다.");
            }
        }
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
        if (_index >= _shownCards.Length - 1)
        {
            Close();
            return;
        }

        ShowCard(_index + 1);
    }

    /// <summary> GYH : 보여 줄 장 수만큼 점을 표시한다 </summary>
    private void ArrangeDots()
    {
        while (_dots.Count < _shownCards.Length)
        {
            _dots.Add(Instantiate(_dots[0], _dots[0].transform.parent));
        }

        float firstX = (_shownCards.Length - 1) * -0.5f * DotInterval;

        for (int i = 0; i < _dots.Count; i++)
        {
            RectTransform dot = _dots[i].rectTransform;
            dot.anchoredPosition = new Vector2(firstX + i * DotInterval, dot.anchoredPosition.y);
            dot.gameObject.SetActive(i < _shownCards.Length);
        }
    }

    private void ShowCard(int index)
    {
        _index = index;
        GuideCard card = _shownCards[index];

        Get<TMP_Text>(Texts.TitleText).text = card.Title;
        Get<TMP_Text>(Texts.HeadlineText).text = card.Headline;
        Get<TMP_Text>(Texts.DetailText).text = card.Detail;
        Get<Image>(Images.PictureImg).sprite = card.Picture;

        for (int i = 0; i < _dots.Count; i++)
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

        bool isLast = _index == _shownCards.Length - 1;
        Get<Button>(Buttons.NextBtn).image.color = isLast ? _lastColor : _nextColor;

        TMP_Text nextText = Get<TMP_Text>(Texts.NextText);
        nextText.text = isLast ? _lastLabel : NextLabel;
        nextText.color = isLast ? _lastTextColor : _nextTextColor;
    }
}
