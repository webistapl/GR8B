param(
    [ValidateSet('Validate','Probe','Issues','Project','Views','Verify','PullRequest')][string]$Mode = 'Validate',
    [string]$DocumentationRef = ''
)
$ErrorActionPreference = 'Stop'
$backlogPath = Join-Path $PSScriptRoot 'backlog.json'
$syncPath = Join-Path $PSScriptRoot 'github-sync.json'
$data = Get-Content -LiteralPath $backlogPath -Raw -Encoding UTF8 | ConvertFrom-Json
$sync = Get-Content -LiteralPath $syncPath -Raw -Encoding UTF8 | ConvertFrom-Json
if ($data.repository -ne 'webistapl/GR8B' -or $sync.repository -ne $data.repository) { throw 'Unexpected target repository.' }
$byId = @{}
foreach ($item in $data.items) {
    if ($byId.ContainsKey($item.id)) { throw ('Duplicate backlog id: ' + $item.id) }
    $byId[$item.id] = $item
}
$allowedParents = @{'Epic'='';'Feature'='Epic';'User Story'='Feature';'Task'='User Story'}
foreach ($item in $data.items) {
    if (!$allowedParents.ContainsKey($item.type)) { throw ('Unknown type: ' + $item.id) }
    if ($item.parent) {
        if (!$byId.ContainsKey($item.parent) -or $byId[$item.parent].type -ne $allowedParents[$item.type]) { throw ('Invalid parent: ' + $item.id) }
    } elseif ($item.type -ne 'Epic') { throw ('Missing parent: ' + $item.id) }
    foreach ($dep in $item.dependsOn) { if (!$byId.ContainsKey($dep) -or $dep -eq $item.id) { throw ('Invalid dependency: ' + $item.id) } }
    if ($item.type -in @('User Story','Task') -and @($item.acceptance).Count -eq 0) { throw ('Missing acceptance: ' + $item.id) }
}
$visited = @{}; $active = @{}
function Test-Dependency([string]$id) {
    if ($active.ContainsKey($id)) { throw ('Dependency cycle: ' + $id) }
    if ($visited.ContainsKey($id)) { return }
    $active[$id] = $true
    foreach ($dep in $byId[$id].dependsOn) { Test-Dependency $dep }
    $active.Remove($id); $visited[$id] = $true
}
foreach ($item in $data.items) { Test-Dependency $item.id }
if ($Mode -eq 'Validate') { Write-Output ('VALID: ' + $data.items.Count + ' items; hierarchy, criteria and dependency DAG checked.'); exit 0 }
if (!$DocumentationRef -and $sync.PSObject.Properties['documentationRef']) { $DocumentationRef = $sync.documentationRef }
if ($Mode -eq 'Issues' -and !$DocumentationRef) { throw 'Issues publication requires a published documentation commit via -DocumentationRef.' }

function Save-Sync {
    $sync | Add-Member -NotePropertyName updatedAtUtc -NotePropertyValue ([DateTime]::UtcNow.ToString('o')) -Force
    $syncJson = $sync | ConvertTo-Json -Depth 35
    $tempPath = $syncPath + '.tmp'
    [IO.File]::WriteAllText($tempPath, $syncJson, (New-Object Text.UTF8Encoding($false)))
    Move-Item -LiteralPath $tempPath -Destination $syncPath -Force
}
function Set-SyncItem([string]$id, $remote) {
    $record = [pscustomobject]@{number=$remote.number;id=$remote.id;nodeId=$remote.node_id;url=$remote.html_url}
    $sync.items | Add-Member -NotePropertyName $id -NotePropertyValue $record -Force
    Save-Sync
}

