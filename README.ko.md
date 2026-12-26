# Lilly Body Texture Selector

RimWorld 1.7에서 모든 설치 모드의 BodyTypeDef를 검색하고, 의류 렌더링이 사용할 체형 텍스처 기준을 선택하는 모드입니다.

## 기능

- Core 및 설치된 다른 모드가 추가한 BodyTypeDef를 자동 수집합니다.
- 좌측에서 모드를 선택하고 우측에서 체형 텍스처를 바둑판식으로 확인합니다.
- 정면을 기본으로 표시하며, 회전 버튼으로 측면과 후면을 확인합니다.
- 검색으로 모드명, 체형 표시 이름, Def 이름을 필터링할 수 있습니다.
- 선택한 체형의 실제 바디 텍스처와 몸 문신 마스크를 교체합니다.
- 같은 체형을 전역 의류 그래픽 참조로도 사용합니다.
- 설정 적용 시 의류 착용 여부와 관계없이 로드된 폰의 렌더 그래픽 캐시를 무효화하여 변경을 즉시 반영합니다.
- 기본값으로 되돌리면 각 폰의 실제 체형을 기준으로 의류 텍스처를 찾습니다.

## 작동 방식과 범위

RimWorld는 의류의 wornGraphicPath에 체형별 그래픽 변형을 사용할 때 BodyTypeDef.defName을 접미사로 사용합니다. 예를 들어 MyApparel_Thin 또는 MyApparel_Female처럼 경로가 구성됩니다.

실제 바디 텍스처는 PawnRenderNode_Body.GraphicFor에서 선택한 BodyTypeDef의 bodyNakedGraphicPath를 사용하도록 교체합니다. 썩지 않은 바디뿐 아니라 제공되는 경우 bodyDessicatedGraphicPath도 선택 체형에 맞춥니다. 몸 문신의 마스크도 같은 바디 경로를 사용합니다.

RimWorld 1.7의 실제 착용 의류 렌더 경로인 PawnRenderNode_Apparel.GraphicsFor도 패치해 ApparelGraphicRecordGetter를 통해 의류 그래픽을 생성하며, 해당 메서드에 전달되는 BodyTypeDef 인수만 선택된 Def로 대체합니다. 구형 그래픽 레코드 조회 경로도 함께 패치하므로 의류 전시대 등 기존 API 사용자에게도 선택값이 적용됩니다. 따라서 폰의 story.bodyType, 성별 및 신체 구조는 변경하지 않고 실제로 표시되는 바디 텍스처만 선택 체형의 텍스처로 바뀝니다. 같은 선택값은 체형별 의류 텍스처 조회에도 사용됩니다.

예를 들어 Thin을 선택하면 실제 폰이 Female, Male, Hulk 체형이어도 체형 접미사가 필요한 의류는 Thin 변형을 찾습니다. 이 기능은 의류 텍스처 자체를 생성하거나 자동 변환하지 않습니다. 선택한 Def 이름에 맞는 의류 텍스처가 없다면 해당 의류가 보이지 않거나 잘못 표시될 수 있으므로 의류 모드가 그 체형 변형을 제공하는지 확인해야 합니다.

Overhead/EyeCover 레이어(일반적으로 모자와 헤드기어), RenderAsPack 의류 및 플레이스홀더 그래픽은 게임의 기본 로직상 체형 접미사를 붙이지 않으므로 선택값의 영향을 받지 않습니다. 의류 그래픽 조회 경로를 자체적으로 완전히 대체하는 일부 종족·그래픽 모드와는 호환성 확인이 필요합니다.

## 설정

1. 모드 설정에서 바디 텍스처 기준 선택을 엽니다.
2. 좌측 모드 목록에서 체형을 제공하는 모드를 선택합니다.
3. 우측 바둑판 목록에서 원하는 체형을 선택합니다.
4. 회전 버튼으로 정면·측면·후면 텍스처를 확인합니다.
5. 적용을 누릅니다.

기본값 사용을 누르면 전역 선택을 비우고, 각 폰의 실제 체형을 사용합니다. 취소는 선택 대기 상태를 저장하지 않습니다. 선택된 Def가 미리보기용 바디 텍스처 경로를 제공하지 않는 경우에도 Def는 목록에 나타나지만 미리보기는 비어 있을 수 있습니다.

## 빌드

요구 사항:
- RimWorld 1.7
- .NET SDK 10
- Harmony 3.0 (Steam Workshop ID 2009463077, 1.7 Assemblies)
- RimWorld 게임 루트의 Assembly-CSharp.dll, UnityStubs.dll

모드 루트에서 Build.bat를 실행합니다. 빌드 경로는 모드 루트 기준 상대경로이며 특정 드라이브 문자를 하드코딩하지 않습니다.

GitHub Actions는 RimWorldModBase에서 참조 DLL을 체크아웃하고 .NET 10으로 빌드한 뒤 Assemblies/Lilly.BodyTextureSelector.dll을 커밋합니다.

## 라이선스

원본 프로젝트 코드와 문서는 GPL-3.0-only입니다. 자세한 내용은 LICENSE를 참조하세요.
