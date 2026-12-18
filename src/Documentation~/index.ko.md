# Lumera StatSystem 사용법

[English](index.md)

레지스트리마다 `int`, `float`, `double` 중 하나를 선택한다. 정의, 수정자, 컬렉션과 `StatGraphData<TValue>`에 같은 타입을 사용한다. 실수형은 각 단계의 소수부를 유지한다.

## 정의와 인스턴스

`StatRegistry<int>.Register`로 각 `StatDef<int>`를 등록하고, 돌려받은 키로 `AddScaling`을 호출한다. 이름과 ID는 필수다. 분류는 임의 문자열이며 필수 스탯이나 지정된 분류는 없다. 기본값과 하한은 생략하면 0이다. 음수를 허용하려면 `MinValue`를 지정한다.

`Freeze()`는 의존 관계를 위상정렬하고 대상별 연동과 표시 순서를 저장한다. 순환이 있으면 실제 경로를 포함한 `InvalidDataException`이 발생한다. 동결 후에는 정의를 추가할 수 없다. `StatKey`는 생성한 레지스트리에서만 유효하다. 저장할 때는 ID를 사용하고 복원할 때는 `GetKey` 또는 `TryGetKey`로 다시 찾는다.

`StatCollection<int>`은 동결된 레지스트리를 받아 기본값으로 시작한다. 최초 조회에서 모든 스탯을 계산한다. `SetBase`나 `ApplyModifiers`로 입력을 바꾸면 다음 조회에서 위상 정렬 순서를 훑으며 표시된 스탯만 계산한다. 최종값이 달라질 때만 직접 연결된 대상에 변경을 표시한다. 입력이 그대로면 `Get`은 캐시를 읽는다. `GetBreakdown`은 필요할 때 캐시를 먼저 갱신한 뒤 요청한 스탯을 다시 계산해 입력값과 단계별 결과를 기록한다. 화면에는 `StatText.FormatBreakdown(detail, " · ")`을 사용할 수 있다.

`StatText.FormatAmount`와 `StatText.FormatBreakdown`은 기본적으로 영어 레이블을 사용한다. 세 번째 인자에 `StatTextLabels`를 전달하면 게임에 맞게 레이블을 바꿀 수 있다. 스탯과 분류의 이름은 프로젝트 데이터에서 가져온다.

## 연동과 연산

여러 스탯의 최종값을 한 번에 쓸 때는 `Freeze()` 전에 `registry.AddFormula(shots, (ammo, limit), static (count, cap) => Math.Min(count, cap))`처럼 등록한다. 람다는 튜플 순서대로 0을 포함한 입력값을 받는다. 대상마다 수식 하나를 등록할 수 있으며, 결과는 `Flat` 단계에서 더한다.

각 연동의 입력은 원본 스탯 최종값을 양수 단위 `Per`로 나눈 정수 몫과 `Amount`의 곱이다. 몫이 0이면 건너뛴다. 점감은 음수 몫도 건너뛴다. 같은 두 스탯 사이의 연동은 모두 계산에 포함한다.

| 연산 | 단위와 합성 방식 |
| --- | --- |
| `Flat` | 모든 고정값을 기본값에 더한다. |
| `Percent` | 합산한 비율을 적용한다. 20과 30은 1.5배다. |
| `Multiply` | 각 비율을 별도로 곱한다. 20과 30은 1.2 × 1.3배다. |
| `Diminishing` | 양수 입력마다 계수 k를 입력값의 100분의 1로 환산하고 직전 값에 `1 − exp(−Σk)`를 곱한다. 100에 20 두 개를 적용하면 32다. |
| `Override` | 연동을 먼저, 수정자를 나중에 적용한다. 같은 우선순위에서는 마지막으로 설정한 값이 남는다. |
| `Min`, `Max` | 가장 큰 하한과 가장 작은 상한을 적용한다. 정의 범위를 벗어날 수 없고 상하한이 충돌하면 상한을 우선한다. |

표의 위에서 아래 순서로 처리한다. 합산율, 곱연산, 점감은 각 단계를 마칠 때 0 방향으로 소수부를 버린다. 여러 출처의 덮어쓰기 순서를 고정하려면 레지스트리 생성자에 안정적인 출처 비교 함수를 전달한다. 비교 결과가 양수인 쪽이 우선한다.

## 수정자와 미리보기

같은 출처·스탯·연산은 하나의 수정자다. 같은 값을 다시 설정하면 그대로 유지한다. `Flat`, `Percent`, `Multiply`, `Diminishing`의 0은 해당 수정자를 제거한다. `Override`, `Min`, `Max`의 0은 유효한 값이다. `Diminishing`에 음수는 허용하지 않는다. `GetModifierAmount`는 미등록일 때 `null`을 반환한다.

`ApplyModifiers(changes, removeSource)`는 전체 입력을 검증한 뒤 지정한 출처를 먼저 제거하고 변경을 한 번에 적용한다. 제거만 하려면 첫 인자로 `ReadOnlySpan<StatModifier<int>>.Empty`를 전달한다. `CreatePreview(changes, removeSource)`는 기본값과 수정자 목록을 독립적으로 복사하고 같은 규칙으로 계산한다. 원본에는 영향을 주지 않는다.

