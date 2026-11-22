using DG.Tweening;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace CasualGame
{
    public class ExplainUIForm : MonoBehaviour
    {
        [SerializeField] private float upDistance = 70f;
        [SerializeField] float fadeDuration = 0.5f;
        [SerializeField] float moveDuration = 0.5f;
        [SerializeField] private float scaleDuration = 0.3f;
        [SerializeField] float showInterval = 0.2f;

        [SerializeField] private RectTransform step1, step2, step3, arrow1, arrow2, tapTxt;
        [SerializeField] private Button tapBtn;
        private CanvasGroup _step1Cg, _step2Cg, _step3Cg, _arrow1Cg, _arrow2Cg, _tapTxtCg;

        private Sequence _sequence;

        // 记录初始位置
        private Vector2 _step1Start, _step2Start, _step3Start, _arrow1Start, _arrow2Start, _tapStart;

        private void Awake()
        {
            _step1Cg = step1.GetComponent<CanvasGroup>();
            _step2Cg = step2.GetComponent<CanvasGroup>();
            _step3Cg = step3.GetComponent<CanvasGroup>();
            _arrow1Cg = arrow1.GetComponent<CanvasGroup>();
            _arrow2Cg = arrow2.GetComponent<CanvasGroup>();
            _tapTxtCg = tapTxt.GetComponent<CanvasGroup>();

            // 缓存初始位置
            _step1Start = step1.anchoredPosition;
            _step2Start = step2.anchoredPosition;
            _step3Start = step3.anchoredPosition;
            _arrow1Start = arrow1.anchoredPosition;
            _arrow2Start = arrow2.anchoredPosition;
            _tapStart = tapTxt.anchoredPosition;
        }

        protected void OnEnable()
        {
            tapBtn.onClick.AddListener(() => gameObject.SetActive(false));
            PlayAnimation();
        }

        private void PlayAnimation()
        {
            _sequence?.Kill(true);
            ResetUI();

            _sequence = DOTween.Sequence();

            // 定义一个辅助方法，用于将单个元素的动画插入到序列中
            void AddElement(RectTransform rect, CanvasGroup cg, Vector2 startPos, float startTime)
            {
                var targetPos = startPos - new Vector2(0, upDistance);
                _sequence.Insert(startTime, rect.DOAnchorPos(targetPos, moveDuration).SetEase(Ease.OutCubic));
                _sequence.Insert(startTime, cg.DOFade(1f, fadeDuration));
                _sequence.Insert(startTime, rect.DOScale(Vector3.one, scaleDuration).SetEase(Ease.OutBack));
            }

            // 计算每个元素开始的绝对时间点
            float t1 = 0f;
            float t2 = showInterval * 1;
            float t3 = showInterval * 2;
            float t4 = showInterval * 3;
            float t5 = showInterval * 4;
            float t6 = showInterval * 5;

            // 按照顺序和计算好的时间插入动画
            AddElement(step1, _step1Cg, _step1Start, t1);
            AddElement(arrow1, _arrow1Cg, _arrow1Start, t2);
            AddElement(step2, _step2Cg, _step2Start, t3);
            AddElement(arrow2, _arrow2Cg, _arrow2Start, t4);
            AddElement(step3, _step3Cg, _step3Start, t5);
            AddElement(tapTxt, _tapTxtCg, _tapStart, t6);
            _sequence.InsertCallback(t6, () => tapBtn.interactable = true);
        }

        private void ResetUI()
        {
            step1.anchoredPosition = _step1Start;
            step2.anchoredPosition = _step2Start;
            step3.anchoredPosition = _step3Start;
            arrow1.anchoredPosition = _arrow1Start;
            arrow2.anchoredPosition = _arrow2Start;
            tapTxt.anchoredPosition = _tapStart;

            step1.localScale = Vector3.one * 0.6f;
            step2.localScale = Vector3.one * 0.6f;
            step3.localScale = Vector3.one * 0.6f;
            arrow1.localScale = Vector3.one * 0.6f;
            arrow2.localScale = Vector3.one * 0.6f;
            tapTxt.localScale = Vector3.one * 0.6f;
            /*
            step1.localRotation = Quaternion.Euler(0f, 0f, 60f);
            step2.localRotation = Quaternion.Euler(0f, 0f, 60f);
            step3.localRotation = Quaternion.Euler(0f, 0f, 60f);
            arrow1.localRotation = Quaternion.Euler(0f, 0f, 60f);
            arrow2.localRotation = Quaternion.Euler(0f, 0f, 60f);
            tapTxt.localRotation = Quaternion.Euler(0f, 0f, 60f);
            */

            // 设置透明度为 0
            _step1Cg.alpha = 0f;
            _step2Cg.alpha = 0f;
            _step3Cg.alpha = 0f;
            _arrow1Cg.alpha = 0f;
            _arrow2Cg.alpha = 0f;
            _tapTxtCg.alpha = 0f;

            tapBtn.interactable = false;
        }

        private void OnDisable()
        {
            tapBtn.onClick.RemoveAllListeners();
            _sequence?.Kill(true);
        }
    }
}