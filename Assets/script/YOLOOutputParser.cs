using UnityEngine;
using System.Collections.Generic;
using Unity.InferenceEngine; // Unity 6 규격 반영
using YOLOParsing;

public class YOLOOutputParser : MonoBehaviour
{
    [Header("YOLO 하이퍼파라미터")]
    [Range(0f, 1f)][SerializeField] private float confidenceThreshold = 0.35f;

    /// <summary>
    /// Inference Engine의 출력 텐서를 파싱하여 정제된 예측 박스 리스트를 반환 (정확성 중심 설계)
    /// </summary>
    public List<BoundingBoxPrediction> ParseOutputs(Tensor<float> outputTensor) // TensorFloat에서 Tensor<float>로 정정
    {
        List<BoundingBoxPrediction> predictions = new List<BoundingBoxPrediction>();

        if (outputTensor == null) return predictions;

        // detect: [1, 4+nc, 8400] (best.onnx=9, yolov8n=84)
        // seg:    [1, 4+nc+32, 8400] (yolov8n-seg=116)
        int channels = outputTensor.shape[1];
        int boxes = outputTensor.shape[2];
        int classEnd = channels > 84 ? channels - 32 : channels;

        float[] outputArray = outputTensor.DownloadToArray();

        for (int i = 0; i < boxes; i++)
        {
            float maxClassScore = 0f;
            int bestClassIndex = -1;

            for (int c = 4; c < classEnd; c++)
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

            if (maxClassScore < confidenceThreshold || bestClassIndex == -1) continue;

            float cx = outputArray[0 * boxes + i];
            float cy = outputArray[1 * boxes + i];
            float w = outputArray[2 * boxes + i];
            float h = outputArray[3 * boxes + i];

            Rect rect = new Rect(cx - w / 2f, cy - h / 2f, w, h);

            float[] maskWeights = new float[32];
            if (channels > 84)
            {
                for (int m = 0; m < 32; m++)
                {
                    int index = (channels - 32 + m) * boxes + i;
                    if (index < outputArray.Length)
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

        // The deployed best.onnx exports raw [1,9,8400] proposals, without a graph NMS node.
        return NatureDetectionPolicy.Suppress(predictions);
    }
}