$gitCmd = Get-Command git -ErrorAction SilentlyContinue
if (!$gitCmd) {
    $gitDir = 'C:/Program Files/Microsoft Visual Studio/2022/Community/Common7/IDE/CommonExtensions/Microsoft/TeamFoundation/Team Explorer/Git/cmd'
    if (!(Test-Path -LiteralPath (Join-Path $gitDir 'git.exe'))) { throw 'Git not found. Configure GitHub credentials outside this script.' }
    $env:PATH = $gitDir + [IO.Path]::PathSeparator + $env:PATH
}
$env:GIT_TERMINAL_PROMPT = '0'; $env:GCM_INTERACTIVE = 'Never'
$token = $env:GH_TOKEN
if (!$token) { $token = $env:GITHUB_TOKEN }
if (!$token) {
    $ghCmd = Get-Command gh -ErrorAction SilentlyContinue
    if ($ghCmd) { $token = & $ghCmd.Source auth token --hostname github.com 2>$null }
}
if (!$token) {
    $credentialLines = @("protocol=https`nhost=github.com`n`n" | git credential fill 2>$null)
    foreach ($line in $credentialLines) { if ($line.StartsWith('password=')) { $token = $line.Substring(9) } }
    $credentialLines = $null
}
if (!$token) { throw 'GitHub authentication unavailable. No token is written to disk or printed.' }
$headers = @{Authorization=('Bearer ' + $token);Accept='application/vnd.github+json';'User-Agent'='Gr8B-backlog-sync';'X-GitHub-Api-Version'='2022-11-28'}
function Api([string]$method,[string]$path,$body=$null) {
    $parameters = @{Method=$method;Uri=('https://api.github.com' + $path);Headers=$headers;TimeoutSec=45;ErrorAction='Stop'}
    if ($null -ne $body) { $parameters.Body = [Text.Encoding]::UTF8.GetBytes(($body | ConvertTo-Json -Depth 35 -Compress)); $parameters.ContentType = 'application/json; charset=utf-8' }
    try { $result = Invoke-RestMethod @parameters }
    catch {
        $status = if ($_.Exception.Response) { [int]$_.Exception.Response.StatusCode } else { 'NETWORK' }
        throw ('GitHub request failed (' + $status + '): ' + $method + ' ' + $path + '. Check authentication/permissions; persisted sync permits resuming.')
    }
    if ($method -ne 'GET') { Start-Sleep -Milliseconds 1100 }
    return $result
}
function Graph([string]$query,$variables=@{}) {
    $result = Api 'POST' '/graphql' @{query=$query;variables=$variables}
    if ($result.errors) { throw ('GraphQL error: ' + (($result.errors | ForEach-Object {$_.message}) -join ' | ')) }
    return $result.data
}
$repo = Api 'GET' ('/repos/' + $data.repository)
if (!$repo.has_issues) { throw 'Issues are disabled; script does not change repository settings.' }
$sync | Add-Member -NotePropertyName documentationRef -NotePropertyValue $DocumentationRef -Force
if ($Mode -eq 'Probe') {
    $probe = Graph 'query($owner:String!,$repo:String!){viewer{login id} repository(owner:$owner,name:$repo){id viewerPermission} user(login:$owner){id projectsV2(first:30){nodes{id title url number}}}}' @{owner='webistapl';repo='GR8B'}
    [pscustomobject]@{repository=$repo.full_name;private=$repo.private;push=$repo.permissions.push;viewer=$probe.viewer.login;permission=$probe.repository.viewerPermission;projects=@($probe.user.projectsV2.nodes | Select-Object id,title,url,number)} | ConvertTo-Json -Depth 6
    exit 0
}

