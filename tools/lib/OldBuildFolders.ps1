# Old build folders of tools/publish.ps1 (dot-sourced by it; its own file so a test can run it on a temporary folder, 0.1.75).
#
# Remove-OldBuildFolders -Parent <folder> -Prefix 'publish-' -Current <full paths> -KeepVersions 2
# Only the folders named <prefix><x.y.z> (a version, e.g. publish-0.1.75, release-0.1.100) are looked at, newest first by [version] (so
# 0.1.100 comes after 0.1.99): the newest -KeepVersions stay, the older ones are DELETED FOR GOOD (Remove-Item -Recurse -Force, on every
# system; developer, 1 Dec 2026: the published release is the copy that counts, a build folder is a program intermediate).
# Never touched: the folders of this run (-Current, full paths), and anything whose name is not exactly <prefix><x.y.z> (publish-yerel,
# release-yerel, olcum-*, publish-0.1.75-test...). Two are kept by default because the next release's delta package is cut from the
# previous release's full package (a local copy saves a download). Each deleted folder is written with its size.
function Remove-OldBuildFolders {
    param(
        [Parameter(Mandatory = $true)][string]$Parent,
        [Parameter(Mandatory = $true)][string]$Prefix,
        [string[]]$Current = @(),
        [ValidateRange(1, 1000)][int]$KeepVersions = 2
    )
    if (-not (Test-Path -LiteralPath $Parent -PathType Container)) { return }
    $separators = [char[]]@([char]92, [char]47)
    $keep = @($Current | Where-Object { $_ } | ForEach-Object { [IO.Path]::GetFullPath($_).TrimEnd($separators) })
    $pattern = '^' + [regex]::Escape($Prefix) + '(\d+\.\d+\.\d+)$'
    $versioned = @(Get-ChildItem -LiteralPath $Parent -Directory | Where-Object { $_.Name -match $pattern } |
        Sort-Object { [version]([regex]::Match($_.Name, $pattern).Groups[1].Value) } -Descending)
    $comparison = if ([Environment]::OSVersion.Platform -eq 'Win32NT') { [StringComparer]::OrdinalIgnoreCase } else { [StringComparer]::Ordinal }
    $old = @($versioned | Select-Object -Skip $KeepVersions | Where-Object {
            $full = [IO.Path]::GetFullPath($_.FullName).TrimEnd($separators)
            -not ($keep | Where-Object { $comparison.Equals($_, $full) })
        })
    foreach ($folder in $old) {
        $bytes = (Get-ChildItem -LiteralPath $folder.FullName -Recurse -File -Force -ErrorAction SilentlyContinue | Measure-Object -Property Length -Sum).Sum
        if ($null -eq $bytes) { $bytes = 0 }
        Remove-Item -LiteralPath $folder.FullName -Recurse -Force
        Write-Output ('Deleted old build folder: {0} ({1:N1} MB)' -f $folder.FullName, ($bytes / 1MB))
    }
}
