# 과거 발표자료 생성 도구

앱 실행에 필요한 도구가 아닙니다. 이전 발표 내용의 재생성용이므로 생성 결과를 최신 기능 설명으로 간주하지 마세요. 보관 PPT는 [발표 이력](../../docs/archive/presentations/)에 있으며 기존 파일은 덮어쓰지 않습니다.

저장소 루트에서 실행:

```powershell
npm ci --prefix Tools/Presentations
node Tools/Presentations/generate_pptx.js
python -m pip install -r Tools/Presentations/requirements.txt
python Tools/Presentations/build_presentation_v3.py
```

출력은 `output/presentations/`, 소스 사진은 도구의 `assets/`와 앱의 실행 자산에서 찾습니다. Python의 `build_presentation.py`는 v2, `update_presentation_v4.py`는 보관된 초기 PPT를 읽어 v4 사본을 만듭니다. 폰트·실제 슬라이드 모양의 검증은 별도이며 이번 저장소 정리에서는 슬라이드를 재생성하지 않습니다.
