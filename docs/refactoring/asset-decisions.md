# 에셋 분류 결정 — 2026-11-17

- 실제 씬이 참조하는 모델은 `Assets/Models/Detection/best.onnx`로 옮기며 원래 GUID를 보존했다. 루트 동일 사본은 로컬 output/archive/duplicates에 보관하고 소스 중복 추적을 없앴다. 모든 ONNX를 앞으로 LFS 대상으로 관리하며 과거 이력을 재작성하지 않는다.
- `yolov8n.onnx`는 다른 모델이며 복구 씬만 참조했다. 복구 씬과 메타를 함께 docs/archive/unity-recovery로 보관했다.
- Figma UI 자산은 Art/UI, 일반 폰트는 Art/Fonts/Maplestory로 이동했다. 양쪽 SDF 폰트 참조가 확인돼 폰트를 합치거나 지우지 않았다.
- Resources 안 24개 공개 자산 경로는 전부 유지했다. 3D Flower/rose는 문자열 로딩이 있으므로 실행용 Resources 사본을 보존했다. 직접 참조가 없고 Resources 밖에 있던 모델 원본·텍스처 사본은 docs/archive/source-assets에 보관했다.
- TMP 예제에는 외부 GUID 참조가 없었고 앱 코드에서 TMPro.Examples를 사용하지 않았다. 예제와 튜토리얼·Readme를 앱 Assets 밖에 보관하고 TMP 필수 Resources·폰트·설정은 유지했다. 보관한 예제 C#은 앱에 컴파일하지 않는다.
- 루트 프리팹 2개는 기존 GUID를 유지해 Prefabs로 모았다. 씬 연결·이벤트·파일명은 바꾸지 않았다.
- TeacherProfilePanelManager, FlowerARDisplayManager, FlutterBridge는 기존 코드·장면의 호환 가능성이 있어 그대로 유지한다. 특히 모델 토글·기존 UI 진입점과 씬 직렬화 컴포넌트가 섞여 있어 이번 정리만으로 삭제하지 않는다. Flutter의 실제 송신은 구현되지 않은 예시다.

직렬화 GUID 관계는 [조사 결과](asset-dependencies.json), 경로 대응은 [이동 목록](file-moves.json), 보존 확인은 Tools/RepositoryChecks로 확인한다. 정적 참조 조사와 컴파일은 실제 Unity 임포트·화면 재생 검증을 대신하지 않는다.
