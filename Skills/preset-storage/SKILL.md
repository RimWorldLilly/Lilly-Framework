---
name: lilly-framework-preset-storage
description: RimWorld 1.7 모드에서 ThingDef 선택과 무관한 탭/전역 IExposable 프리셋 파일 저장, 전체 설정 백업, 장비 프리셋 라이브러리 및 대상별 프리셋 연결을 구현할 때 사용합니다.
---

# Preset storage and libraries

## 핵심 구분

세 가지 저장 기능은 목적이 다릅니다.

| 목적 | API | 저장 범위 |
|---|---|---|
| 이름이 있는 개별 프리셋 파일 | PresetStorageUtility | PackageId + Collection + PresetName |
| 호스트 ModSettings/프리셋 전체 백업 | EquipmentSettingsBackupManager | PackageId + BackupName |
| 장비 대상별 여러 프로필과 공유 템플릿 | EquipmentPresetLibrary | 호스트 ModSettings 안의 IExposable 모델 |

프리셋 편집 및 저장은 적용 대상 ThingDef가 선택되지 않은 상태에서도 수행할 수 있습니다.

## 1. 개별 프리셋 파일

네임스페이스: **Lilly.Framework.Application**

소스: Source/Application/PresetStorageUtility.cs

저장 모델은 class, IExposable여야 합니다.

~~~csharp
string packageId = mod.Content.PackageId;
string collection = "Tab_" + tabId;

EquipmentSettingsProfile snapshot = profile.CreateTabSnapshot(tabId);
string storedName = PresetStorageUtility.Save(
    packageId, collection, requestedName, snapshot);

// 프리셋 편집기에서 대상 Def 없이 불러오기
EquipmentSettingsProfile loaded =
    PresetStorageUtility.Load<EquipmentSettingsProfile>(
        packageId, collection, storedName);

// 현재 프로필의 해당 탭에만 반영
profile.CopyTabFrom(loaded, tabId);
mod.WriteSettings();
~~~

저장 경로:

Config/LillyFramework/<PackageId>/Presets/<CollectionName>/<PresetName>.xml

주요 메서드:
- GetPresetNames(packageId, collectionName = "General"): 컬렉션의 XML 파일 이름 목록을 정렬해 반환.
- Exists(packageId, collectionName, presetName): 존재 여부.
- Save<T>(packageId, collectionName, requestedName, preset, overwrite = false): 저장하고 실제로 사용된 정규화 이름 반환.
- Load<T>(packageId, collectionName, presetName): 새 객체를 로드. T는 IExposable 및 public parameterless constructor 필요.
- Rename(..., overwrite = false): 같은 컬렉션 내 이름 변경.
- Delete(...): 삭제 성공 여부.

### 중요한 동작

- PackageId와 CollectionName으로 소비 모드 및 용도를 격리합니다.
- 파일명은 GenText.SanitizeFilename으로 정규화되며 반환되는 storedName을 후속 호출에 사용합니다.
- Save는 기본적으로 같은 이름의 파일을 덮어쓰지 않고 IOException을 발생시킵니다. 덮어쓰기는 overwrite=true로 명시해야 합니다.
- Save는 같은 디렉터리에 임시 파일을 먼저 직렬화한 다음 목적 파일로 이동합니다. 임시 파일 정리 실패가 본래 직렬화/이동 예외를 가리지 않도록 처리합니다.
- Load는 파일이 없거나 읽을 객체가 없으면 예외를 던집니다.
- Rename은 원본이 없으면 false를 반환합니다. 대상 이름이 이미 있으면 overwrite=false일 때 예외를 던집니다.
- 모든 작업은 RimWorld Scribe의 메인 스레드 직렬화 흐름에서 수행합니다. Scribe는 전역 상태이므로 중첩 호출이나 동시 호출을 만들지 않습니다.
- 프리셋 모델의 ExposeData / PostLoadInit에서 기본값과 데이터 마이그레이션을 처리합니다.

## 2. EquipmentSettingsProfile 탭 스냅샷

EquipmentSettingsProfile은 다음 API를 제공합니다.

- CreateTabSnapshot(tabId): 특정 탭 설정만 별도 프로필로 복제. nested Templates는 포함하지 않음.
- CopyTabFrom(source, tabId): 지정 탭만 현재 프로필에 복사.
- CopyAllFrom(source): 공통 탭 설정 전체 복사. nested Templates는 새 목록으로 초기화.

따라서 탭 프리셋을 저장할 때 대상 Def를 함께 저장하거나 선택된 ThingDef 객체를 요구할 필요가 없습니다. 탭 ID는 저장 시점과 복원 시점에 동일해야 합니다.

## 3. 전체 호스트 설정 백업

EquipmentSettingsBackupManager는 임의의 host-owned IExposable 모델을 PackageId별 XML로 Save/Load합니다.

~~~csharp
EquipmentSettingsBackupManager.Save(
    mod.Content.PackageId,
    "BeforeMigration",
    mod.Settings);

MySettings backup =
    EquipmentSettingsBackupManager.Load<MySettings>(
        mod.Content.PackageId,
        "BeforeMigration");
~~~

GetBackupNames, Save, Load를 제공합니다. 이는 개별 탭 프리셋 파일 API가 아니며 CollectionName 기반 분리는 없습니다. 호스트의 실 설정을 자동 교체하지 않으므로 Load 결과를 검토한 뒤 호스트가 적용·저장해야 합니다.

## 4. 대상별 장비 프리셋 라이브러리

EquipmentPresetLibrary는 EquipmentSettingsPresetHostBase와 함께 사용합니다.

제공 모델:
- Categories: 프리셋 분류.
- Presets: 이름, 설명, EquipmentSettingsProfile.
- TargetAssignments: DefIdentity.GetKey 기반 Def→Preset 연결.
- DefaultPresetId / ActivePresetId.
- SharedTemplates: 탭 설정, 이름 있는 목록/재료 비용, 공통 Stat Base/Factor/Offset 템플릿.

호스트 ModSettings 안에 Scribe_Deep.Look로 저장하고 PostLoadInit에서 EnsureDefaults를 호출합니다. EquipmentSettingsPresetHostBase는 대상별로 할당된 프로필을 찾아 적용하며 미할당 대상에는 기본 프리셋을 사용합니다.

기존 단일 프로필 호스트는 EquipmentSettingsHostBase를 계속 사용해도 됩니다. 대상별 프로필이 필요한 경우에만 PresetHostBase로 변경합니다.

## 통합 체크리스트

- [ ] 개별 프리셋 파일과 전체 설정 백업을 혼동하지 않음.
- [ ] 프리셋 모델은 IExposable class이며 기본 생성자를 제공.
- [ ] PackageId는 소비 모드의 Content.PackageId 사용.
- [ ] 탭 프리셋은 CreateTabSnapshot / CopyTabFrom 사용.
- [ ] 대상 ThingDef 없이 저장·로드가 가능하도록 UI 상태를 분리.
- [ ] Save 반환값의 정규화 파일명을 후속 작업에 사용.
- [ ] 기존 파일 덮어쓰기는 명시적 사용자 동의 또는 정책 후에만 수행.
- [ ] Scribe 작업을 메인 스레드에서 순차 수행.
- [ ] 로드한 객체를 실제 설정에 반영하고 호스트 ModSettings를 저장.
