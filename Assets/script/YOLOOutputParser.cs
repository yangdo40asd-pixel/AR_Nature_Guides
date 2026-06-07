using UnityEngine;
using System.Collections.Generic;
using Unity.InferenceEngine; // Unity 6 규격 반영
using YOLOParsing;

public class YOLOOutputParser : MonoBehaviour
{
    [Header("YOLO 하이퍼파라미터")]
    [Range(0f, 1f)][SerializeField] private float confidenceThreshold = 0.5f;

    /// <summary>
    /// Inference Engine의 출력 텐서를 파싱하여 정제된 예측 박스 리스트를 반환 (정확성 중심 설계)
    /// </summary>
    public List<BoundingBoxPrediction> ParseOutputs(Tensor<float> outputTensor) // TensorFloat에서 Tensor<float>로 정정
    {
        List<BoundingBoxPrediction> predictions = new List<BoundingBoxPrediction>();

        if (outputTensor == null) return predictions;

        // YOLOv8n-seg의 표준 출력 규격 [1, 116, 8400] 검증
        int channels = outputTensor.shape[1]; // 116 (좌표4 + 클래스80 + 마스크32)
        int boxes = outputTensor.shape[2];    // 8400 (앵커 박스 개수)

        // Unity 6 정식 API: 백엔드 메모리 데이터를 안전하게 float 배열로 다운로드
        float[] outputArray = outputTensor.DownloadToArray();

        for (int i = 0; i < boxes; i++)
        {
            float maxClassScore = 0f;
            int bestClassIndex = -1;

            // 1. 식물 종 식별을 위한 클래스 스코어 정밀 탐색 (인덱스 바운더리 체크 예외처리 적용)
            for (int c = 4; c < channels - 32; c++)
            {
                int index = c * boxes + i;
                if (index >= outputArray.Length) continue;

                float score = outputArray[index];
                if (score > maxClassScore)
                {
                    maxClassScore = score;
                    bestClassIndex = c - 4;
                }
            }

            // 확률 기준 미달 시 정확성을 위해 리스트에서 배제
            if (maxClassScore < confidenceThreshold || bestClassIndex == -1) continue;

            // 2. 바운딩 박스 기하학적 중심 좌표 및 크기 복원
            float cx = outputArray[0 * boxes + i];
            float cy = outputArray[1 * boxes + i];
            float w = outputArray[2 * boxes + i];
            float h = outputArray[3 * boxes + i];

            Rect rect = new Rect(cx - w / 2f, cy - h / 2f, w, h);

            // 3. 인스턴스 분할용 32개 마스크 계수 추출
            float[] maskWeights = new float[32];
            for (int m = 0; m < 32; m++)
            {
                int maskChannelIndex = (channels - 32 + m);
                int index = maskChannelIndex * boxes + i;

                if (index < outputArray.Length)
                {
                    maskWeights[m] = outputArray[index];
                }
            }

            // 4. 안전하게 정제된 데이터 패킹
            BoundingBoxPrediction prediction = new BoundingBoxPrediction
            {
                classIndex = bestClassIndex,
                confidence = maxClassScore,
                rect = rect,
                maskWeights = maskWeights
            };

            predictions.Add(prediction);
        }

        return predictions;
    }
}