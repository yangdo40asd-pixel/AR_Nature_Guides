using UnityEngine;

namespace YOLOParsing
{
    /// <summary>
    /// YOLOv8n-seg 추론 결과 중 단일 객체의 식별 정보를 정밀하게 저장하는 구조체
    /// </summary>
    public struct BoundingBoxPrediction
    {
        public int classIndex;        // 식물 종 인덱스 (0: 진달래, 1: 개나리 등)
        public float confidence;     // 인식 신뢰도 (0.0 ~ 1.0)
        public Rect rect;            // 2D 스크린 좌표계 기준 [X, Y, Width, Height]
        public float[] maskWeights;  // Segmentation 마스크 복원을 위한 32개 계수 배열
    }
}