[![전지 하나마다 출력에 10을 더하고 효율 1당 출력을 1%씩 높이는 Stat Graph 화면입니다.](docs/src/assets/stat-graph-power.png)](https://shlifedev.github.io/Lum-StatSystem/demo/?lang=ko)

# Lumera StatSystem

**[웹 데모 열기](https://shlifedev.github.io/Lum-StatSystem/demo/?lang=ko)** · [English](README.md) · [한국어 문서](https://shlifedev.github.io/Lum-StatSystem/ko/)

## 개요

Lumera StatSystem은 Unity와 .NET에서 쓰는 C# 스탯 라이브러리입니다. 스탯끼리 어떻게 영향을 주는지 `StatRegistry<TValue>`에 한 번 정해 두고, 캐릭터나 아이템마다 `StatCollection<TValue>`을 만들어 각자의 기본값과 수정자를 관리합니다.

[숫자 타입 선택](https://shlifedev.github.io/Lum-StatSystem/ko/guides/numbers/)에서 정수와 실수로 같은 수식을 계산해 보세요. 한 레지스트리는 `int`, `float`, `double` 중 한 타입을 사용합니다.

위 그래프에서 출력(**Power**)의 기본값은 50입니다. 전지(**Cells**) 하나마다 10을 더하고, 효율(**Efficiency**)이 20이므로 합계에 20%를 더합니다.

웹 데모에서 **Cells**를 4에서 5로 바꿔 보세요. **Power**가 108에서 120으로, **Range**가 72에서 80으로 바뀝니다. **G**를 누르면 성장 곡선과 한계 효율을 볼 수 있습니다. 계산은 브라우저에서 같은 C# 런타임으로 실행됩니다.

## 설치

### Unity 7000.0 이상

1. **Window > Package Manager**를 엽니다.
2. **+ > Install package from git URL**을 선택하고 아래 주소를 입력합니다.

```text
https://github.com/shlifedev/Lum-StatSystem.git?path=/src
```

로컬에 받아 둔 저장소를 쓰려면 **Install package from disk**를 고르고 [src/package.json](src/package.json)을 선택합니다. 스크립트가 어셈블리 정의(`.asmdef`) 안에 있으면 참조 목록에 `Lumera.Stats`를 넣습니다.

#### Stat Graph 창 켜기(선택)

현재 플랫폼의 **Project Settings > Player > Other Settings > Scripting Define Symbols**에 `LUMERA_STATS_EDITOR`를 추가하고 **Apply**를 누릅니다. 재컴파일이 끝나면 **Tools > Lumera > Stat Graph**를 엽니다. 런타임만 쓸 때는 이 심볼이 필요 없습니다.

### .NET 10

저장소를 복제한 뒤 프로젝트에서 [Lumera.Stats.csproj](dotnet/Lumera.Stats/Lumera.Stats.csproj)를 참조합니다. 런타임은 Unity 패키지와 같은 C# 소스를 사용하며 `UnityEngine`에 의존하지 않습니다.

## 문서

[한국어 문서](https://shlifedev.github.io/Lum-StatSystem/ko/) · [English documentation](https://shlifedev.github.io/Lum-StatSystem/)

- [빠른 시작](https://shlifedev.github.io/Lum-StatSystem/ko/start/quick-start/) — 힘과 공격력을 연결하고 결과를 읽어 봅니다.
- [수정자](https://shlifedev.github.io/Lum-StatSystem/ko/guides/modifiers/) — 일곱 가지 연산이 어떤 순서로 적용되는지 살펴봅니다.
- [미리보기와 계산 내역](https://shlifedev.github.io/Lum-StatSystem/ko/guides/preview/) — 장비를 바꾸기 전에 결과를 미리 보고 최종값이 나온 과정을 따라갑니다.
- [Stat Graph](https://shlifedev.github.io/Lum-StatSystem/ko/guides/stat-graph/) — [내장 샘플](src/Editor/SampleStatGraphSource.cs)을 열어 보거나 프로젝트의 스탯을 연결합니다.
- [API 참조](https://shlifedev.github.io/Lum-StatSystem/ko/reference/api/) — 타입과 메서드, 매개변수를 찾아봅니다.
