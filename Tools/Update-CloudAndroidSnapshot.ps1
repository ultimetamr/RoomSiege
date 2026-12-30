# Refresh the Android packaging snapshot from Unity's generated Gradle project and a verified APK.
# This packages compiled Unity output. It does not compile Unity C# or scenes.
[CmdletBinding()]
param(
    [string]$ProjectRoot = (Split-Path -Parent $PSScriptRoot),
    [string]$UnityGradlePath = 'Library/Bee/Android/Prj/IL2CPP/Gradle',
    [string]$VerifiedApkPath = 'Builds/RoomSiege-0.1.1.apk',
    [string]$OutputDirectory = 'CloudAndroid',
    [string]$ApkSourceCommit = '',
    [switch]$ReplaceExisting
)

$ErrorActionPreference = 'Stop'
$utf8 = New-Object System.Text.UTF8Encoding($false)
$root = [IO.Path]::GetFullPath($ProjectRoot).TrimEnd('\')
$source = [IO.Path]::GetFullPath((Join-Path $root $UnityGradlePath))
$output = [IO.Path]::GetFullPath((Join-Path $root $OutputDirectory))
$apkPath = [IO.Path]::GetFullPath((Join-Path $root $VerifiedApkPath))
$rootPrefix = $root + '\'

if (!$output.StartsWith($rootPrefix, [StringComparison]::OrdinalIgnoreCase)) {
    throw 'OutputDirectory must stay inside the Unity project.'
}
if (!(Test-Path -LiteralPath $apkPath -PathType Leaf)) {
    throw "A successfully built Unity APK is required: $apkPath"
}
if (!(Test-Path -LiteralPath (Join-Path $output 'app/build.gradle') -PathType Leaf)) {
    throw 'CloudAndroid/app/build.gradle is missing. Restore the Gradle project files before refreshing the snapshot.'
}

$required = @(
    'unityLibrary/src/main/AndroidManifest.xml',
    'unityLibrary/src/main/java/com/unity3d/player/UnityPlayerActivity.java',
    'unityLibrary/src/main/jniLibs/arm64-v8a/libil2cpp.so',
    'unityLibrary/src/main/assets/bin/Data/globalgamemanagers',
    'unityLibrary/libs/unity-classes.jar',
    'launcher/src/main/AndroidManifest.xml'
)
foreach ($relative in $required) {
    if (!(Test-Path -LiteralPath (Join-Path $source $relative) -PathType Leaf)) {
        throw "Incomplete Unity Android output: $relative"
    }
}

$hasSnapshot = Test-Path -LiteralPath (Join-Path $output 'snapshot.json') -PathType Leaf
if ($hasSnapshot -and !$ReplaceExisting) {
    throw 'CloudAndroid already has a snapshot. Use -ReplaceExisting to intentionally refresh its generated files.'
}
if (!$hasSnapshot -and !$ReplaceExisting) {
    foreach ($relative in @('app/src', 'app/libs')) {
        if (Test-Path -LiteralPath (Join-Path $output $relative)) {
            throw "CloudAndroid contains generated files without snapshot.json ($relative). Use -ReplaceExisting after reviewing the directory."
        }
    }
}

$propertiesPath = Join-Path $source 'gradle.properties'
if (!(Test-Path -LiteralPath $propertiesPath -PathType Leaf)) { throw 'Unity gradle.properties is missing.' }
$properties = [IO.File]::ReadAllText($propertiesPath)
function Get-UnityProperty([string]$Name) {
    $match = [regex]::Match($properties, '(?m)^' + [regex]::Escape($Name) + '=([^\r\n]+)')
    if (!$match.Success) { throw "Missing Unity build property: $Name" }
    return $match.Groups[1].Value.Trim()
}

$assetRoot = Join-Path $source 'unityLibrary/src/main/assets'
$jniRoot = Join-Path $source 'unityLibrary/src/main/jniLibs'
$assetFiles = @(Get-ChildItem -LiteralPath $assetRoot -File -Recurse)
$jniFiles = @(Get-ChildItem -LiteralPath $jniRoot -File -Recurse)
if ($assetFiles.Count -eq 0 -or $jniFiles.Count -eq 0) { throw 'Unity Android output contains no assets or native libraries.' }

# Verify Unity's generated asset files against the APK before copying anything to the repository.
Add-Type -AssemblyName System.IO.Compression.FileSystem
$archive = [IO.Compression.ZipFile]::OpenRead($apkPath)
try {
    foreach ($asset in $assetFiles) {
        $relative = $asset.FullName.Substring($assetRoot.Length + 1).Replace('\', '/')
        $entry = $archive.GetEntry('assets/' + $relative)
        if ($null -eq $entry) { throw "Unity asset is missing from the verified APK: $relative" }

        $stream = $entry.Open()
        $digest = [Security.Cryptography.SHA256]::Create()
        try { $apkHash = [BitConverter]::ToString($digest.ComputeHash($stream)).Replace('-', '').ToLowerInvariant() }
        finally { $stream.Dispose(); $digest.Dispose() }
        $sourceHash = (Get-FileHash -LiteralPath $asset.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
        if ($apkHash -ne $sourceHash) {
            throw "Unity Gradle assets and APK differ at $relative. Build the APK from the current Unity project before refreshing CloudAndroid."
        }
    }

    foreach ($native in $jniFiles) {
        $relative = $native.FullName.Substring($jniRoot.Length + 1).Replace('\', '/')
        if ($null -eq $archive.GetEntry('lib/' + $relative)) {
            throw "Unity native library is missing from the verified APK: $relative"
        }
    }

    $stage = Join-Path $root ('.CloudAndroid-stage-' + [Guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Force -Path (Join-Path $stage 'app/src/main'), (Join-Path $stage 'app/libs') | Out-Null
    Copy-Item -LiteralPath (Join-Path $output 'app/build.gradle') -Destination (Join-Path $stage 'app/build.gradle')

    $stageMain = Join-Path $stage 'app/src/main'
    foreach ($folder in @('assets', 'jniLibs', 'res', 'resources')) {
        $sourceFolder = Join-Path $source ('unityLibrary/src/main/' + $folder)
        if (Test-Path -LiteralPath $sourceFolder -PathType Container) {
            Copy-Item -LiteralPath $sourceFolder -Destination (Join-Path $stageMain $folder) -Recurse
        }
    }

    # Unity may strip or otherwise transform native binaries while assembling an APK.
    # Store the exact ARM64 library bytes from the verified package in this Gradle source tree.
    foreach ($native in $jniFiles) {
        $relative = $native.FullName.Substring($jniRoot.Length + 1).Replace('\', '/')
        $entry = $archive.GetEntry('lib/' + $relative)
        $target = Join-Path (Join-Path $stageMain 'jniLibs') ($relative.Replace('/', '\'))
        $targetParent = Split-Path -Parent $target
        New-Item -ItemType Directory -Force -Path $targetParent | Out-Null
        $inputStream = $entry.Open()
        $outputStream = [IO.File]::Create($target)
        try { $inputStream.CopyTo($outputStream) }
        finally { $inputStream.Dispose(); $outputStream.Dispose() }
    }

    $javaDirectory = Join-Path $stageMain 'java/com/unity3d/player'
    New-Item -ItemType Directory -Force -Path $javaDirectory | Out-Null
    Copy-Item -LiteralPath (Join-Path $source 'unityLibrary/src/main/java/com/unity3d/player/UnityPlayerActivity.java') -Destination $javaDirectory
    Get-ChildItem -LiteralPath (Join-Path $source 'unityLibrary/libs') -File | Where-Object { $_.Extension -in @('.jar', '.aar') } | ForEach-Object {
        Copy-Item -LiteralPath $_.FullName -Destination (Join-Path $stage 'app/libs')
    }

    # Keep Unity/PICO runtime manifest entries and add the launcher's app icon/name/screens.
    $androidNamespace = 'http://schemas.android.com/apk/res/android'
    $manifest = New-Object Xml.XmlDocument
    $manifest.PreserveWhitespace = $true
    $manifest.Load((Join-Path $source 'unityLibrary/src/main/AndroidManifest.xml'))
    $launcher = New-Object Xml.XmlDocument
    $launcher.Load((Join-Path $source 'launcher/src/main/AndroidManifest.xml'))
    $application = $manifest.SelectSingleNode('/manifest/application')
    foreach ($attribute in $launcher.SelectSingleNode('/manifest/application').Attributes) {
        $application.SetAttribute($attribute.LocalName, $attribute.NamespaceURI, $attribute.Value) | Out-Null
    }
    $manifest.DocumentElement.SetAttribute('installLocation', $androidNamespace, 'auto') | Out-Null
    foreach ($child in $launcher.DocumentElement.ChildNodes) {
        if ($child.NodeType -eq [Xml.XmlNodeType]::Element -and $child.Name -ne 'application') {
            $manifest.DocumentElement.AppendChild($manifest.ImportNode($child, $true)) | Out-Null
        }
    }
    $manifest.Save((Join-Path $stageMain 'AndroidManifest.xml'))

    $launcherRes = Join-Path $source 'launcher/src/main/res'
    Get-ChildItem -LiteralPath $launcherRes -File -Recurse | ForEach-Object {
        $relative = $_.FullName.Substring($launcherRes.Length + 1)
        $target = Join-Path (Join-Path $stageMain 'res') $relative
        if (Test-Path -LiteralPath $target -PathType Leaf) {
            if (!$relative.StartsWith('values', [StringComparison]::OrdinalIgnoreCase) -or $_.Extension -ne '.xml') {
                throw "Resource collision; merge manually: $relative"
            }
            $existing = New-Object Xml.XmlDocument
            $existing.Load($target)
            $incoming = New-Object Xml.XmlDocument
            $incoming.Load($_.FullName)
            foreach ($resource in $incoming.DocumentElement.ChildNodes) {
                if ($resource.NodeType -ne [Xml.XmlNodeType]::Element) { continue }
                $duplicates = @($existing.DocumentElement.ChildNodes | Where-Object {
                    $_.NodeType -eq [Xml.XmlNodeType]::Element -and $_.Name -eq $resource.Name -and $_.GetAttribute('name') -eq $resource.GetAttribute('name')
                })
                if ($duplicates.Count -gt 0) {
                    if ($duplicates[0].OuterXml -ne $resource.OuterXml) {
                        throw "Resource value collision: $relative / $($resource.GetAttribute('name'))"
                    }
                } else {
                    $existing.DocumentElement.AppendChild($existing.ImportNode($resource, $true)) | Out-Null
                }
            }
            $existing.Save($target)
        } else {
            New-Item -ItemType Directory -Force -Path (Split-Path -Parent $target) | Out-Null
            Copy-Item -LiteralPath $_.FullName -Destination $target
        }
    }

    $editorVersion = [regex]::Match([IO.File]::ReadAllText((Join-Path $root 'ProjectSettings/ProjectVersion.txt')), '(?m)^m_EditorVersion: ([^\r\n]+)').Groups[1].Value.Trim()
    if ([string]::IsNullOrWhiteSpace($editorVersion)) { throw 'Unity editor version is missing from ProjectSettings/ProjectVersion.txt.' }
    $currentCommit = (git -C $root rev-parse HEAD).Trim()
    if ($LASTEXITCODE -ne 0) { throw 'Could not read the current Git commit.' }
    if ([string]::IsNullOrWhiteSpace($ApkSourceCommit)) { $ApkSourceCommit = $currentCommit }

    $payloadFiles = @(Get-ChildItem -LiteralPath (Join-Path $stage 'app/src'), (Join-Path $stage 'app/libs') -File -Recurse | Sort-Object FullName | ForEach-Object {
        if ($_.Length -ge 100MB) { throw "File exceeds GitHub's normal per-file limit: $($_.Name)" }
        [ordered]@{
            path = $_.FullName.Substring($stage.Length + 1).Replace('\', '/')
            sha256 = (Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
            size = $_.Length
        }
    })

    $metadata = [ordered]@{
        schemaVersion = 1
        unityVersion = $editorVersion
        versionName = Get-UnityProperty 'unity.versionName'
        versionCode = [int](Get-UnityProperty 'unity.versionCode')
        applicationId = Get-UnityProperty 'unity.applicationId'
        architecture = Get-UnityProperty 'unity.abiFilters'
        sourceCommit = $ApkSourceCommit
        generatedFromCommit = $currentCommit
        generatedAt = (Get-Date).ToUniversalTime().ToString('o')
        sourceApkSha256 = (Get-FileHash -LiteralPath $apkPath -Algorithm SHA256).Hash.ToLowerInvariant()
        scope = 'Compiled Unity Android runtime snapshot. Gradle packages this snapshot and does not compile Assets/*.cs.'
        files = $payloadFiles
    }
    [IO.File]::WriteAllText((Join-Path $stage 'snapshot.json'), ($metadata | ConvertTo-Json -Depth 6), $utf8)
} catch {
    if ($stage -and (Test-Path -LiteralPath $stage)) {
        $resolvedStage = [IO.Path]::GetFullPath($stage)
        if ($resolvedStage.StartsWith($rootPrefix, [StringComparison]::OrdinalIgnoreCase)) {
            Remove-Item -LiteralPath $resolvedStage -Recurse -Force
        }
    }
    throw
} finally {
    $archive.Dispose()
}

# Replace only the generated snapshot-owned directories, and only after staging completed successfully.
$appOutput = Join-Path $output 'app'
New-Item -ItemType Directory -Force -Path $appOutput | Out-Null
if ($ReplaceExisting) {
    foreach ($relative in @('app/src', 'app/libs', 'snapshot.json')) {
        $target = Join-Path $output $relative
        if (Test-Path -LiteralPath $target) {
            $resolvedTarget = [IO.Path]::GetFullPath($target)
            if (!$resolvedTarget.StartsWith($rootPrefix, [StringComparison]::OrdinalIgnoreCase)) {
                throw "Refusing to replace a path outside the Unity project: $resolvedTarget"
            }
            Remove-Item -LiteralPath $resolvedTarget -Recurse -Force
        }
    }
}
Move-Item -LiteralPath (Join-Path $stage 'app/src') -Destination (Join-Path $appOutput 'src')
Move-Item -LiteralPath (Join-Path $stage 'app/libs') -Destination (Join-Path $appOutput 'libs')
Move-Item -LiteralPath (Join-Path $stage 'snapshot.json') -Destination (Join-Path $output 'snapshot.json')
if (Test-Path -LiteralPath $stage) { Remove-Item -LiteralPath $stage -Recurse -Force }

Write-Output ("Created Unity Android snapshot: " + $payloadFiles.Count + " files in " + $output)
Write-Output ("Unity " + $editorVersion + " / " + (Get-UnityProperty 'unity.versionName') + " (" + (Get-UnityProperty 'unity.versionCode') + ") / " + (Get-UnityProperty 'unity.applicationId'))