function Item-Reference([string]$id) {
    $remoteProperty = $sync.items.PSObject.Properties[$id]
    if ($remoteProperty) { return ('[' + $id + '](' + $remoteProperty.Value.url + ')') }
    return $id
}
function Item-Body($item) {
    $lines = @(('<!-- gr8b-backlog:' + $item.id + ' -->'),'',('**Backlog ID:** ' + $item.id),('**Type:** ' + $item.type),('**Priority:** ' + $item.priority),('**Release:** ' + $item.release),'',$item.description)
    if ($item.parent) { $lines += @('',('**Parent:** ' + (Item-Reference $item.parent))) }
    $lines += @('','## Acceptance criteria','')
    if ($item.type -in @('Epic','Feature')) {
        $lines += 'Complete the child items, their acceptance criteria and required reviews. Do not mark the parent Done from a plan alone.'
    } else { foreach ($criterion in $item.acceptance) { $lines += ('- [ ] ' + $criterion) } }
    $lines += @('','## Dependencies','')
    if (@($item.dependsOn).Count) { foreach ($dependency in $item.dependsOn) { $lines += ('- ' + (Item-Reference $dependency)) } }
    else { $lines += 'No implementation dependencies listed.' }
    if ($item.type -eq 'Task') { $lines += ('The parent story acceptance criteria and readiness gates also apply: ' + (Item-Reference $item.parent) + '.') }
    if (@($item.gates).Count) { $lines += @('','## Readiness gates',''); foreach ($gate in $item.gates) { $lines += ('- ' + $gate) } }
    if (@($item.exclusions).Count) { $lines += @('','## Out of scope',''); foreach ($exclusion in $item.exclusions) { $lines += ('- ' + $exclusion) } }
    $lines += @('','## Specification','')
    $sources = if ($item.PSObject.Properties['source'] -and @($item.source).Count) { $item.source } else { @('Gr8B/docs/backlog/README.md','Gr8B/docs/analiza/04-procesy-docelowe-AX2012.md') }
    foreach ($source in $sources) { $lines += ('- [' + $source + '](https://github.com/' + $data.repository + '/blob/' + $DocumentationRef + '/' + $source + ')') }
    if ($item.PSObject.Properties['references'] -and @($item.references).Count) { $lines += ('Related audit/process references: ' + ($item.references -join ', ')) }
    $lines += @('','## Delivery and review','','Claude Code implements a small scoped PR with this backlog ID and verification evidence. Codex reviews the diff and evidence. Parent acceptance and unresolved business gates remain binding. No production deployment or real database changes are implied by this issue.')
    return ($lines -join "`n")
}

