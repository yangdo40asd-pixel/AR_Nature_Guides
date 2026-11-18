# YOLO 사진 검출 시각화

실행 모델과 같은 ONNX 및 전처리로 `fixtures/`의 사진을 평가합니다. 결과의 신뢰도와 검출 유무는 mAP나 전체 분류 정확도가 아닙니다. `compose_8x2.py`의 설명 점수는 과거 수동 입력이므로 최신 측정 결과표로 사용하지 마세요.

```powershell
python -m pip install -r Tools/ModelEvaluation/requirements.txt
python Tools/ModelEvaluation/run_yolo_scores.py
```

출력: `output/model-evaluation/`. 과거 결과는 [이력](../../docs/archive/model-previews/)에 보관합니다. 사진 원본·정답 주석과 학습 지표의 확보 상태는 [모델 문서](../../docs/ml/README.md)를 참고하세요.

주의: 이 과거 시각화 도구의 NMS IoU는0.45, 현재 앱 정책 기본값은0.5입니다. 원본 모델과 입력 전처리가 같아도 최종 박스 수는 달라질 수 있습니다. 이 차이는 문서에 기록하며 앱 정책을 바꾸지 않습니다.
