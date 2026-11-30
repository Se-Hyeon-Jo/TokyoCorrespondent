# 도쿄 특파원 (TokyoCorrespondent)

팀 유메와 민승이 · 일미기 프로젝트. Unity 6000.6.10f1.

## 처음 받았을 때
1. Git LFS가 필요하다: `git lfs install --local` 후 `git lfs pull`
2. Unity로 연다.
3. 장면은 저장소에 없다. 코드로 다시 만든다. 메뉴 **Tokyo/인터뷰 장면 다시 만들기**, **Tokyo/신오쿠보 장면 만들기**
   (또는 **Tokyo/맥용으로 빌드** 가 둘 다 만들고 빌드한다)

## 저장소에 없는 것과 출처
| 폴더 | 내용 | 다시 얻는 법 |
|---|---|---|
| `Tools/RocketboxAnimations/` | Microsoft Rocketbox 동작 원본 1.4GB (MIT) | github.com/microsoft/Microsoft-Rocketbox. 쓰는 동작은 이미 `Assets/ThirdParty/` 에 있다 |
| `Tools/BandaiNamco/bvh/`, `fbx/` | Bandai Namco Research Motion Dataset 1 (CC BY-NC 4.0) | `Tools/BandaiNamco/list.txt` 의 파일을 받아 `convert.py` 로 변환. 변환 결과는 `Assets/ThirdParty/BandaiNamco/` 에 있다 |
| `Tools/mpfb/tex/`, `suit_backup/` | MPFB 군중 옷 원본 이미지와 손대기 전 백업 | MPFB(Blender)에서 `mk.py`·`crowd.py`·`ex.py` 로 다시 뽑는다 |
| `Assets/Scenes/*.unity`, `Assets/Settings/*3D/` | 코드로 만드는 장면과 장면 데이터 | 위 Tokyo 메뉴 |
| `Assets/ThirdParty/Rocketbox/Avatars/…/Business_Male_07/`, `Business_Male_02/Textures/` | 게임에서 쓰지 않는 Rocketbox 모델·텍스처 (분위기 시안 메뉴에서만 씀) | Microsoft Rocketbox 저장소 |

## 출처 표시
- Microsoft Rocketbox (MIT)
- Bandai Namco Research Motion Dataset (CC BY-NC 4.0) — 비상업
- MakeHuman / MPFB 에셋 (CC0)
