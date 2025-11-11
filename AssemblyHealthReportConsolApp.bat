@echo off
SETLOCAL ENABLEDELAYEDEXPANSION

REM ============================================================================
REM Assembly Health Report Launcher
REM ============================================================================
REM This batch file sets up the NX environment and launches the
REM AssemblyHealthReport application in batch mode (no UI).
REM
REM USAGE:
REM   AssemblyHealthReport.bat <PartNumber> [Options]
REM
REM EXAMPLES:
REM   AssemblyHealthReport.bat 2229228/02
REM   AssemblyHealthReport.bat 12345-A.prt
REM   AssemblyHealthReport.bat PartNumber=2229228/02 LoadOption="Fully Load"
REM ============================================================================

REM ============================================================================
REM SECTION 1: NX ENVIRONMENT CONFIGURATION
REM ============================================================================
REM Configure these paths for your NX installation

SET NX_VERSION=2406
SET UGII_BASE_DIR=C:\Siemens\NX%NX_VERSION%
SET UGII_ROOT_DIR=%UGII_BASE_DIR%

REM Set application directory (where this batch file is located)
SET APP_DIR=%~dp0
SET APP_NAME=AssemblyHealthReport
SET APP_EXE=%APP_DIR%%APP_NAME%.exe

REM ============================================================================
REM SECTION 2: NX PATH AND ENVIRONMENT VARIABLES
REM ============================================================================

REM Add NX directories to PATH
SET PATH=%UGII_BASE_DIR%\NXBIN;%UGII_BASE_DIR%\UGII;%PATH%

REM Set NX temporary directory (for syslog, etc.)
IF "%UGII_TMP_DIR%"=="" SET UGII_TMP_DIR=%TEMP%

REM Set user directory
SET UGII_USER_DIR=%APP_DIR%

REM ============================================================================
REM SECTION 3: TEAMCENTER CONFIGURATION (Optional - Managed Mode)
REM ============================================================================
REM Uncomment and configure if using TeamCenter managed mode

REM SET TC_ROOT=C:\Program Files\Siemens\Teamcenter14
REM SET PATH=%TC_ROOT%\bin;%PATH%
REM SET TC_DATA=%USERPROFILE%\Teamcenter

REM ============================================================================
REM SECTION 4: APPLICATION DEFAULT SETTINGS
REM ============================================================================
REM These can be overridden by command-line arguments

REM Default part load option
SET DEFAULT_LOAD_OPTION=Partially Load Lightweight Display

REM Default part count enabled
SET DEFAULT_PART_COUNT=True

REM Default open DIAG components
SET DEFAULT_OPEN_DIAG=False

REM Default report output path (empty = temp directory)
SET DEFAULT_REPORT_PATH=

REM Default usage log path (empty = temp directory)
SET DEFAULT_USAGE_LOG=

REM ============================================================================
REM SECTION 5: ARGUMENT PARSING
REM ============================================================================

SET PART_NUMBER=
SET APP_ARGS=

REM Check if no arguments provided
IF "%~1"=="" (
    ECHO ERROR: Part number is required.
    ECHO.
    CALL :ShowUsage
    EXIT /B 1
)

REM Check for help request
IF /I "%~1"=="help" GOTO :ShowHelp
IF /I "%~1"=="/h" GOTO :ShowHelp
IF /I "%~1"=="/?" GOTO :ShowHelp
IF /I "%~1"=="-h" GOTO :ShowHelp
IF /I "%~1"=="--help" GOTO :ShowHelp

REM Parse arguments
:ParseArgs
IF "%~1"=="" GOTO :DoneParsing

SET ARG=%~1
SET ARG_LOWER=!ARG!

REM Check if argument contains = or :
ECHO !ARG! | FINDSTR /C:"=" >nul
IF !ERRORLEVEL! EQU 0 (
    REM Key=Value format
    FOR /F "tokens=1,* delims==" %%A IN ("!ARG!") DO (
        SET KEY=%%A
        SET VALUE=%%B
        CALL :ProcessKeyValue "!KEY!" "!VALUE!"
    )
) ELSE (
    ECHO !ARG! | FINDSTR /C:":" >nul
    IF !ERRORLEVEL! EQU 0 (
        REM Key:Value format
        FOR /F "tokens=1,* delims=:" %%A IN ("!ARG!") DO (
            SET KEY=%%A
            SET VALUE=%%B
            CALL :ProcessKeyValue "!KEY!" "!VALUE!"
        )
    ) ELSE (
        REM No key-value format - assume it's the part number
        IF "!PART_NUMBER!"=="" (
            SET PART_NUMBER=!ARG!
        ) ELSE (
            SET APP_ARGS=!APP_ARGS! !ARG!
        )
    )
)

SHIFT
GOTO :ParseArgs

:DoneParsing

REM ============================================================================
REM SECTION 6: VALIDATION
REM ============================================================================

REM Check if NX is installed
IF NOT EXIST "%UGII_BASE_DIR%\NXBIN\ugraf.exe" (
    ECHO ERROR: NX not found at: %UGII_BASE_DIR%
    ECHO.
    ECHO Please update the NX_VERSION variable in this batch file.
    EXIT /B 1
)

REM Check if application exists
IF NOT EXIST "%APP_EXE%" (
    ECHO ERROR: Application not found at: %APP_EXE%
    ECHO.
    ECHO Please ensure %APP_NAME%.exe is in the same directory as this batch file.
    EXIT /B 1
)

