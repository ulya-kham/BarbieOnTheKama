param([ValidateSet("start","stop","check","connect")]$Action="check")
$ErrorActionPreference="Stop"
$pg="C:/Program Files/PostgreSQL/18/bin"
$root=Split-Path $PSScriptRoot
$data="$root/.local/data"
if (!(Test-Path "$data/PG_VERSION")) { throw "Local cluster missing. See Database/README.md" }
if ($Action -eq "start") {
    & "$pg/pg_ctl" -D $data -l "$root/.local/log" -o "-h 127.0.0.1 -p 55438" -w start
} elseif ($Action -eq "stop") {
    & "$pg/pg_ctl" -D $data -w stop
} else {
    $old=$env:PGPASSFILE
    $encoding=$env:PGCLIENTENCODING
    try {
        $env:PGPASSFILE="$root/.local/pgpass.conf"
        $env:PGCLIENTENCODING="UTF8"
        $options=@("-X","-w","-h","127.0.0.1","-p","55438","-U","kama","-d","barbie_on_the_kama")
        if ($Action -eq "check") {
            $options+=@("-v","ON_ERROR_STOP=1","-f","$PSScriptRoot/03_check.sql")
        }
        & "$pg/psql" @options
    } finally {
        $env:PGPASSFILE=$old
        $env:PGCLIENTENCODING=$encoding
    }
}
if ($LASTEXITCODE -ne 0) { throw "PostgreSQL operation failed" }
