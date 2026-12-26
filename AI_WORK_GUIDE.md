# AI_WORK_GUIDE.md — Lilly Body Texture Selector

작업 시작 시 README.md, README.ko.md, README.en.md를 먼저 읽는다. RimWorldModBase의 공통 개발 규칙을 따른다.

## 프로젝트 정보

- Repository: https://github.com/RimWorldLilly/Lilly-Body-Texture-Selector
- Default branch: main
- Target game: RimWorld 1.7 only
- PackageId: Lilly.BodyTextureSelector
- Assembly: Lilly.BodyTextureSelector.dll
- Namespace: Lilly.BodyTextureSelector
- Required dependency: Harmony 3.0
- Target framework: .NET 10

## 핵심 동작 계약

- Core와 모든 로드된 모드에서 BodyTypeDef를 수집한다.
- bodyNakedGraphicPath가 없어도 Def를 목록에 표시한다. 미리보기 경로가 없으면 미리보기만 비운다.
- UI 기본 방향은 정면이며 회전은 정면 → 측면 → 후면 순서로 미리보기만 바꾼다.
- 설정은 Def 참조가 아닌 BodyTypeDef.defName 문자열로 저장한다.
- PawnRenderNode_Body.GraphicFor에서 선택한 BodyTypeDef의 bodyNakedGraphicPath/bodyDessicatedGraphicPath를 실제 바디 그래픽에 적용한다. 폰의 story.bodyType은 수정하지 않는다.
- TattooDef의 몸 문신 마스크도 선택한 바디 경로를 사용한다.
- RimWorld 1.7 착용 의류 렌더 경로인 PawnRenderNode_Apparel.GraphicsFor를 패치해 ApparelGraphicRecordGetter를 사용한다.
- 모드 설정 UI는 세로 구분선으로 좌우 2열로 나눈다. 왼쪽에는 현재 바디 체형 선택, fallback 옵션, '의상 즉시 재적용', '예외 의류 설정...' 버튼을 배치한다. 오른쪽에는 대체 체형 목록과 추가·순서 변경·삭제·초기화 UI를 배치한다. 예외 의류 자체의 목록은 메인 화면에 표시하지 않는다.
- 예외 의류 선택 창은 모드별 일반 선택 목록과 검색 가능한 의류 아이콘 바둑판으로 구성한다. 모드 목록 행은 Listing_Standard.SelectableDef를 사용하며 ButtonText 등 버튼 스타일로 렌더링하지 않는다.
- 의류 바둑판 상단에는 전체 / 예외 적용 / 예외 미적용 상태 필터와 현재 필터 결과만 대상으로 하는 보이는 항목 전체선택·전체해제 명령 버튼을 둔다. 일괄 변경은 하나의 설정 저장 및 그래픽 갱신으로 처리한다.
- 예외 의류 타일 클릭은 해당 Def의 예외 상태를 즉시 토글하고 WriteSettings 및 로드된 폰 그래픽 갱신을 수행한다.
- 예외 의류 바둑판은 검색 결과 캐시를 사용하고 스크롤 뷰포트에 보이는 행만 그린다. 필터가 바뀌면 스크롤을 맨 위로 초기화한다.
- 예외 의류 Def는 ApparelGraphicRecordGetter와 선택적 Character Editor path patch에서 이 모드의 체형 fallback을 건너뛰고, 원래 폰 체형을 전달한 vanilla 조회로 처리한다.
- ApparelGraphicRecordGetter.TryGetGraphicApparel에서 선택 체형, 사용자 지정 fallback 목록(여기에 각 폰의 실제 체형을 동적으로 사용하는 특수 항목 포함), 기본 wornGraphicPath 순서로 의류 텍스처 존재 여부를 확인한다.
- 기존 UsePawnBodyTypeAsLastFallback 설정값은 첫 로드 시 대체 목록의 Original Pawn Body Type 특수 항목으로 마이그레이션한다. 이 특수 항목은 일반 체형 Def처럼 순서 변경 및 제거가 가능하다.
- 예외 목록에 등록된 Apparel Def는 이 모드의 체형 suffix 및 base-path fallback을 모두 우회하고, vanilla apparel graphic lookup을 사용한다.
- Character Editor가 설치되어 있으면 `CharacterEditor.ApparelTool.GetApparelPath(ThingDef, Pawn)`를 선택적으로 리플렉션 패치해 자체 의류 호환성 검사에도 동일한 선택 체형 및 fallback 순서를 적용한다. Character Editor에 대한 정적 DLL 참조나 필수 의존성을 추가하지 않는다.
- '의상 즉시 재적용' 버튼은 설정을 저장하고 텍스처 존재 캐시를 비운 뒤 로드된 폰 전부에 PawnRenderer.SetAllGraphicsDirty()를 호출한다.
- 텍스처 확인은 Graphic_Multi와 동일하게 north/east/south/west 방향 텍스처 또는 기본 경로 텍스처 중 하나라도 존재하는지 검사한다. 캐시된 경로 검사 결과를 사용한다.
- 사용자 지정 fallback 목록은 BodyTypeDef.defName 문자열로 저장한다. OriginalPawnBodyTypeFallbackToken은 각 pawn의 실제 BodyTypeDef를 해당 순서에서 검사하는 특수 항목이다.
- 예외 의류는 ThingDef.defName 문자열로 저장하고, UI에서 모드별 아이콘 타일을 클릭해 즉시 켜거나 끈다.
- 기본 경로 fallback 그래픽은 vanilla 스타일 셰이더, 의류 drawSize와 DrawColor를 유지한다.
- Overhead/EyeCover 레이어, RenderAsPack, placeholder 경로는 suffix fallback을 건너뛰고 vanilla 동작을 유지한다.
- 후보 텍스처가 하나도 없으면 잘못된 BadMat graphic을 만들지 않고 resolver의 false 결과로 반환한다.
- Pawn_StoryTracker.bodyType, Pawn.story.bodyType, PawnKind, RaceProperties, BodyDef와 바디 렌더 노드는 수정하지 않는다.
- 적용하면 의류 착용 여부와 관계없이 로드된 폰들에 PawnRenderer.SetAllGraphicsDirty()를 호출한다.
- 선택값을 비우면 fallback 설정을 유지한 상태에서 각 폰의 실제 체형 후보를 사용한다.
- 의류 Def의 wornGraphicPath 또는 실제 의류 PNG를 생성하거나 수정하지 않는다.

