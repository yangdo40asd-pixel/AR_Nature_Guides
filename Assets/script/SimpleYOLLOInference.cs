using UnityEngine;
using Unity.InferenceEngine;
using System.Collections.Generic;
using YOLOParsing;

public class SimpleYOLLOInference : MonoBehaviour
{
    [Header("Inference Engine Model")]
    [SerializeField] private ModelAsset modelAsset;

    [Header("Linked Components")]
    [SerializeField] private YOLOOutputParser outputParser;
    [SerializeField] private YOLOVisualizer visualizer; // [1.6단계 연동] 시각화 컴포넌트 필드 추가

    private Model m_RuntimeModel;
    private Worker m_Worker;

    void Start()
    {
        InitializeEngine();

        // 런타임 에러 방지를 위한 컴포넌트 자동 탐색 예외 처리
        if (outputParser == null) outputParser = GetComponent<YOLOOutputParser>();
        if (visualizer == null) visualizer = GetComponent<YOLOVisualizer>();
    }

    private void InitializeEngine()
    {
        if (modelAsset == null)
        {
            Debug.LogError("[SimpleYOLLOInference] ModelAsset이 Inspector에 지정되지 않았습니다.");
            return;
        }

        try
        {
            m_RuntimeModel = ModelLoader.Load(modelAsset);
            m_Worker = new Worker(m_RuntimeModel, BackendType.GPUCompute);
            Debug.Log("[SimpleYOLLOInference] Inference Engine 워커가 성공적으로 초기화되었습니다.");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[SimpleYOLLOInference] 초기화 중 오류 발생: {e.Message}");
        }
    }

    /// <summary>
    /// AR 카메라 프레임 취득 -> 추론 -> 파싱 -> 화면 증강 표시까지 일련의 파이프라인 제어
    /// </summary>
    public void ExecuteInference(Texture2D cameraTexture)
    {
        if (cameraTexture == null || m_Worker == null) return;

        // 최신 입력 텍스트 레퍼런스 캐싱
        PlantContext.LastTextureReference = cameraTexture;

        try
        {
            TextureTransform transform = new TextureTransform()
                .SetTensorLayout(TensorLayout.NCHW);

            using Tensor<float> inputTensor = TextureConverter.ToTensor(cameraTexture, transform);

            m_Worker.Schedule(inputTensor);

            Tensor<float> outputTensor = m_Worker.PeekOutput() as Tensor<float>;

            if (outputTensor != null && outputParser != null)
            {
                // 1.5단계: 텐서에서 기하학 좌표 및 신뢰도 파싱
                List<BoundingBoxPrediction> results = outputParser.ParseOutputs(outputTensor);

                // 1.6단계: 파싱된 결과를 시각화 컴포넌트로 즉시 이관하여 렌더링 요청
                if (visualizer != null)
                {
                    visualizer.UpdateARVisuals(results);
                }
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[SimpleYOLLOInference] 통합 파이프라인 구동 중 오류 발생: {e.Message}");
        }
    }

    private void OnDestroy()
    {
        if (m_Worker != null)
        {
            m_Worker.Dispose();
            Debug.Log("[SimpleYOLLOInference] Inference Engine 자원이 안전하게 해제되었습니다.");
        }
    }
}