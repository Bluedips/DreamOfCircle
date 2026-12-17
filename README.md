> **AI 활용 고지 · AI Disclosure**
>
> 이 프로젝트는 개발자가 게임의 콘셉트와 방향을 정하고, OpenAI Codex를 활용해 게임 코드와 도트 그래픽을 구현하고 밸런스를 조정했습니다. 문서 작성에도 Codex를 사용했습니다.
>
> The developer set the game's concept and creative direction and used OpenAI Codex to implement the gameplay and pixel art, tune the game balance, and write the documentation.

# 각의 탑 · Dream of Circle

각이 많을수록 신분이 높은 탑에서, 각이 하나도 없는 원은 가장 낮은 곳에서 태어났다. 그런데 위층으로 올라갈수록 왕의 초상화에서 모서리가 사라진다. 탑 꼭대기의 왕은 어떤 모습일까?

**각의 탑**은 연필과 자, 컴퍼스로 싸우는 2D 탄막 로그라이크입니다. 매번 달라지는 다섯 층을 탐험하고, 문구류를 조합해 각 층의 수장을 돌파하세요.

![4층 정육각형 수장이 여섯 면의 보호막 안에서 전방위 탄막을 발사하는 모습](docs/images/shield.png)

[Windows 다운로드](#windows-다운로드) · [조작법](#조작법) · [Unity에서 실행하기](#unity에서-실행하기) · [아이템 30종](docs/guide.md#아이템-목록) · [보스 공략](docs/guide.md#층별-보스-패턴)

## Windows 다운로드

Windows 64비트에서는 Unity를 설치하지 않고도 플레이할 수 있습니다.

1. [GitHub Releases](https://github.com/Bluedips/DreamOfCircle/releases)의 **Assets**에서 `DreamOfCircle.zip`을 내려받습니다. GitHub가 자동으로 제공하는 `Source code (zip)`은 개발용 소스입니다.
2. ZIP 파일 전체를 한 폴더에 압축 해제합니다. `DreamOfCircle_Data` 폴더와 DLL 파일은 실행 파일과 함께 두세요.
3. `DreamOfCircle.exe`를 실행하고 타이틀 화면에서 **Enter**를 누릅니다.

**Windows download** · On 64-bit Windows, download `DreamOfCircle.zip` under **Assets** on [GitHub Releases](https://github.com/Bluedips/DreamOfCircle/releases). Extract the entire archive and run `DreamOfCircle.exe`. Press **Enter** to start. No Unity installation is required.

## 한 번의 등반

| 탑의 입구 | 2층 사각의 회랑 |
|:---:|:---:|
| ![다각형이 원에 가까워지는 타이틀 화면](docs/images/title.png) | ![컴퍼스로 일반 다각형과 곡선이 섞인 돌연변이를 상대하는 전투](docs/images/battle.png) |

1. **길을 찾으세요.** 층마다 10~15개의 방이 새로 연결됩니다. 적을 모두 처치하면 문이 열리고 미니맵에 인접한 방이 나타납니다. 한 번 비운 방은 다시 지나가도 안전합니다.
2. **무기와 아이템을 조합하세요.** 층마다 보상방과 상점이 하나씩 있습니다. 보상방에서 세 아이템 중 하나를 고르고, 모아 둔 돈으로 상점에서 부족한 능력을 보완하세요.
3. **수장의 패턴을 읽으세요.** 체력이 절반으로 떨어지면 공격이 달라집니다. 4층 수장이 중앙에서 탄막을 쏟아낼 때는 본체를 둘러싼 여섯 면을 하나씩 깨야 합니다.
4. **다음 층으로 올라가세요.** 수장을 쓰러뜨린 뒤 남은 방을 더 탐험할 수도 있습니다. 쓰러지면 장비와 아이템이 초기화되고 새로운 지도로 다시 시작합니다.

## 문구류로 만드는 전투 스타일

| 무기 | 공격 방식 | 재장전 전 공격 횟수 |
|---|---|---:|
| 연필 | 한 발씩 직선으로 발사합니다. 쏠 때마다 짧아지고 다 닳으면 새 연필을 꺼냅니다. | 12회 |
| 자 | 사거리가 짧은 대신 넓은 범위에 기본 피해의 3배를 줍니다. | 6회 |
| 컴퍼스 | 한 번에 세 방향으로 탄을 펼칩니다. | 8회 |

**컴퍼스에 황동 펜촉과 먹지를 더하면 한 번에 8발**이 나갑니다. 기본 3발에 펜촉이 1발을 더하고 먹지가 그 수를 두 배로 늘립니다. 대신 이동 속도와 한 발당 피해가 줄어듭니다. 여기에 자석 클립을 더하면 퍼져 나간 탄이 적을 향해 휘어집니다.

| 보상방 · 세 가지 중 하나를 선택 | 상점 · 돈이 허락하는 만큼 구매 |
|:---:|:---:|
| ![화약 잉크, 마지막 심, 두꺼운 노트 중 마지막 심의 효과를 확인하는 장면](docs/images/reward.png) | ![패시브 세 개와 회복 잉크, 폭탄, 갑옷을 판매하는 상점](docs/images/shop.png) |

## 조작법

| 입력 | 동작 |
|---|---|
| Enter | 시작 또는 재도전 |
| W A S D | 이동 |
| 마우스 이동 / 왼쪽 버튼 | 조준 / 누르고 있으면 연속 공격 |
| 마우스 오른쪽 버튼 | 이동 방향으로 구르기. 멈춰 있으면 커서 방향으로 구릅니다. |
| R | 미리 재장전. 잔량이 바닥나면 자동으로 재장전합니다. |
| E | 문 이동, 아이템 획득, 구매, 무기 교환 |
| 1 / 2 / 3 | 회복 잉크 / 폭탄 / 강화 잉크 |
| Esc / ← → | 일시 정지 및 보유 아이템 확인 / 목록 페이지 전환 |

<details>
<summary>5층 보스 미리 보기 · 스포일러</summary>

![지우개를 든 말소왕이 원의 위치에 존재 말소를 예고하는 화면](docs/images/king.png)

말소왕이 **존재 말소**를 준비하면 발밑에 붉은 원이 생깁니다. 보라색 고리가 중앙에 닿기 전에 벗어나거나 발동 순간에 맞춰 구르세요. 맞으면 하트 두 칸에 해당하는 피해를 받습니다.

</details>

## Unity에서 실행하기

1. 저장소를 내려받고 Unity Hub에서 [My project](My%20project) 폴더를 엽니다.
2. 프로젝트에 지정된 [Unity 6000.6.12f1](My%20project/ProjectSettings/ProjectVersion.txt)로 열고 패키지 설치가 끝날 때까지 기다립니다.
3. [SampleScene.unity](My%20project/Assets/Scenes/SampleScene.unity)를 열고 **Play**를 누릅니다. Game 뷰에서 **Enter**를 누르면 등반이 시작됩니다.

게임 화면은 씬을 재생할 때 생성됩니다. 이 문서의 이미지는 Unity 에디터에서 각 장면의 게임 상태를 설정한 뒤 Game 뷰를 캡처한 것입니다.

## 코드 둘러보기

| 영역 | 주요 파일 |
|---|---|
| 게임 진행, 입력, 도트 렌더링 | [CircleTower.cs](My%20project/Assets/CircleTower.cs) |
| 방 생성과 연결, 상점과 보상 | [TowerFloor.cs](My%20project/Assets/TowerFloor.cs) |
| 아이템 조합과 무기 재장전 | [InkCollection.cs](My%20project/Assets/InkCollection.cs) · [WeaponLoad.cs](My%20project/Assets/WeaponLoad.cs) |
| 보스 공격과 육각 보호막 | [BossPatterns.cs](My%20project/Assets/BossPatterns.cs) · [HexShield.cs](My%20project/Assets/HexShield.cs) |
| 플레이어와 몬스터 밸런스 | [TowerBalance.cs](My%20project/Assets/TowerBalance.cs) · [몬스터별 설정](My%20project/Assets/Resources/Monsters) |

세부 수치와 Inspector 설정은 [플레이 가이드와 개발 참고 자료](docs/guide.md)에 정리했습니다.

## 엔진 및 서드파티 고지 · Third-party notices

이 게임은 Unity 6000.6.12f1로 제작했습니다. Unity 런타임에는 [Unity 소프트웨어 약관](https://unity.com/legal/editor-terms-of-service/software)이 적용됩니다. Unity 패키지, Mono, Newtonsoft.Json, Microsoft 런타임 등의 고지는 [THIRD_PARTY_NOTICES.txt](THIRD_PARTY_NOTICES.txt)에서 확인할 수 있습니다. Windows 배포 ZIP에도 실행 파일과 같은 위치에 고지문을 포함합니다.

The Windows release includes [third-party notices](THIRD_PARTY_NOTICES.txt) alongside the executable. Each license applies to its respective component.
