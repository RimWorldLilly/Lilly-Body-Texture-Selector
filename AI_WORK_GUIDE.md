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
- RimWorld 1.7 착용 의류 렌더 경로인 PawnRenderNode_Apparel.GraphicsFor를 패치해 ApparelGraphicRecordGetter를 사용하도록 하고, ApparelGraphicRecordGetter.TryGetGraphicApparel의 bodyType 인수만 선택값으로 대체한다.
- 기존 ApparelGraphicRecordGetter 호출자(예: 의류 전시대)도 동일한 전역 선택값을 사용한다.
- Pawn_StoryTracker.bodyType, Pawn.story.bodyType, PawnKind, RaceProperties, BodyDef와 바디 렌더 노드는 수정하지 않는다.
- 적용하면 의류 착용 여부와 관계없이 로드된 폰들에 PawnRenderer.SetAllGraphicsDirty()를 호출해 렌더 트리, 초상화, 텍스처 아틀라스 캐시를 무효화하고 바디·의류 그래픽을 다시 계산하게 한다.
- 선택값을 비우면 각 폰의 실제 체형을 사용한다.
- Overhead 레이어는 기본 게임과 동일하게 체형 접미사를 사용하지 않는다.
- 의류 Def의 wornGraphicPath 또는 실제 의류 PNG를 생성하거나 수정하지 않는다.

## 파일 구조

- Source/LillyBodyTextureSelectorMod.cs: 모드 진입점, 옵션, 적용 및 캐시 갱신
- Source/LillyBodyTextureSelectorSettings.cs: 선택 Def 이름 저장
- Source/Patches/ApparelGraphicRecordGetterPatch.cs: 구형 의류 그래픽 레코드 조회용 Harmony 패치
- Source/Patches/PawnRenderNodeApparelGraphicsPatch.cs: RimWorld 1.7 새 의류 렌더 트리 전용 Harmony 패치
- Source/Patches/PawnRenderNodeBodyGraphicPatch.cs: 실제 바디 그래픽 경로 교체
- Source/Patches/BodyTattooMaskPatch.cs: 몸 문신 마스크 경로 동기화
- Source/UI/BodyTypeSelectorWindow.cs: 모드 목록, 바둑판 UI, 방향 전환, 적용·취소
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