if ($Mode -eq 'Issues') {
    $remoteByBacklog = @{}; $page = 1
    do {
        $pageItems = @(Api 'GET' ('/repos/' + $data.repository + '/issues?state=all&per_page=100&page=' + $page))
        foreach ($issue in $pageItems) {
            if ($issue.pull_request) { continue }
            $match = [regex]::Match([string]$issue.body,'<!-- gr8b-backlog:([A-Z]+-\d+) -->')
            if ($match.Success) {
                $key = $match.Groups[1].Value
                if ($remoteByBacklog.ContainsKey($key)) { throw ('Duplicate remote marker: ' + $key) }
                $remoteByBacklog[$key] = $issue
            }
        }
        $page++
    } while ($pageItems.Count -eq 100)
    $labels = @(
        @{name='type:epic';color='5319e7'},@{name='type:feature';color='1d76db'},@{name='type:story';color='0e8a16'},@{name='type:task';color='c5def5'},
        @{name='priority:p0';color='b60205'},@{name='priority:p1';color='d93f0b'},@{name='priority:p2';color='fbca04'},
        @{name='readiness:ready';color='0e8a16'},@{name='readiness:planned';color='d4c5f9'},@{name='readiness:backlog';color='ededed'}
    )
    foreach ($release in $data.releases) { $labels += @{name=('release:' + $release.id.ToLowerInvariant());color='bfdadc'} }
    $existingLabels = @(Api 'GET' ('/repos/' + $data.repository + '/labels?per_page=100'))
    foreach ($label in $labels) { if ($existingLabels.name -notcontains $label.name) { $null = Api 'POST' ('/repos/' + $data.repository + '/labels') $label } }
    $milestones = @(Api 'GET' ('/repos/' + $data.repository + '/milestones?state=all&per_page=100'))
    $milestoneByRelease = @{}
    foreach ($release in $data.releases) {
        $matching = @($milestones | Where-Object title -eq $release.title)
        if ($matching.Count -gt 1) { throw 'Duplicate release milestones.' }
        $milestone = if ($matching.Count) { $matching[0] } else { Api 'POST' ('/repos/' + $data.repository + '/milestones') @{title=$release.title;description='Ordered delivery scope; no due date or estimate implied.'} }
        $milestoneByRelease[$release.id] = $milestone.number
    }
    $types = @{'Epic'='epic';'Feature'='feature';'User Story'='story';'Task'='task'}
    foreach ($type in @('Epic','Feature','User Story','Task')) {
        foreach ($item in @($data.items | Where-Object type -eq $type)) {
            if ($remoteByBacklog.ContainsKey($item.id)) { Set-SyncItem $item.id $remoteByBacklog[$item.id]; Write-Output ('EXISTS ' + $item.id); continue }
            $issueLabels = @(('type:' + $types[$item.type]), ('priority:' + $item.priority.ToLowerInvariant()), ('readiness:' + $item.readiness.ToLowerInvariant()))
            $body = @{title=('[' + $item.id + '] ' + $item.title);body=(Item-Body $item);labels=$issueLabels}
            if ($milestoneByRelease.ContainsKey($item.release)) { $body.milestone = $milestoneByRelease[$item.release]; $body.labels += ('release:' + $item.release.ToLowerInvariant()) }
            if ($item.parent) { $body.parent_issue_id = $sync.items.PSObject.Properties[$item.parent].Value.id }
            $created = Api 'POST' ('/repos/' + $data.repository + '/issues') $body
            Set-SyncItem $item.id $created
            Write-Output ('CREATED ' + $item.id + ' #' + $created.number)
        }
    }
    # Native parent support is verified; missing links are added explicitly.
    foreach ($parent in @($data.items | Where-Object {$_.type -ne 'Task'})) {
        $children = @($data.items | Where-Object parent -eq $parent.id)
        if (!$children.Count) { continue }
        $parentNumber = $sync.items.PSObject.Properties[$parent.id].Value.number
        $remoteChildren = @(Api 'GET' ('/repos/' + $data.repository + '/issues/' + $parentNumber + '/sub_issues?per_page=100'))
        foreach ($child in $children) {
            $childRecord = $sync.items.PSObject.Properties[$child.id].Value
            if ($remoteChildren.id -notcontains $childRecord.id) { $null = Api 'POST' ('/repos/' + $data.repository + '/issues/' + $parentNumber + '/sub_issues') @{sub_issue_id=$childRecord.id} }
        }
    }
    # Resolve forward story dependencies after all issues exist.
    foreach ($item in @($data.items | Where-Object type -eq 'User Story')) {
        if ($remoteByBacklog.ContainsKey($item.id)) { continue }
        $number = $sync.items.PSObject.Properties[$item.id].Value.number
        $null = Api 'PATCH' ('/repos/' + $data.repository + '/issues/' + $number) @{body=(Item-Body $item)}
    }
    $sync.publicationStatus = 'IssuesPublished'; Save-Sync
    Write-Output ('ISSUES_PUBLISHED ' + $data.items.Count)
}

