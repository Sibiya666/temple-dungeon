@echo off
setlocal
for %%I in ("%~dp0..\..\task-tower") do set "tower=%%~fI"
set "TASK_TOWER_CONNECTIONS=%tower%\runtime\connections.json"
set "TASK_TOWER_BEADS=%tower%\runtime\dialoid-beads.json"
if not exist "%TASK_TOWER_BEADS%" (
    echo Missing Dialoid Beads configuration: "%TASK_TOWER_BEADS%" 1>&2
    exit /b 1
)
if not exist "%TASK_TOWER_CONNECTIONS%" (
    echo Missing Task Tower connections file: "%TASK_TOWER_CONNECTIONS%" 1>&2
    exit /b 1
)
call "%tower%\overlay\start-tower.cmd"