## 파일 구조

- Source/LillyBodyTextureSelectorMod.cs: 모드 진입점, 설정 UI, 적용 및 캐시 갱신
- Source/LillyBodyTextureSelectorSettings.cs: 선택 Def 이름과 fallback 옵션 저장
- Source/ApparelTextureFallbackUtility.cs: 텍스처 존재 확인 및 후보 체형 순서 탐색
- Source/Patches/ApparelGraphicRecordGetterPatch.cs: 의류 체형 fallback 및 기본 경로 fallback
- Source/Patches/CharacterEditorApparelPathPatch.cs: Character Editor 선택적 의류 호환성 검사 경로 동기화
- Source/Patches/PawnRenderNodeApparelGraphicsPatch.cs: RimWorld 1.7 새 의류 렌더 트리 전용 Harmony 패치
- Source/Patches/PawnRenderNodeBodyGraphicPatch.cs: 실제 바디 그래픽 경로 교체
- Source/Patches/BodyTattooMaskPatch.cs: 몸 문신 마스크 경로 동기화
- Source/UI/BodyTypeSelectorWindow.cs: 모드 목록, 바둑판 UI, 방향 전환, 적용·취소
- Source/UI/ApparelExceptionSelectorWindow.cs: 모드 필터, 검색, 의류 아이콘 타일, 즉시 저장 예외 토글
- Source/UI/BodyTypePreviewUtility.cs: 방향별 바디 미리보기 텍스처 검색
- Languages: 한국어·영어 UI
- Build.bat: 로컬 빌드
- .github/workflows/build.yml: CI 빌드 및 DLL 커밋
- Scripts/Validate-Mod.ps1: check-only 검증

## 유의사항

- 어떤 코드도 Pawn의 실제 체형 속성을 변경하지 않는다.
- 선택한 Def를 찾을 수 없으면 원래 bodyType을 유지한다.
- 방향 텍스처가 없으면 다른 방향 텍스처를 대신 표시하지 않고 미리보기 없음으로 표시한다.
- UI 필터와 선택 상태는 검색·스크롤 중 유지한다.
- RimWorld 1.7 API만 대상으로 한다.
- 실제 게임 테스트를 수행하지 않았다면 README나 완료 보고에서 검증했다고 주장하지 않는다.
- 검증 스크립트는 자동 빌드하지 않는다. 빌드는 Build.bat 또는 GitHub Actions로 별도 수행한다.