if ($Mode -eq 'Project') {
    if (@($sync.items.PSObject.Properties).Count -ne $data.items.Count) { throw 'Publish all issues before Projects.' }
    $ownerData = Graph 'query($login:String!){user(login:$login){id projectsV2(first:50){nodes{id title url number}}}}' @{login='webistapl'}
    $projects = @($ownerData.user.projectsV2.nodes | Where-Object title -eq $data.projectTitle)
    if ($projects.Count -gt 1) { throw 'Multiple matching Projects; choose explicitly.' }
    if ($projects.Count) { $project = $projects[0] }
    else { $createdProject = Graph 'mutation($input:CreateProjectV2Input!){createProjectV2(input:$input){projectV2{id title url number}}}' @{input=@{ownerId=$ownerData.user.id;title=$data.projectTitle}}; $project = $createdProject.createProjectV2.projectV2 }
    $sync.project = $project; Save-Sync
    $null = Graph 'mutation($input:UpdateProjectV2Input!){updateProjectV2(input:$input){projectV2{id public}}}' @{input=@{projectId=$project.id;public=$false}}
    $repoNode = Graph 'query{repository(owner:"webistapl",name:"GR8B"){id}}'
    $null = Graph 'mutation($input:LinkProjectV2ToRepositoryInput!){linkProjectV2ToRepository(input:$input){repository{id}}}' @{input=@{projectId=$project.id;repositoryId=$repoNode.repository.id}}
    $fieldData = Graph 'query($id:ID!){node(id:$id){... on ProjectV2{fields(first:100){nodes{... on ProjectV2Field{id name} ... on ProjectV2SingleSelectField{id name options{id name}}}}}}}' @{id=$project.id}
    $fieldMap = @{}
    foreach ($field in $fieldData.node.fields.nodes) { if ($field.name) { $fieldMap[$field.name] = $field } }
    $fieldSpecs = @(
        @{name='Work type';options=@('Epic','Feature','User Story','Task')},
        @{name='Priority';options=@('P0','P1','P2')},
        @{name='Release';options=@('Roadmap','R0','R1','R2','R3','R4')},
        @{name='Readiness';options=@('Backlog','Ready','Planned')}
    )
    foreach ($spec in $fieldSpecs) {
        if ($fieldMap.ContainsKey($spec.name)) { continue }
        $options = @($spec.options | ForEach-Object {@{name=$_;color='GRAY';description=$_}})
        $fieldResult = Graph 'mutation($input:CreateProjectV2FieldInput!){createProjectV2Field(input:$input){projectV2Field{... on ProjectV2SingleSelectField{id name options{id name}}}}}' @{input=@{projectId=$project.id;dataType='SINGLE_SELECT';name=$spec.name;singleSelectOptions=$options}}
        $fieldMap[$spec.name] = $fieldResult.createProjectV2Field.projectV2Field
    }
    $projectItems = @(); $cursor = $null
    do {
        $pageData = Graph 'query($id:ID!,$cursor:String){node(id:$id){... on ProjectV2{items(first:100,after:$cursor){nodes{id content{... on Issue{id}}} pageInfo{hasNextPage endCursor}}}}}' @{id=$project.id;cursor=$cursor}
        $projectItems += $pageData.node.items.nodes; $cursor = $pageData.node.items.pageInfo.endCursor
    } while ($pageData.node.items.pageInfo.hasNextPage)
    $projectByIssue = @{}
    foreach ($projectItem in $projectItems) { if ($projectItem.content.id) { $projectByIssue[$projectItem.content.id] = $projectItem.id } }
    foreach ($item in $data.items) {
        $syncItem = $sync.items.PSObject.Properties[$item.id].Value
        $issueNode = $syncItem.nodeId
        if ($projectByIssue.ContainsKey($issueNode)) {
            if ($syncItem.PSObject.Properties['projectFieldsInitialized'] -and $syncItem.projectFieldsInitialized) { Write-Output ('PROJECT_EXISTS ' + $item.id); continue }
            $projectItemId = $projectByIssue[$issueNode]
        } else {
            $add = Graph 'mutation($input:AddProjectV2ItemByIdInput!){addProjectV2ItemById(input:$input){item{id}}}' @{input=@{projectId=$project.id;contentId=$issueNode}}
            $projectItemId = $add.addProjectV2ItemById.item.id
        }
        $values = @{'Work type'=$item.type;'Priority'=$item.priority;'Release'=$item.release;'Readiness'=$item.readiness}
        $mutations = @(); $variables = @{project=$project.id;item=$projectItemId}; $declarations = @('$project:ID!','$item:ID!'); $ordinal = 0
        foreach ($name in @('Work type','Priority','Release','Readiness')) {
            $field = $fieldMap[$name]; $option = @($field.options | Where-Object name -eq $values[$name])
            if ($option.Count -ne 1) { throw ('Missing project option: ' + $name) }
            $fieldVar = 'f' + $ordinal; $optionVar = 'o' + $ordinal
            $variables[$fieldVar] = $field.id; $variables[$optionVar] = $option[0].id
            $declarations += ('$' + $fieldVar + ':ID!'); $declarations += ('$' + $optionVar + ':String!')
            $mutations += ('m' + $ordinal + ':updateProjectV2ItemFieldValue(input:{projectId:$project,itemId:$item,fieldId:$' + $fieldVar + ',value:{singleSelectOptionId:$' + $optionVar + '}}){projectV2Item{id}}')
            $ordinal++
        }
        $null = Graph ('mutation(' + ($declarations -join ',') + '){' + ($mutations -join ' ') + '}') $variables
        $syncItem | Add-Member -NotePropertyName projectItemId -NotePropertyValue $projectItemId -Force
        $syncItem | Add-Member -NotePropertyName projectFieldsInitialized -NotePropertyValue $true -Force
        Save-Sync
        Write-Output ('PROJECT_ADDED ' + $item.id)
    }
    $sync.publicationStatus = 'IssuesAndProjectPublished'; Save-Sync
    Write-Output ('PROJECT_URL ' + $project.url)
}

