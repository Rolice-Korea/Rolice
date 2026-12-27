using System.Collections;
using Engine.UI;
using TMPro;
using UnityEngine;
using Rolice.Particle;

namespace Rolice.UI
{
    public class RcGameResultPanel : RcUIPanel<RcGameResultData>
    {
        [Header("Result")]
        [SerializeField] private GameObject victoryText;
        [SerializeField] private GameObject failedText;
        [SerializeField] private TMP_Text moveText;

        [Header("Stars")]
        [SerializeField] private GameObject[] starGlows;
        [SerializeField] private GameObject starGlowParticlePrefab;
        [SerializeField] private float starPopDelay = 0.3f;

        [Header("Buttons")]
        [SerializeField] private RcButton retryButton;
        [SerializeField] private RcButton nextLevelButton;
        [SerializeField] private RcButton lobbyButton;

        private RcGameResultPresenter presenter;
        private RcParticleEffectFactory particleFactory;

        protected override void OnOpen()
        {
            particleFactory = new RcParticleEffectFactory();
            presenter = new RcGameResultPresenter();
            presenter.Bind(this);
        }

        protected override void OnBeforeClose()
        {
            presenter?.Unbind();
            presenter = null;
            particleFactory?.Clear();
            particleFactory = null;
        }

        public void SetResultTitle(bool isVictory)
        {
            victoryText.SetActive(isVictory);
            failedText.SetActive(!isVictory);
        }

        /// <summary>이동 횟수, 걸린 시간(분:초), 받은 골드를 한 줄씩 표시한다.</summary>
        public void SetRecord(int moveCount, float elapsedTime, int rewardGold)
        {
            int minutes = Mathf.FloorToInt(elapsedTime / 60f);
            int seconds = Mathf.FloorToInt(elapsedTime % 60f);

            moveText.text = $"Move : {moveCount}\nTime : {minutes:D2}:{seconds:D2}\nGold : +{rewardGold}";
        }

        /// <summary>별을 모두 끈 뒤 획득한 개수만큼 하나씩 켠다. 패널이 닫히면 연출도 멈춘다.</summary>
        public void SetStars(int count)
        {
            foreach (var star in starGlows)
                star.SetActive(false);

            StartCoroutine(PopStars(Mathf.Min(count, starGlows.Length)));
        }

        private IEnumerator PopStars(int count)
        {
            for (int i = 0; i < count; i++)
            {
                yield return new WaitForSeconds(starPopDelay);
                starGlows[i].SetActive(true);
            }
        }

        public void SetRetryButtonVisible(bool visible)
        {
            retryButton.gameObject.SetActive(visible);
        }

        public void SetNextButtonVisible(bool visible)
        {
            nextLevelButton.gameObject.SetActive(visible);
        }

        public RcButton RetryButton => retryButton;
        public RcButton NextLevelButton => nextLevelButton;
        public RcButton LobbyButton => lobbyButton;
    }
}
