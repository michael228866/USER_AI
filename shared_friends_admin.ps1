# Admin tool: review friends lists uploaded from the manager to Discord and
# merge the accepted ones into shared_friends.txt, then push it to GitHub.
# Needs the read-only bot token in ~\.discord_bot_token and git in PATH.
Add-Type -AssemblyName System.Windows.Forms, System.Drawing
$ErrorActionPreference = 'Stop'
$Repo = $PSScriptRoot
$SharedPath = Join-Path $Repo 'shared_friends.txt'
$Channel = '1559612735740841996'
# Discord answers 403 (code 40333) without a bot-style User-Agent.
$UA = 'DiscordBot (https://github.com, 1.0)'
$TokenPath = Join-Path $env:USERPROFILE '.discord_bot_token'

function Get-Ids([string]$text, [switch]$Lua) {
    $pattern = if ($Lua) { '\[\s*\d+\s*\]\s*=\s*(\d+)' } else { '(?m)^\s*(\d+)\s*(?:#.*)?$' }
    # Same range the AI and the manager accept as player IDs.
    [regex]::Matches($text, $pattern) | ForEach-Object { [long]$_.Groups[1].Value } |
        Where-Object { $_ -ge 100000 -and $_ -le 10000000 } | Select-Object -Unique
}

function Invoke-Git([string[]]$gitArgs) {
    $out = & git -C $Repo @gitArgs 2>&1
    if ($LASTEXITCODE -ne 0) { throw "git $($gitArgs -join ' ') 失敗：`n$out" }
}

function Get-Uploads {
    $token = (Get-Content $TokenPath -Raw).Trim([char]0xFEFF, ' ', "`r", "`n")
    $headers = @{ Authorization = "Bot $token" }
    $messages = Invoke-RestMethod -UserAgent $UA -Headers $headers "https://discord.com/api/v10/channels/$Channel/messages?limit=100"
    $shared = @(Get-Ids ([IO.File]::ReadAllText($SharedPath)))
    foreach ($m in $messages) {
        if ($m.content -notlike '好友名單上傳*' -or $m.attachments.Count -eq 0) { continue }
        $bytes = (Invoke-WebRequest -UseBasicParsing -UserAgent $UA $m.attachments[0].url).Content
        $text = if ($bytes -is [byte[]]) { [Text.Encoding]::UTF8.GetString($bytes) } else { [string]$bytes }
        $ids = @(Get-Ids $text -Lua)
        [pscustomobject]@{
            Time = ([datetime]$m.timestamp).ToLocalTime().ToString('MM-dd HH:mm')
            Note = $m.content
            Total = $ids.Count
            New = @($ids | Where-Object { $shared -notcontains $_ })
        }
    }
}

$form = New-Object Windows.Forms.Form -Property @{ Text = '共用好友名單審核'; Width = 760; Height = 520; StartPosition = 'CenterScreen'; Font = New-Object Drawing.Font('Microsoft JhengHei UI', 10) }
$list = New-Object Windows.Forms.ListView -Property @{ View = 'Details'; FullRowSelect = $true; MultiSelect = $false; HideSelection = $false; Left = 10; Top = 10; Width = 430; Height = 410; Anchor = 'Top,Bottom,Left' }
[void]$list.Columns.Add('上傳時間', 110); [void]$list.Columns.Add('總人數', 80); [void]$list.Columns.Add('新增', 70); [void]$list.Columns.Add('說明', 160)
$box = New-Object Windows.Forms.TextBox -Property @{ Multiline = $true; ReadOnly = $true; ScrollBars = 'Vertical'; Left = 450; Top = 10; Width = 285; Height = 410; Anchor = 'Top,Bottom,Left,Right' }
$refresh = New-Object Windows.Forms.Button -Property @{ Text = '重新整理'; Left = 10; Top = 430; Width = 110; Height = 34; Anchor = 'Bottom,Left' }
$accept = New-Object Windows.Forms.Button -Property @{ Text = '接受並更新'; Left = 625; Top = 430; Width = 110; Height = 34; Anchor = 'Bottom,Right'; Enabled = $false }
$status = New-Object Windows.Forms.Label -Property @{ Left = 130; Top = 438; Width = 480; Height = 24; Anchor = 'Bottom,Left,Right' }
$form.Controls.AddRange(@($list, $box, $refresh, $accept, $status))
$script:uploads = @()

