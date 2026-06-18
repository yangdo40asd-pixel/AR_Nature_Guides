using UnityEngine;
using System.Collections.Generic;
using YOLOParsing;
using TMPro; // TextMeshPro 제어를 위한 네임스페이스 추가

public class YOLOVisualizer : MonoBehaviour
{
    [Header("식물 라벨 데이터베이스")]
    [SerializeField] private string[] plantLabels = new string[] { "진달래", "개나리", "튤립" };

    [Header("UI 렌더링 설정")]
    [SerializeField] private Canvas arUiCanvas;        // 행동 1에서 만든 Canvas 연결용
    [SerializeField] private GameObject boxPrefab;     // 화면에 띄울 테두리/말풍선 프리팹

    private List<GameObject> m_ActiveInstantiatedUI = new List<GameObject>();

    /// <summary>
    /// 파싱된 객체 데이터를 기기 해상도에 맞춰 화면에 AR UI로 정밀 매핑
    /// </summary>
    public void UpdateARVisuals(List<BoundingBoxPrediction> predictions)
    {
        // 1. 정확성 확보: 잔상 방지를 위해 이전 프레임에 생성된 UI 객체들을 즉시 안전하게 제거
        ClearActiveUI();

        if (predictions == null || predictions.Count == 0 || arUiCanvas == null)
        {
            return;
        }

        // 현재 스마트폰 화면 해상도와 YOLO 입력 해상도(640x640) 간의 스케일 비율 계산
        float scaleX = (float)Screen.width / 640f;
        float scaleY = (float)Screen.height / 640f;

        foreach (var pred in predictions)
        {
            if (pred.classIndex >= plantLabels.Length || pred.classIndex < 0) continue;

            // 2. 좌표계 정밀 변환
            float x = pred.rect.x * scaleX;
            float y = (640f - (pred.rect.y + pred.rect.height)) * scaleY;
            float width = pred.rect.width * scaleX;
            float height = pred.rect.height * scaleY;

            string plantName = plantLabels[pred.classIndex];
            Debug.Log($"[YOLOVisualizer] 정밀 변환 좌표 매핑 완료 -> 식물: {plantName}, X: {x}, Y: {y}, W: {width}, H: {height}");

            // 3. UI 프리팹 동적 생성 및 배치
            if (boxPrefab != null)
            {
                GameObject uiInstance = Instantiate(boxPrefab, arUiCanvas.transform);
                RectTransform rectTransform = uiInstance.GetComponent<RectTransform>();

                if (rectTransform != null)
                {
                    rectTransform.anchoredPosition = new Vector2(x, y);
                    rectTransform.sizeDelta = new Vector2(width, height);
                }

                // 4. 가변 데이터(식물 이름, 신뢰도 등) 동적 바인딩
                TextMeshProUGUI[] textComponents = uiInstance.GetComponentsInChildren<TextMeshProUGUI>();

                // 프리팹 내 텍스트 순서에 맞게 데이터 주입 (0: 이름, 1: 확률, 2: 말풍선 대사)
                if (textComponents.Length >= 2)
                {
                    textComponents[0].text = $"🙂 {plantName}";
                    textComponents[1].text = $"{(pred.confidence * 100f):F0}%";
                }

                if (textComponents.Length >= 3)
                {
                    textComponents[2].text = $"↑ 우와, {plantName}이다! 조금만 더 가까이 가볼까?";
                }

                m_ActiveInstantiatedUI.Add(uiInstance);
            }
        }
    }

    /// <summary>
    /// 가비지 컬렉션 부담을 최소화하며 기존 생성된 UI 자원을 해제
    /// </summary>
    private void ClearActiveUI()
    {
        for (int i = m_ActiveInstantiatedUI.Count - 1; i >= 0; i--)
        {
            if (m_ActiveInstantiatedUI[i] != null)
            {
                Destroy(m_ActiveInstantiatedUI[i]);
            }
        }
        m_ActiveInstantiatedUI.Clear();
    }

    private void OnDisable()
    {
        ClearActiveUI();
    }
}