## 프로젝트 데이터를 편집기에 연결하기

내장 그래프는 기본적으로 꺼져 있다. 직접 편집기를 구현할 때는 `LUMERA_STATS_EDITOR`를 정의하지 않고 `Lumera.Stats`만 참조한다.

1. **Project Settings > Player > Other Settings > Scripting Define Symbols**에서 현재 빌드 대상에 `LUMERA_STATS_EDITOR`를 추가하고 적용한다.
2. 재컴파일이 끝나면 **Tools > Lumera > Stat Graph**를 열고 왼쪽 상단에서 **Sample · Power System**을 선택한다.
3. **시뮬레이션**을 선택하고 **Cells**를 4에서 5로 바꾼 뒤 Enter를 누른다. **Power**는 108에서 120으로, **Range**는 72에서 80으로 올라간다.

프로젝트 공급자는 별도 Editor 전용 어셈블리에 둔다. `Lumera.Stats`와 `Lumera.Stats.Editor`를 참조하고 **Define Constraints**에 `LUMERA_STATS_EDITOR`를 추가한다. 심볼을 제거하면 그래프와 공급자가 함께 제외된다. 다른 편집기 도구는 별도 어셈블리에 둔다.

공개 무인자 생성자를 가진 `IStatGraphSource` 구현을 추가한다. Unity가 `TypeCache`로 찾는다. `Load()`에서 프로젝트가 사용하는 동결된 레지스트리를 반환한다.

```csharp
using Lumera.Stats;
using Lumera.Stats.Editor;

namespace Example.Editor;

public sealed class FlightStatsSource : IStatGraphSource
{
    public string Name => "비행 장치";

    public StatGraphData Load()
    {
        var registry = new StatRegistry<int>();
        StatKey mass = registry.Register(new StatDef<int> { Id = "mass", Name = "질량", DefaultValue = 20 });
        StatKey fuel = registry.Register(new StatDef<int> { Id = "fuel", Name = "연료 소모량", DefaultValue = 2 });
        registry.AddScaling(mass, fuel, 5, 1, EStatOperation.Flat);
        registry.Freeze();
        return new StatGraphData<int> { Registry = registry };
    }
}
```

- `Registry`는 동결되어 있어야 하며 스탯이 하나 이상 등록되어 있어야 한다. `BaseValues`는 ID별 시뮬레이션 초기값, `CategoryNames`는 분류별 표시 이름을 선택적으로 지정한다.
- 왼쪽 목록에서 스탯을 선택하면 **보기**에서는 직접 연결만 보인다. **시뮬레이션**에서는 간접 입력도 펼쳐져 입력 노드에서 기본값을 바꾸고 결과를 확인할 수 있다. 강조된 **입력**을 누르면 직접 연결만 남고, **출력**을 누르면 영향을 받는 스탯을 추적한다.
- 화살표 아이콘으로 가로·세로 배치를 바꾼다. **ID**를 누르면 수식에 스탯 ID가 표시되고 다시 누르면 표시 이름으로 돌아간다.
- 두 모드 모두 기존 연결을 클릭해 **단위**, **수치**, **연산**을 수정할 수 있다. **보기**에서 **시뮬레이션에 적용**을 누르면 수정한 사본이 열린다. 해당 규칙만 되돌리려면 **원본 사용**을 누른 뒤 적용한다.
- **계산 예시**에서 입력 스탯과 대상 기본값을 바꾸면 이 연결 하나의 계산식이 갱신된다. **시뮬레이션에 적용**을 눌러도 그래프에는 규칙만 반영되며 예시 입력값은 반영되지 않는다.
- 두 모드 모두 빈 곳을 우클릭해 임시 스탯이나 숨긴 노드를 추가할 수 있다. **보기**에서 **시뮬레이션에서 추가**를 누르면 청회색 시뮬레이션 보드로 전환한다. 취소하면 보기 모드를 유지한다. `+` 포트를 다른 노드로 끌어 임시 연동을 만든다. 계수 버튼을 클릭해 편집하고 우클릭으로 삭제한다.
- 원본은 읽기 전용이다. 임시 정의를 별도 레지스트리에서 동결할 수 있어야 반영한다. **보기**와 **시뮬레이션**을 오가도 임시 편집은 유지된다. 원본 전환, **새로고침**, **Reset**, 창 닫기, 스크립트 리로드 시 임시 편집이 사라진다.

## 소수와 배율 입력

**Sample · Power System**은 `double`을 사용합니다. 시뮬레이션에서 **Efficiency**를 0으로 놓고 **Cells → Power**의 연산을 **배율**로 바꾼 뒤 단위에 `1`, 배율에 `1.3`을 입력해 보세요. Cells가 1이면 Power는 50에서 65로, 2이면 80으로 바뀝니다. 한 링크 안에서는 단위마다 30%씩 더하고, 서로 다른 링크의 배율은 곱합니다.

**백분율**은 증감률을 입력합니다. 정수 그래프에서는 기본값·단위·저장 수치가 정수여야 하므로 배율은 0.01 단위로 입력할 수 있습니다. 분석 그래프는 입력을 1씩 바꾸며 실수 결과를 그대로 보여 줍니다.