function Load-List {
    $form.Cursor = 'WaitCursor'; $status.Text = '讀取中…'; $list.Items.Clear(); $box.Text = ''; $accept.Enabled = $false
    try {
        Invoke-Git @('pull', '-q')
        $script:uploads = @(Get-Uploads)
        foreach ($u in $script:uploads) {
            $item = New-Object Windows.Forms.ListViewItem($u.Time)
            [void]$item.SubItems.Add([string]$u.Total); [void]$item.SubItems.Add([string]$u.New.Count); [void]$item.SubItems.Add($u.Note)
            if ($u.New.Count -eq 0) { $item.ForeColor = [Drawing.Color]::Gray }
            [void]$list.Items.Add($item)
        }
        $count = @(Get-Ids ([IO.File]::ReadAllText($SharedPath))).Count
        $status.Text = "共用名單目前 $count 人；找到 $($script:uploads.Count) 份上傳。"
    } catch { $status.Text = '讀取失敗'; [Windows.Forms.MessageBox]::Show($_.Exception.Message, '錯誤') | Out-Null }
    $form.Cursor = 'Default'
}

$list.add_SelectedIndexChanged({
    if ($list.SelectedIndices.Count -eq 0) { $box.Text = ''; $accept.Enabled = $false; return }
    $u = $script:uploads[$list.SelectedIndices[0]]
    $box.Text = if ($u.New.Count -eq 0) { '沒有新的 ID，全部已在共用名單。' } else { "新增 $($u.New.Count) 個：`r`n" + ($u.New -join "`r`n") }
    $accept.Enabled = $u.New.Count -gt 0
})

$accept.add_Click({
    $u = $script:uploads[$list.SelectedIndices[0]]
    if ([Windows.Forms.MessageBox]::Show("把 $($u.New.Count) 個 ID 加入共用名單並推送到 GitHub？", '確認', 'YesNo') -ne 'Yes') { return }
    try {
        Invoke-Git @('pull', '-q')
        $text = [IO.File]::ReadAllText($SharedPath)
        $existing = @(Get-Ids $text)
        $add = @($u.New | Where-Object { $existing -notcontains $_ })
        # Keep one ID per line: finish the last line before appending.
        if ($text.Length -gt 0 -and -not $text.EndsWith("`n")) { $text += "`r`n" }
        $text += (($add | ForEach-Object { "$_`r`n" }) -join '')
        [IO.File]::WriteAllText($SharedPath, $text, (New-Object Text.UTF8Encoding($false)))
        $check = @(Get-Ids ([IO.File]::ReadAllText($SharedPath)))
        if ($check.Count -ne $existing.Count + $add.Count) { throw "寫入後人數不對（$($check.Count)），已停止，未推送。請用 git checkout shared_friends.txt 還原。" }
        Invoke-Git @('add', 'shared_friends.txt')
        Invoke-Git @('commit', '-q', '-m', "Update shared friends list (+$($add.Count))")
        Invoke-Git @('push', '-q')
        [Windows.Forms.MessageBox]::Show("已加入 $($add.Count) 個，共用名單現在 $($check.Count) 人。`n公會成員按「下載共用名單」就會拿到。", '完成') | Out-Null
    } catch { [Windows.Forms.MessageBox]::Show($_.Exception.Message, '錯誤') | Out-Null }
    Load-List
})

$refresh.add_Click({ Load-List })
$form.add_Shown({ Load-List })
[void]$form.ShowDialog()
