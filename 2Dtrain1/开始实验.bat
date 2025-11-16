@echo off
setlocal

set /p ID=Participant ID: 
set /p AGE=Age: 
set /p SEX=Sex (M/F): 
set /p BALLEXP=Ball Game Experience (0-100): 
set /p GAMEEXP=3D Game Experience (0-100): 
set /p DAY=Session Day (1+): 
set /p GROUP=Group (1/2): 

:: Replace train-1.exe with your executable name
start "" "%~dp0train-1.exe" --id="%ID%" --age="%AGE%" --sex="%SEX%" --ballexp="%BALLEXP%" --gameexp="%GAMEEXP%" --day="%DAY%" --group="%GROUP%"

endlocal