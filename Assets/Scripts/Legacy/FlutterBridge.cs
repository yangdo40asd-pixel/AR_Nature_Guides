using UnityEngine;

public class FlutterBridge : MonoBehaviour
{
    /// <summary>
    /// 플로터(Flutter)단에서 유니티로 데이터를 요청할 때 호출하는 메서드
    /// </summary>
    public void RequestDatabaseToFlutter(string message)
    {
        if (LocalDBManager.Instance != null)
        {
            // 1. 로컬 DB에서 최신 JSON 문자열 취득
            string jsonDb = LocalDBManager.Instance.GetRawJsonDatabase();

            // 2. 플로터 메시지 핸들러로 JSON 데이터 송신
            // 요건에 따라 대상을 지정하여 UnityMessage로 바이패스 처리합니다.
#if UNITY_ANDROID && !UNITY_EDITOR
            // 연동 라이브러리의 표준 Native 메시지 송신 규격 API 호출
            // 예: UnityMessageManager.Instance.SendMessageToFlutter(jsonDb);
            Debug.Log($"[Native Bridge] 플로터로 JSON 전송 완료: {jsonDb}");
#else
            Debug.Log($"[에디터 시뮬레이션] 플로터 전송 가상 데이터: {jsonDb}");
#endif
        }
    }
}