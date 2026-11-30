# Chạy 20 ca kiểm thử (dotnet test) rồi hiển thị từng trang để chụp ảnh đưa vào báo cáo.
param([switch]$NoPause, [int]$PerPage = 3, [switch]$NoSteps, [switch]$ShowExpected)

[Console]::OutputEncoding = [System.Text.Encoding]::UTF8
Set-Location $PSScriptRoot
$results = Join-Path $PSScriptRoot 'tests\TrafficFine.Tests\TestResults'
$trx = Join-Path $results 'kiemthu.trx'
if (Test-Path $trx) { Remove-Item $trx }

Write-Host 'Đang build và chạy 20 ca kiểm thử (dotnet test)...'
$started = Get-Date
$log = & dotnet test 'tests\TrafficFine.Tests' --nologo --filter 'Suite=Report' --logger 'trx;LogFileName=kiemthu.trx' --results-directory $results
if (-not (Test-Path $trx)) { $log | Write-Host; Write-Host 'Không chạy được kiểm thử.' -ForegroundColor Red; exit 1 }

[xml]$xml = Get-Content $trx -Raw -Encoding UTF8
$cases = foreach ($r in $xml.TestRun.Results.UnitTestResult) {
    $part = $r.testName -split '\|'
    $data = @{}
    $steps = @()
    foreach ($line in ($r.Output.StdOut -split "`r?`n")) {
        $kv = $line -split '\|', 2
        if ($kv.Count -ne 2) { continue }
        if ($kv[0] -eq 'STEP') { $steps += $kv[1] } else { $data[$kv[0]] = $kv[1] }
    }
    [pscustomobject]@{
        Ma = $part[0]; TV = $part[1]; UC = $part[2]; Ten = $part[3]
        TinhHuong = $data['SCENARIO']; Vao = $data['INPUT']
        MongDoi = $data['EXPECTED']; ThucTe = $data['ACTUAL']; Buoc = $steps
        Dat = ($r.outcome -eq 'Passed'); ThoiGian = $r.duration
    }
}
$cases = @($cases | Sort-Object Ma)
$pages = [math]::Ceiling($cases.Count / $PerPage)
$width = 100
$line = '=' * $width

# In văn bản dài, tự xuống dòng và thụt lề cho thẳng cột.
function Write-Wrapped([string]$label, [string]$text, [string]$color = 'Gray') {
    $indent = ' ' * ($label.Length)
    $max = $width - $label.Length
    $words = $text -split ' '
    $row = ''
    $first = $true
    foreach ($w in $words) {
        if (($row.Length + $w.Length + 1) -gt $max -and $row) {
            Write-Host ($(if ($first) { $label } else { $indent }) + $row) -ForegroundColor $color
            $first = $false; $row = $w
        } else { $row = if ($row) { "$row $w" } else { $w } }
    }
    Write-Host ($(if ($first) { $label } else { $indent }) + $row) -ForegroundColor $color
}

function Write-Items([string]$label, [string]$text, [string]$color) {
    Write-Host $label -ForegroundColor White
    foreach ($item in ($text -split '; ')) {
        $item = $item.Substring(0, 1).ToUpper() + $item.Substring(1)
        Write-Wrapped '      • ' $item $color
    }
}

function Write-Header([string]$right) {
    Write-Host $line -ForegroundColor DarkCyan
    Write-Host ('  KIỂM THỬ HỆ THỐNG QUẢN LÝ VÀ ĐỊNH GIÁ MỨC PHẠT GIAO THÔNG'.PadRight($width - $right.Length - 2) + $right) -ForegroundColor Cyan
    Write-Host ("  Thực hiện: $($started.ToString('HH:mm:ss dd/MM/yyyy'))  ·  .NET 8 / xUnit  ·  Bảng phạt: Config/fine_rules.json") -ForegroundColor DarkGray
    Write-Host $line -ForegroundColor DarkCyan
}

for ($p = 0; $p -lt $pages; $p++) {
    if (-not $NoPause) { Clear-Host }
    Write-Header "Trang $($p + 1)/$pages  "
    foreach ($c in ($cases | Select-Object -Skip ($p * $PerPage) -First $PerPage)) {
        $mark = if ($c.Dat) { '[ ĐẠT ]' } else { '[ KHÔNG ĐẠT ]' }
        $color = if ($c.Dat) { 'Green' } else { 'Red' }
        Write-Host ''
        Write-Host " $($c.Ma)  " -ForegroundColor Black -BackgroundColor Yellow -NoNewline
        Write-Host " $($c.Ten)" -ForegroundColor Yellow -NoNewline
        Write-Host "   ($($c.TV) · $($c.UC))" -ForegroundColor DarkGray
        Write-Wrapped '  Tình huống : ' $c.TinhHuong
        Write-Wrapped '  Dữ liệu vào: ' $c.Vao
        if ($ShowExpected) { Write-Items '  Kết quả mong đợi:' $c.MongDoi 'Gray' }
        Write-Items   '  Kết quả hệ thống:' $c.ThucTe 'White'
        if (-not $NoSteps -and $c.Buoc.Count -gt 0) {
            Write-Host '  Diễn giải của hệ thống:' -ForegroundColor DarkGray
            foreach ($s in $c.Buoc) { Write-Wrapped '      › ' $s 'DarkGray' }
        }
        Write-Host '  Đánh giá   : ' -NoNewline
        Write-Host $mark -ForegroundColor $color -NoNewline
        Write-Host ''
        Write-Host ('-' * $width) -ForegroundColor DarkGray
    }
    if (-not $NoPause) { [void](Read-Host 'Chụp ảnh xong, nhấn Enter để sang trang tiếp') }
}

$passed = @($cases | Where-Object Dat).Count
$tv1 = @($cases | Where-Object { $_.TV -eq 'TV1' -and $_.Dat }).Count
$tv2 = @($cases | Where-Object { $_.TV -eq 'TV2' -and $_.Dat }).Count
if (-not $NoPause) { Clear-Host }
Write-Header 'BẢNG TỔNG HỢP  '
Write-Host ('  {0,-5} {1,-4} {2,-16} {3,-60} {4}' -f 'Mã', 'TV', 'UC / BR', 'Nội dung kiểm thử', 'Kết quả') -ForegroundColor White
Write-Host ('-' * $width) -ForegroundColor DarkGray
foreach ($c in $cases) {
    $mark = if ($c.Dat) { 'ĐẠT' } else { 'KHÔNG ĐẠT' }
    $color = if ($c.Dat) { 'Green' } else { 'Red' }
    $ten = if ($c.Ten.Length -gt 59) { $c.Ten.Substring(0, 56) + '...' } else { $c.Ten }
    Write-Host ('  {0,-5} {1,-4} {2,-16} {3,-60} ' -f $c.Ma, $c.TV, $c.UC, $ten) -NoNewline
    Write-Host $mark -ForegroundColor $color
}
Write-Host $line -ForegroundColor DarkCyan
$sumColor = if ($passed -eq $cases.Count) { 'Green' } else { 'Red' }
Write-Host "  TỔNG: $passed/$($cases.Count) ca đạt   ·   TV1: $tv1/10   ·   TV2: $tv2/10   ·   tỉ lệ $([math]::Round(100 * $passed / $cases.Count))%" -ForegroundColor $sumColor
Write-Host $line -ForegroundColor DarkCyan
if ($passed -ne $cases.Count) { exit 1 }