if ($Mode -eq 'Views') {
    if (!$sync.project) { throw 'Create the Project before its views.' }
    $viewSetup = Graph 'query($id:ID!){node(id:$id){... on ProjectV2{views(first:50){nodes{id name number layout filter}} fields(first:100){nodes{... on ProjectV2Field{id name} ... on ProjectV2SingleSelectField{id name}}}}}}' @{id=$sync.project.id}
    $visibleFields = @{}
    foreach ($field in $viewSetup.node.fields.nodes) { if ($field.name) { $visibleFields[$field.name] = $field.id } }
    $orderedVisible = @()
    foreach ($name in @('Title','Work type','Status','Priority','Release','Readiness','Assignees')) { if ($visibleFields.ContainsKey($name)) { $orderedVisible += $visibleFields[$name] } }
    $viewSpecs = @(
        @{name='01 Full backlog';layout='TABLE_LAYOUT';filter=''},
        @{name='02 User stories';layout='TABLE_LAYOUT';filter='label:"type:story" is:open'},
        @{name='03 Ready tasks';layout='TABLE_LAYOUT';filter='label:"type:task" readiness:Ready is:open'},
        @{name='04 Delivery board';layout='BOARD_LAYOUT';filter='label:"type:story" is:open'},
        @{name='05 R0 foundation';layout='TABLE_LAYOUT';filter='label:"release:r0" is:open'}
    )
    $savedViews = @()
    foreach ($spec in $viewSpecs) {
        $matching = @($viewSetup.node.views.nodes | Where-Object name -eq $spec.name)
        if ($matching.Count -gt 1) { throw ('Duplicate project view: ' + $spec.name) }
        if ($matching.Count) { $view = $matching[0] }
        else {
            $viewInput = @{projectId=$sync.project.id;name=$spec.name;layout=$spec.layout}
            if ($spec.layout -eq 'TABLE_LAYOUT') { $viewInput.configuration = @{visibleFieldIds=$orderedVisible} }
            $viewResult = Graph 'mutation($input:CreateProjectV2ViewInput!){createProjectV2View(input:$input){projectV2View{id name number layout filter}}}' @{input=$viewInput}
            $view = $viewResult.createProjectV2View.projectV2View
            $updatedView = Graph 'mutation($input:UpdateProjectV2ViewInput!){updateProjectV2View(input:$input){projectV2View{id name number layout filter}}}' @{input=@{viewId=$view.id;filter=$spec.filter}}
            $view = $updatedView.updateProjectV2View.projectV2View
        }
        $savedViews += $view
        Write-Output ('PROJECT_VIEW ' + $view.name)
    }
    $sync | Add-Member -NotePropertyName projectViews -NotePropertyValue $savedViews -Force
    Save-Sync
}
if ($Mode -eq 'Verify') {
    $remoteItems = @(); $page = 1
    do {
        $pageItems = @(Api 'GET' ('/repos/' + $data.repository + '/issues?state=all&per_page=100&page=' + $page))
        $remoteItems += @($pageItems | Where-Object {!$_.pull_request})
        $page++
    } while ($pageItems.Count -eq 100)
    $verifiedItems = 0
    foreach ($item in $data.items) {
        $marker = '<!-- gr8b-backlog:' + $item.id + ' -->'
        $matches = @($remoteItems | Where-Object {([string]$_.body).Contains($marker)})
        if ($matches.Count -ne 1) { throw ('Missing or duplicate remote marker: ' + $item.id) }
        $remoteItem = $matches[0]
        if (!$remoteItem.title.StartsWith('[' + $item.id + '] ') -or !$remoteItem.body.Contains("`n## Acceptance criteria`n")) { throw ('Invalid published body: ' + $item.id) }
        if ($item.type -in @('User Story','Task')) {
            foreach ($criterion in $item.acceptance) { if (!$remoteItem.body.Contains('- [ ] ' + $criterion)) { throw ('Missing acceptance criterion: ' + $item.id) } }
        }
        if (@($remoteItem.labels | Where-Object name -like 'type:*').Count -ne 1) { throw ('Invalid type label: ' + $item.id) }
        $verifiedItems++
    }
    $sync | Add-Member -NotePropertyName verifiedIssueBodies -NotePropertyValue $verifiedItems -Force
    $verified = 0
    foreach ($parent in @($data.items | Where-Object {$_.type -ne 'Task'})) {
        $children = @($data.items | Where-Object parent -eq $parent.id)
        $parentRecord = $sync.items.PSObject.Properties[$parent.id]
        if (!$parentRecord) { throw ('Missing published item: ' + $parent.id) }
        $remoteChildren = @(Api 'GET' ('/repos/' + $data.repository + '/issues/' + $parentRecord.Value.number + '/sub_issues?per_page=100'))
        foreach ($child in $children) {
            $childRecord = $sync.items.PSObject.Properties[$child.id]
            if (!$childRecord -or $remoteChildren.id -notcontains $childRecord.Value.id) { throw ('Missing native hierarchy: ' + $child.id) }
            $verified++
        }
    }
    $sync | Add-Member -NotePropertyName verifiedHierarchyEdges -NotePropertyValue $verified -Force
    Save-Sync
    Write-Output ('VERIFIED_NATIVE_HIERARCHY_EDGES ' + $verified)
    if ($sync.project) {
        $projectCheck = Graph 'query($id:ID!){node(id:$id){... on ProjectV2{id url public items{totalCount}}}}' @{id=$sync.project.id}
        if ($projectCheck.node.items.totalCount -ne $data.items.Count) { throw 'Project item count differs from backlog.' }
        if ($projectCheck.node.public) { throw 'Project visibility is not private.' }
        $verifiedFields = 0; $cursor = $null
        do {
            $fieldCheck = Graph 'query($id:ID!,$cursor:String){node(id:$id){... on ProjectV2{items(first:100,after:$cursor){nodes{content{... on Issue{id}} fieldValues(first:30){nodes{... on ProjectV2ItemFieldSingleSelectValue{name field{... on ProjectV2SingleSelectField{name}}}}}} pageInfo{hasNextPage endCursor}}}}}' @{id=$sync.project.id;cursor=$cursor}
            foreach ($projectItem in $fieldCheck.node.items.nodes) {
                $matchingItem = @($data.items | Where-Object { $sync.items.PSObject.Properties[$_.id].Value.nodeId -eq $projectItem.content.id })
                if ($matchingItem.Count -ne 1) { throw 'Unexpected Project item.' }
                $expectedFields = @{'Work type'=$matchingItem[0].type;'Priority'=$matchingItem[0].priority;'Release'=$matchingItem[0].release;'Readiness'=$matchingItem[0].readiness}
                foreach ($name in $expectedFields.Keys) {
                    $actualField = @($projectItem.fieldValues.nodes | Where-Object { $_.field.name -eq $name })
                    if ($actualField.Count -ne 1 -or $actualField[0].name -ne $expectedFields[$name]) { throw ('Unexpected Project field: ' + $name) }
                    $verifiedFields++
                }
            }
            $cursor = $fieldCheck.node.items.pageInfo.endCursor
        } while ($fieldCheck.node.items.pageInfo.hasNextPage)
        $sync | Add-Member -NotePropertyName verifiedProjectItems -NotePropertyValue $projectCheck.node.items.totalCount -Force
        $sync | Add-Member -NotePropertyName verifiedProjectFields -NotePropertyValue $verifiedFields -Force
        Save-Sync
        Write-Output ('VERIFIED_PROJECT_ITEMS ' + $projectCheck.node.items.totalCount)
        Write-Output ('VERIFIED_PROJECT_FIELDS ' + $verifiedFields)
    }
}
if ($Mode -eq 'PullRequest') {
    $branchName = 'docs/erp-backlog-20261212'
    $existingPrs = @(Api 'GET' ('/repos/' + $data.repository + '/pulls?state=open&head=webistapl:' + $branchName))
    if ($existingPrs.Count -gt 1) { throw 'Multiple matching pull requests.' }
    if ($existingPrs.Count) { $pullRequest = $existingPrs[0] }
    else {
        $prLines = @(
            'Defines the agreed AX2012-style ERP processes and an actionable backlog: 6 epics, 14 features, 31 user stories and 62 tasks.',
            '',
            'Scope: separate companies and numbering, fresh PostgreSQL Code First database, CRM and sales, project delivery, partial fulfillment, working sales documents and Comarch ERP Optima export. KSeF and historical data migration are excluded.',
            '',
            'First Claude Code work: US-001 / TSK-001 (administration authorization, CSRF and safe administrator bootstrap).',
            '',
            'Validation: unique IDs, correct four-level hierarchy, acyclic dependencies, acceptance criteria for every story/task, valid documentation links and PowerShell syntax. Remote publication receipts and verification are in Gr8B/docs/backlog/github-sync.json.',
            '',
            'Existing local application changes are excluded. This PR changes documentation and the backlog publisher only; it does not deploy or migrate the application.',
            '',
            ('Backlog: https://github.com/' + $data.repository + '/issues?q=is%3Aissue+is%3Aopen')
        )
        $pullRequest = Api 'POST' ('/repos/' + $data.repository + '/pulls') @{title='docs: define AX2012-style ERP processes and actionable backlog';head=$branchName;base=$repo.default_branch;draft=$true;body=($prLines -join "`n")}
    }
    if ($sync.project -and !([string]$pullRequest.body).Contains($sync.project.url)) {
        $extra = @('', '', ('Project: ' + $sync.project.url), 'First implementation work: #21 / #52. These issues are not completed by this documentation PR.') -join "`n"
        $pullRequest = Api 'PATCH' ('/repos/' + $data.repository + '/pulls/' + $pullRequest.number) @{body=($pullRequest.body + $extra)}
    }
    $sync | Add-Member -NotePropertyName pullRequest -NotePropertyValue ([pscustomobject]@{number=$pullRequest.number;url=$pullRequest.html_url;draft=$pullRequest.draft}) -Force
    Save-Sync
    Write-Output ('PULL_REQUEST_URL ' + $pullRequest.html_url)
}
$headers.Clear(); $token = $null
