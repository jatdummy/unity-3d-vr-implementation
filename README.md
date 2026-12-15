# unity-3d-vr-implementation

* Unity 3D 가상현실 구현 수업을 하면서 수업내용, 실습 등을 정리하였다.
* [학습내용 정리 Velog](https://velog.io/@ewq44/posts)

## Unity 3D 가상현실 구현

- **[2026-12-04] VR 프로젝트 세팅**
  - OpenXR, XR Interaction Toolkit 설치
  - `VrPractice` / SampleScene

- **[2026-12-07] XR Origin**
  - XR Origin 직접 구성(카메라, 양손 컨트롤러), XR Origin (XR Rig) 프리팹 배치
  - `VrPractice` / SampleScene

- **[2026-12-08] Interactor와 Interactable**
  - XR Simple Interactable의 Hover / Select 이벤트로 과녁 색 변경
  - Poke Filter로 누르는 버튼을 만들어 램프 켜기
  - `VrPractice` / ShootingRange
 
- **[2026-12-09] Grab, Socket, Locomotion, UI**
  - Grab Interactable과 Socket Interactor로 물건을 잡아 꽂기
  - Teleportation Area / Anchor로 이동
  - World Space Canvas UI(버튼, 슬라이더, HUD)와 XR UI Input Module
  - `VrPractice` / Greb
 
## Floon (VR 프로젝트)
 
* 명일방주: 엔드필드의 부유식 회수기 퍼즐을 참조하여 VR로 옮긴 풍선 균형 퍼즐 게임
* 양옆의 숫자 풍선을 5×5 판의 열린 칸에 꽂아 부력 합계와 가로·세로 균형을 맞추면, 화물이 떠오르며 회수되고 다음 스테이지로 넘어간다
* Unity 6000.3.9f1 · XR Interaction Toolkit 3.3.2 · Meta Quest 3 (Meta Horizon Link, PC VR)
