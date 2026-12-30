# CloudAndroid Gradle build

RoomSiege's repository root is an Android Gradle project for cloud packaging. The Gradle app module is `CloudAndroid/app`. It contains Unity's compiled Android runtime snapshot, the Unity player activity and the Android dependencies required by the app.

The cloud build runs Gradle only. It does not open Unity or compile `Assets/*.cs`, scenes or Unity assets. The Unity C# source remains in the RoomSiege project. The Android snapshot is refreshed after a successful Unity Android build.

## Build the committed snapshot

Requirements are Java 17, Gradle 8.11.1, Android SDK 36 and Android build tools 36.0.0. The project uses Android Gradle Plugin 8.10.1 and targets ARM64.

From the repository root, verify the snapshot hashes and build the release APK:

```powershell
.\gradlew.bat verifyUnitySnapshot
.\gradlew.bat assembleRelease
```

The APK is written to `CloudAndroid/app/build/outputs/apk/release/app-release.apk`. Local release builds use the debug signing configuration for verification. No private signing key is stored in Git. A publishing service can apply its managed signing configuration.

Release lint is disabled because Android Gradle Plugin 8.10.1 cannot parse the Android 37 preview metadata installed on the development machine. Snapshot checks, dependency checks, manifest processing, Java compilation and APK packaging still run.

## Refresh after a Unity build

1. Build the Android APK from the intended Unity source commit and confirm the build succeeded.
2. Keep Unity's generated Android Gradle project at `Library/Bee/Android/Prj/IL2CPP/Gradle` and the verified APK under `Builds/`.
3. Run the snapshot updater, passing the commit used to build that APK:

   ```powershell
   .\Tools\Update-CloudAndroidSnapshot.ps1 `
     -VerifiedApkPath .\Builds\RoomSiege-0.1.1.apk `
     -ApkSourceCommit d8454da `
     -ReplaceExisting
   ```

   Omit `-ReplaceExisting` when creating the first snapshot. The switch intentionally replaces only `CloudAndroid/app/src`, `CloudAndroid/app/libs` and `CloudAndroid/snapshot.json` after the new snapshot has been staged successfully.
4. Run `./gradlew.bat verifyUnitySnapshot` and `./gradlew.bat assembleRelease`.
5. Review and commit the updated Android snapshot and provenance. Select that repository commit in the cloud build submission.

The updater checks that Unity's generated asset bytes match the supplied APK. It copies the Android native libraries from the APK, then records SHA-256 hashes for every committed runtime file and the APK used as its source. A mismatch stops the refresh so an older APK cannot silently replace the current Unity output.

## Snapshot contents and limits

`CloudAndroid/app/src/main` contains the merged Android manifest and resources, Unity's Java activity, Unity assets and ARM64 native libraries. `CloudAndroid/app/libs` contains the generated Unity/PICO Android AAR and JAR dependencies. These files make the compiled Unity application packageable by Gradle.

Gradle does not regenerate IL2CPP code or Unity assets. To change gameplay code or scenes, build a new Unity APK first, then refresh the snapshot. The repository also retains all editable Unity C# source, scenes and project settings.

PICO runtime binaries included here are subject to the publication scope recorded in [THIRD_PARTY_NOTICES.md](../THIRD_PARTY_NOTICES.md). The complete PICO SDK source package and editor tooling are not part of this Gradle snapshot.
