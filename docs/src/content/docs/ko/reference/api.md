---
title: API 한눈에 보기
description: Lumera.Stats의 주요 공개 타입과 멤버, 호출 비용, 예외를 한 페이지에 모았습니다.
---

런타임 타입은 `Lumera.Stats` 네임스페이스에, 에디터 타입은 `Lumera.Stats.Editor` 네임스페이스에 있습니다.

## StatRegistry

여러 컬렉션이 같이 쓰며 `Freeze` 후에는 읽기 전용이 됩니다.

| 멤버 | 하는 일 |
| --- | --- |
| `new StatRegistry<TValue>(overrideOrder = null)` | `Override` 수정자의 우선순위를 정하는 출처 비교 함수입니다(선택). |
| `StatRegistry<TValue>.Create<TMath>(overrideOrder = null)` | 사용자 정의 숫자 연산을 지정합니다. |
| `CreateMutableEmpty()` | 같은 연산과 덮어쓰기 우선순위로 빈 레지스트리를 만듭니다. |
| `IsValidModifier(op, amount)`, `IsNeutralModifier(op, amount)` | 유효한 입력인지, 수정자를 제거하는 수치인지 확인합니다. |
| `Register(StatDef<TValue>)` → `StatKey` | 스탯 정의를 등록합니다. |
| `AddScaling(source, target, per, amount, op)` | 두 스탯 사이에 연동 규칙을 추가합니다. |
| `AddFormula(target, inputs, evaluate, name = null)` | 대상에 수식 하나를 등록합니다. 입력 키 2~4개를 튜플로 묶거나 가변 길이 입력을 전달합니다. |
| `Freeze()` | 레지스트리를 잠그고 계산 순서를 정합니다. 순환이 있으면 예외가 납니다. |
| `IsFrozen`, `Count` | 동결 여부와 등록된 스탯 개수입니다. |
| `GetKey(id)`, `TryGetKey(id, out key)` | 문자열 ID로 `StatKey`를 찾습니다. |
| `GetDef(key)` | 키에 해당하는 `StatDef<TValue>`를 돌려줍니다. |
| `OrderedKeys` | 표시 순서대로 정렬된 모든 키입니다(`Order`, 같으면 `Id` 순). |
| `Scalings` | 등록 순서대로 나열된 모든 연동 규칙입니다. |
| `Formulas`, `Dependencies` | 등록한 수식 목록과 연동·수식의 모든 입력 → 대상 쌍입니다. |
| `EvalOrder`, `GetKeyAt(index)` | 인덱스 기준의 계산 순서와 인덱스로 키를 얻는 메서드입니다. |

## StatCollection

캐릭터·아이템·유닛마다 하나씩 만듭니다.

| 멤버 | 하는 일 |
| --- | --- |
| `new StatCollection<TValue>(registry)` | 모든 스탯을 각자의 `DefaultValue`로 초기화합니다. |
| `Get(key)` → `TValue` | 스탯의 최종값을 돌려줍니다. |
| `GetBase(key)`, `SetBase(key, value)` | 스탯의 기본값을 읽거나 바꿉니다. |
| `ApplyModifiers(modifiers, removeSource = null)` → `bool` | 지정한 출처를 뺀 뒤 수정자를 적용합니다. 바뀐 내용이 있으면 `true`가 나옵니다. |
| `GetModifierAmount(source, key, op)` → `TValue?` | 슬롯 하나의 수치를 돌려줍니다. 비어 있으면 `null`입니다. |
| `Modifiers` | 지금 적용 중인 모든 수정자를 열거합니다. |
| `CreatePreview(modifiers, removeSource = null)` | 변경 내용을 적용한 독립 복사본을 만듭니다. |
| `GetBreakdown(key)` → `StatBreakdown<TValue>` | 스탯 하나의 단계별 값과 기여 항목을 돌려줍니다. |

## 데이터 타입

| 타입 | 멤버 |
| --- | --- |
| `StatDef<TValue>` | `Id`, `Name`, `Category`, `DefaultValue`, `MinValue`, `MaxValue`, `Order` |
| `StatModifier<TValue>` | `Source`, `Stat`, `Op`, `Amount` |
| `StatScalingRule<TValue>` | `Source`, `Target`, `Per`, `Amount`, `Op`, `GetAmount(sourceValue)` |
| `StatFormula<TValue>` | `Target`, `Inputs`, `Name`, `Evaluate` |
| `EStatOperation` | `Flat`, `Percent`, `Multiply`, `Diminishing`, `Override`, `Min`, `Max` |
| `StatBreakdown<TValue>` | `BaseValue`, `FormulaValue`, `AfterFlat`, `AfterPercent`, `AfterMultiply`, `AfterDiminishing`, `OverrideValue`, `MinValue`, `MaxValue`, `FinalValue`, `IsClamped`, `Contributions` |
| `StatContribution` | `Source`, `IsScaling`, `Op`, `Amount` |
| `StatText` | `FormatAmount`, `FormatBreakdown`, `GetOperationName` |
| `StatTextLabels` | `ShouldUseStatIds`, `Base`, `Clamped`, `DiminishingCoefficient`, `Min`, `Max` |

## 호출 비용

| 호출 | 비용 |
| --- | --- |
| `SetBase`, `ApplyModifiers` | 입력이 바뀐 스탯을 표시하고 다음 `Get`이나 `GetBreakdown`까지 계산을 미룹니다. |
| `Get` | 최초 조회에서 모든 스탯을 계산합니다. 변경 후에는 계산 순서를 한 번 훑으며 영향받은 스탯만 다시 계산합니다. 변경이 없으면 캐시된 `TValue`를 반환합니다. |
| `GetBreakdown`, `CreatePreview` | 객체를 새로 할당합니다. 매 프레임 부르지 말고 툴팁이나 메뉴에서 쓰세요. |

기본값과 최종값은 `TValue`입니다. `GetAmount`와 계산 내역의 중간값은 정확한 작업 타입을 보존하는 `IFormattable`입니다. 정수는 `Int128`, 실수는 `double`입니다. 비활성 연동은 `null`을 반환합니다.

## 예외

| 상황 | 예외 |
| --- | --- |
| 빈 ID나 중복 ID, `MinValue`보다 작은 `MaxValue`, `per` ≤ 0, 자기 자신 연동, `Freeze` 시 순환 | `InvalidDataException` |
| `Freeze` 후 `Register`·`AddScaling`·`AddFormula` 호출, 동결하지 않은 레지스트리로 컬렉션 생성 | `InvalidOperationException` |
| 다른 레지스트리의 키, 빈 `Source` | `ArgumentException` |
| 수정자에 음수 `Diminishing` 수치 지정(`AddScaling`에 넘기면 `InvalidDataException`) | `ArgumentOutOfRangeException` |
| 등록되지 않은 ID로 `GetKey` 호출 | `InvalidDataException` |
