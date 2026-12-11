[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
function Invoke-Checked([string]$Tool, [string[]]$Arguments) {
    & $Tool @Arguments
    if ($LASTEXITCODE) { throw "$Tool failed with code $LASTEXITCODE" }
}
try {
    $repo = 'AgathF/HockeyOffice'
    $url = "https://github.com/$repo.git"
    $remote = (Invoke-Checked git @('remote','get-url','--push','origin')).Trim()
    if ($remote -cne $url) { throw 'Unexpected origin push URL. Inspect git remote -v before continuing.' }
    $visibility = Invoke-Checked gh @('repo','view',$repo,'--json','visibility','--jq','.visibility')
    if ($visibility -cne 'PRIVATE') { throw 'Verified private GitHub repository required.' }
    $v = (Get-Content VERSION -Raw).Trim()
    $release = "v$v"
    Invoke-Checked git @('merge-base','--is-ancestor',$release,'main')
    Invoke-Checked git @('fetch','--no-tags','origin')
    $remoteRefs = @(Invoke-Checked git @('ls-remote','--heads','--tags','origin'))
    $branches = @(Invoke-Checked git @('for-each-ref','--format=%(refname)','refs/heads/'))
    $tags = @(Invoke-Checked git @('for-each-ref','--format=%(refname)','refs/tags/'))
    foreach ($line in $remoteRefs) {
        $hash,$ref = $line -split '\s+',2
        if ($branches -contains $ref) {
            git merge-base --is-ancestor $hash $ref
            if ($LASTEXITCODE) { throw "Remote $ref has additional history. Merge it locally and re-run." }
        } elseif ($tags -contains $ref) {
            if ((git rev-parse $ref) -cne $hash) { throw "Different existing tag $ref. Review required." }
        }
    }
    # Publish historical tags separately to give the current release its own push event.
    $history = @($tags | Where-Object { $_ -ne "refs/tags/$release" })
    Invoke-Checked git (@('push','--atomic','origin') + $branches + $history)
    Invoke-Checked gh @('repo','edit',$repo,'--default-branch','main','--enable-issues')
    Invoke-Checked git @('push','origin',"refs/tags/$release")
    $state = Invoke-Checked gh @('api',"repos/$repo/branches/main",'--jq','.protected')
    if ($state -eq 'false') {
        $settings = '{"required_status_checks":{"strict":true,"contexts":["Windows build and tests"]},"enforce_admins":true,"required_pull_request_reviews":{"required_approving_review_count":1,"dismiss_stale_reviews":true},"restrictions":null,"allow_force_pushes":false,"allow_deletions":false}'
        $settings | gh api --method PUT "repos/$repo/branches/main/protection" --input - --silent
        if ($LASTEXITCODE) { throw 'Code pushed. GitHub declined the protection request. Check repository admin permissions and plan.' }
    } else { Write-Output 'Existing branch protection retained. Review required checks in Settings > Branches.' }
    Invoke-Checked git @('ls-remote','origin','refs/heads/main','refs/heads/develop',"refs/tags/$release")
    Invoke-Checked gh @('repo','view',$repo,'--json','visibility,hasIssuesEnabled,defaultBranchRef')
    Write-Output "Follow the Windows workflow for $release in Actions. The release appears after its tests pass."
} finally { Pop-Location }
