# 저장소 이동 검증

Python 표준 라이브러리만 사용합니다. 앱·네트워크·Unity를 실행하거나 로컬 API 설정을 읽지 않습니다.

```powershell
python Tools/RepositoryChecks/verify_repository.py --report output/verification/repository.json
```

에셋 GUID, Resources 경로, 현재 문서 링크와 검사 프로젝트 연결을 확인합니다. 씬·폰트·ProjectSettings의 초기 해시와 다른 파일은 `protectedBaselineDifferences`에 기록합니다. 초기 상태의 보존을 엄격히 확인할 때는 `--strict-baseline`을 붙이세요. 기능 검증은 CodeOnlyChecks와 실제 기기에서 수행합니다.
