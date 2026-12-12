param([string]$UnityPath, [switch]$ActualScene)
$repoRoot = (Resolve-Path "$PSScriptRoot/../..").Path
$versionFile = Join-Path $repoRoot 'LoveTide/ProjectSettings/ProjectVersion.txt'
if (!$UnityPath) {
    $version = Select-String -LiteralPath $versionFile -Pattern '^m_EditorVersion:\s+(\S+)$' | Select-Object -First 1
    if (!$version) { throw 'Could not read the Unity version from ProjectVersion.txt.' }
    $editorVersion = $version.Matches[0].Groups[1].Value
    $UnityPath = Join-Path $env:ProgramFiles "Unity/Hub/Editor/$editorVersion/Editor/Unity.exe"
}
if (!(Test-Path -LiteralPath $UnityPath -PathType Leaf)) {
    throw 'Unity Editor was not found. Pass its executable path with -UnityPath.'
}
$validationRoot = Join-Path $repoRoot 'Temp/RestaurantAiValidation'
$entry = 'RestaurantAiValidationEntry.Run'
if ($ActualScene) {
    $validationRoot = Join-Path $repoRoot 'Temp/RestaurantSceneValidation'
    foreach ($folder in @('Assets', 'Packages', 'ProjectSettings')) {
        robocopy "$repoRoot/LoveTide/$folder" "$validationRoot/$folder" /E /NFL /NDL /NJH /NJS /NP | Out-Null
        if ($LASTEXITCODE -ge 8) { throw "Could not copy $folder into the isolated scene project." }
    }
    $entry = 'RestaurantAiValidationEntry.RunScene'
}
New-Item -ItemType Directory -Force "$validationRoot/Assets/Editor", "$validationRoot/Packages", "$validationRoot/ProjectSettings" | Out-Null
if (!$ActualScene) {
    Copy-Item -Recurse -Force "$repoRoot/LoveTide/Assets/Scripts/Restaurant" "$validationRoot/Assets/"
    Copy-Item -Force "$repoRoot/LoveTide/Assets/Scripts/EventBus.cs" "$validationRoot/Assets/"
}
Copy-Item -Force "$PSScriptRoot/RestaurantAiValidation.cs" "$validationRoot/Assets/"
Copy-Item -Force "$PSScriptRoot/RestaurantAiValidationEntry.cs" "$validationRoot/Assets/Editor/"
Copy-Item -Force $versionFile "$validationRoot/ProjectSettings/"
if (!$ActualScene) {
    '{"dependencies":{"com.unity.modules.physics":"1.0.0","com.unity.modules.physics2d":"1.0.0","com.unity.modules.imgui":"1.0.0"}}' | Set-Content "$validationRoot/Packages/manifest.json"
}
$unityArgs = @('-batchmode', '-nographics', '-projectPath', ('"' + $validationRoot + '"'), '-executeMethod', $entry, '-logFile', ('"' + $validationRoot + '/validation.log"'))
$validationProcess = Start-Process -FilePath $UnityPath -ArgumentList $unityArgs -WindowStyle Hidden -PassThru
$timeoutMs = if ($ActualScene) { 900000 } else { 240000 }
if (!$validationProcess.WaitForExit($timeoutMs)) {
    Stop-Process -Id $validationProcess.Id
    throw "Unity validation timed out. Inspect $validationRoot/validation.log."
}
exit $validationProcess.ExitCode
