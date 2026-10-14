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
    public bool IsReady => m_Worker != null && outputParser != null && visualizer != null;

    System.Collections.IEnumerator Start()
    {
        // Let the title render once before synchronous model allocation.
        yield return null;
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
            BackendType backend = Application.isMobilePlatform ? BackendType.CPU : BackendType.GPUCompute;
            m_Worker = new Worker(m_RuntimeModel, backend);
            Debug.Log($"[SimpleYOLLOInference] Inference Engine 워커 초기화 완료 ({backend}).");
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
        ObservationSession.Current.Begin(GalleryManager.Instance != null && GalleryManager.Instance.IsViewingGallery
            ? ObservationSource.Gallery : ObservationSource.Camera);
        ARPlacementController.Instance?.ResetPlacement();
        CharacterChatController.Instance?.Clear();
        if (cameraTexture == null || !IsReady)
        {
            ObservationSession.Current.Fail("분석 준비가 되지 않았어요. 잠시 후 다시 찍어 주세요.", true);
            CharacterDirector.Instance?.HandleLocalError("분석 준비가 되지 않았어. 잠시 후 다시 찍어줄래?");
            return;
        }

        // 최신 입력 텍스트 레퍼런스 캐싱
        PlantContext.LastTextureReference = cameraTexture;

        try
        {
            const int inputSize = 640;
            TextureTransform transform = new TextureTransform()
                .SetTensorLayout(TensorLayout.NCHW);

            using Tensor<float> inputTensor = new Tensor<float>(new TensorShape(1, 3, inputSize, inputSize));
            TextureConverter.ToTensor(cameraTexture, inputTensor, transform);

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
                else ObservationSession.Current.Fail("인식 결과 화면을 준비하지 못했어요. 다시 시작해 주세요.", true);

                // [디버그 피드백 추가] 갤러리 이미지 분석 결과 UI 출력
                if (UIManager.Instance != null && GalleryManager.Instance != null && GalleryManager.Instance.IsViewingGallery)
                {
                    if (results.Count == 0)
                        UIManager.Instance.UpdateListeningText("<color=#FFFF00>YOLO 분석 완료:\n화면에서 식물을 찾지 못했습니다.</color>");
                    else
                        UIManager.Instance.UpdateListeningText($"<color=#00FF00>YOLO 분석 완료:\n{results.Count}개의 식물을 찾았습니다!</color>");
                }
            }
            else
            {
                ObservationSession.Current.Fail("분석 결과를 읽지 못했어요. 다시 찍어 주세요.", true);
            }
        }
        catch (System.Exception e)
        {
            ObservationSession.Current.Fail("사진 분석 중 문제가 생겼어요. 다시 찍어 주세요.", true);
            string errorMsg = e.Message;
            Debug.LogError($"[SimpleYOLLOInference] 통합 파이프라인 구동 중 오류 발생: {errorMsg}");
            CharacterDirector.Instance?.HandleLocalError("사진 분석 중 문제가 생겼어. 다시 찍어줄래?");
            
            // [에러 피드백 추가] 오류 시 UI에 직접 에러 문구 표시
            if (UIManager.Instance != null)
            {
                UIManager.Instance.UpdateListeningText($"<color=#FF0000>YOLO 분석 에러:\n{errorMsg}</color>");
            }
        }
    }

    /// <summary>
    /// 벤치마크용: 시각화 없이 추론 결과만 반환한다.
    /// </summary>
    public List<BoundingBoxPrediction> RunInferenceForBenchmark(Texture2D cameraTexture)
    {
        if (cameraTexture == null || m_Worker == null || outputParser == null)
            return new List<BoundingBoxPrediction>();

        try
        {
            const int inputSize = 640;
            TextureTransform transform = new TextureTransform().SetTensorLayout(TensorLayout.NCHW);

            using Tensor<float> inputTensor = new Tensor<float>(new TensorShape(1, 3, inputSize, inputSize));
            TextureConverter.ToTensor(cameraTexture, inputTensor, transform);

            m_Worker.Schedule(inputTensor);
            Tensor<float> outputTensor = m_Worker.PeekOutput() as Tensor<float>;

            if (outputTensor == null)
                return new List<BoundingBoxPrediction>();

            return outputParser.ParseOutputs(outputTensor);
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[SimpleYOLLOInference] 벤치마크 추론 오류: {e.Message}");
            return new List<BoundingBoxPrediction>();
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