REM Check if part number was provided
IF "%PART_NUMBER%"=="" (
    ECHO ERROR: Part number is required.
    ECHO.
    CALL :ShowUsage
    EXIT /B 1
)

REM ============================================================================
REM SECTION 7: DISPLAY CONFIGURATION
REM ============================================================================

ECHO ============================================================================
ECHO Assembly Health Report - Starting
ECHO ============================================================================
ECHO.
ECHO Configuration:
ECHO   NX Version:     %NX_VERSION%
ECHO   NX Install:     %UGII_BASE_DIR%
ECHO   Part Number:    %PART_NUMBER%
ECHO   Application:    %APP_EXE%
ECHO   Arguments:      %APP_ARGS%
ECHO.

REM ============================================================================
REM SECTION 8: DETECT MODE (Native vs Managed)
REM ============================================================================

SET RUN_MODE=Unknown

REM Check if part ends with .prt (Native mode)
ECHO %PART_NUMBER% | FINDSTR /I /C:".prt" >nul
IF !ERRORLEVEL! EQU 0 (
    SET RUN_MODE=Native
    ECHO Detected Mode:  Native ^(file system^)
) ELSE (
    REM Check if part starts with @DB/ (Managed mode)
    ECHO %PART_NUMBER% | FINDSTR /B /C:"@DB/" >nul
    IF !ERRORLEVEL! EQU 0 (
        SET RUN_MODE=Managed
        ECHO Detected Mode:  Managed ^(TeamCenter^)
    ) ELSE (
        REM Check if part contains / (assume Managed mode for now)
        ECHO %PART_NUMBER% | FINDSTR /C:"/" >nul
        IF !ERRORLEVEL! EQU 0 (
            SET RUN_MODE=Managed
            ECHO Detected Mode:  Managed ^(TeamCenter - assumed^)
        ) ELSE (
            SET RUN_MODE=Native
            ECHO Detected Mode:  Native ^(assumed^)
        )
    )
)

ECHO.

REM ============================================================================
REM SECTION 9: LAUNCH APPLICATION
REM ============================================================================

ECHO Launching NX in batch mode...
ECHO.

REM Run ugraf.exe with -nx flag (batch mode, no UI)
"%UGII_BASE_DIR%\NXBIN\ugraf.exe" -nx "%APP_EXE%" %PART_NUMBER% %APP_ARGS%

REM Capture exit code
SET EXIT_CODE=!ERRORLEVEL!

REM ============================================================================
REM SECTION 10: REPORT RESULTS
REM ============================================================================

ECHO.
ECHO ============================================================================
IF !EXIT_CODE! EQU 0 (
    ECHO Assembly Health Report - Completed Successfully
) ELSE (
    ECHO Assembly Health Report - Failed with Error Code: !EXIT_CODE!
    ECHO.
    ECHO Check the following for error details:
    ECHO   1. Report file ^(see console output above^)
    ECHO   2. NX syslog: %UGII_TMP_DIR%\syslog
    ECHO   3. Usage log: %TEMP%\%APP_NAME%_UsageLog.txt
)
ECHO ============================================================================

REM Exit with the application's exit code
EXIT /B !EXIT_CODE!

REM ============================================================================
REM SUBROUTINES
REM ============================================================================

:ProcessKeyValue
SET KEY=%~1
SET VALUE=%~2

REM Remove quotes from key and value
SET KEY=!KEY:"=!
SET VALUE=!VALUE:"=!

REM Convert key to lowercase for comparison
SET KEY_LOWER=!KEY!
FOR %%A IN (A B C D E F G H I J K L M N O P Q R S T U V W X Y Z) DO SET KEY_LOWER=!KEY_LOWER:%%A=%%A!

REM Process known keys
IF /I "!KEY!"=="PartNumber" SET PART_NUMBER=!VALUE!
IF /I "!KEY!"=="Part" SET PART_NUMBER=!VALUE!

REM All other arguments are passed to the application
SET APP_ARGS=!APP_ARGS! !KEY!=!VALUE!

GOTO :EOF

:ShowUsage
ECHO Usage: AssemblyHealthReport.bat ^<PartNumber^> [Options]
ECHO.
ECHO Examples:
ECHO   Native mode:
ECHO     AssemblyHealthReport.bat 12345-A.prt
ECHO     AssemblyHealthReport.bat C:\Parts\Assembly.prt
ECHO.
ECHO   Managed mode:
ECHO     AssemblyHealthReport.bat @DB/2229228/02
ECHO     AssemblyHealthReport.bat 2229228/02
ECHO.
ECHO Options ^(Key=Value or Key:Value format^):
ECHO   PartNumber=^<value^>           Part to analyze
ECHO   PartLoadOption=^<value^>       Load option
ECHO   EnablePartCount=True^|False   Enable part counting ^(default: True^)
ECHO   EnableOpenDiag=True^|False    Enable DIAG component loading ^(default: False^)
ECHO   ReportPath=^<path^>            Output report path
ECHO   UsageLogPath=^<path^>          Usage log path
ECHO.
ECHO For detailed help, run: AssemblyHealthReport.bat help
GOTO :EOF

:ShowHelp
"%APP_EXE%" help
EXIT /B 0

ENDLOCAL