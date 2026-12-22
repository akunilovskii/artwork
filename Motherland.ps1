[CmdletBinding()]
param(
    [Parameter(Position=0)][string]$Command = 'status',
    [Parameter(Position=1)][string]$Value,
    [int]$PlayerId
)

$ErrorActionPreference = 'Stop'
if (!$PlayerId) {
    $pipes = [System.IO.Directory]::GetFiles("\\.\pipe\")
    $players = @(Get-Process -Name Artwork.Win -ErrorAction SilentlyContinue | Where-Object {
        $pipes -contains "\\.\pipe\Artwork.Motherland.$($_.Id)"
    })
    if ($players.Count -ne 1) { throw 'Open Motherland with --control or specify -PlayerId for one running player.' }
    $PlayerId = $players[0].Id
}
$pipe = [System.IO.Pipes.NamedPipeClientStream]::new('.', "Artwork.Motherland.$PlayerId", [System.IO.Pipes.PipeDirection]::InOut, [System.IO.Pipes.PipeOptions]::Asynchronous, [System.Security.Principal.TokenImpersonationLevel]::Identification)
try {
    $pipe.Connect(3000)
    $data = [System.Text.Encoding]::UTF8.GetBytes(("$Command $Value").Trim() + [Environment]::NewLine)
    $pipe.Write($data,0,$data.Length)
    $reader = [System.IO.StreamReader]::new($pipe)
    $response = $reader.ReadLineAsync()
    if (!$response.Wait(60000)) { throw 'Player response timed out.' }
    if (!$response.Result) { throw 'No response from Artwork.' }
    $result = $response.Result | ConvertFrom-Json
    if ($result -isnot [array] -and $result.error) { throw $result.error }
    $result
} finally {
    $pipe.Dispose()
}
