using UnityEngine;
using UnityEngine.UI;

public class GalleryManager : MonoBehaviour
{
    private void Start()
    {
        // 버튼 컴포넌트를 가져와 클릭 이벤트 연결
        Button btn = GetComponent<Button>();
        if (btn != null)
        {
            btn.onClick.AddListener(OnGalleryButtonClick);
        }
    }

    private void OnGalleryButtonClick()
    {
        Debug.Log("[Gallery] 앨범 열기 버튼 클릭됨");
        OpenMobileGallery();
    }

    private void OpenMobileGallery()
    {
#if UNITY_EDITOR
        Debug.Log("[Gallery] 유니티 에디터 환경에서는 앨범을 열 수 없습니다.");
#elif UNITY_ANDROID
        // NativeGallery API를 사용하여 스마트폰 이미지 선택 창 호출
        NativeGallery.Permission permission = NativeGallery.GetImageFromGallery((path) =>
        {
            if (path != null)
            {
                Debug.Log($"[Gallery] 이미지 경로 수신 완료: {path}");
                
                // 선택한 이미지 경로로부터 Texture2D 로드 (모바일 메모리 최적화를 위해 최대 해상도 1024 제한)
                Texture2D pickedTexture = NativeGallery.LoadImageAtPath(path, 1024);
                
                if (pickedTexture != null)
                {
                    Debug.Log($"[Gallery] 텍스처 변환 성공: {pickedTexture.width}x{pickedTexture.height}");
                    
                    // 추출된 이미지를 비전 AI 파이프라인으로 전달
                    SendImageToAI(pickedTexture);
                }
                else
                {
                    Debug.LogError("[Gallery] 이미지 파일의 텍스처 변환에 실패했습니다.");
                }
            }
            else
            {
                Debug.Log("[Gallery] 이미지 선택이 취소되었습니다.");
            }
        }, "분석할 식물 사진 선택", "image/*");

        Debug.Log($"[Gallery] 안드로이드 권한 요청 및 실행 상태: {permission}");
#endif
    }

    private void SendImageToAI(Texture2D texture)
    {
        // 씬 내에 가동 중인 SimpleYOLLOInference 컴포넌트 탐색 (L이 두 개 들어간 스펠링 적용)
        SimpleYOLLOInference yoloEngine = FindObjectOfType<SimpleYOLLOInference>();

        if (yoloEngine != null)
        {
            Debug.Log("[Gallery] SimpleYOLLOInference 엔진을 발견했습니다. 이미지 분석을 요청합니다.");

            // 검증된 ExecuteInference 함수 호출을 통해 이미지 데이터 주입
            yoloEngine.ExecuteInference(texture);
        }
        else
        {
            Debug.LogError("[Gallery] 씬 내에서 SimpleYOLLOInference 컴포넌트를 찾을 수 없습니다.");
        }
    }
}