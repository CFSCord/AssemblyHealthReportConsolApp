@echo off
SETLOCAL ENABLEDELAYEDEXPANSION

REM ============================================================================
REM Assembly Health Report Launcher - External Batch Mode
REM ============================================================================
REM Sets up NX environment and passes arguments to the application
REM ============================================================================

REM ============================================================================
REM SECTION 1: NX ENVIRONMENT CONFIGURATION
REM ============================================================================

SET NX_VERSION=2406
SET UGII_BASE_DIR=C:\Siemens\NX%NX_VERSION%
SET UGII_ROOT_DIR=%UGII_BASE_DIR%

REM Set application directory (where this batch file is located)
SET APP_DIR=%~dp0
SET APP_NAME=AssemblyHealthReportConsolApp
SET APP_EXE=%APP_DIR%%APP_NAME%.exe

REM ============================================================================
REM SECTION 2: NX PATH AND ENVIRONMENT VARIABLES
REM ============================================================================

REM Add NX directories to PATH
SET PATH=%UGII_BASE_DIR%\NXBIN;%UGII_BASE_DIR%\NXBIN\managed;%PATH%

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
REM SECTION 4: BASIC VALIDATION
REM ============================================================================

REM Check if no arguments provided
IF "%~1"=="" (
    ECHO ERROR: Part number is required.
    ECHO.
    ECHO Usage: %~nx0 ^<PartNumber^> [Options]
    ECHO.
    ECHO Examples:
    ECHO   %~nx0 "C:\Parts\Assembly.prt"
    ECHO   %~nx0 @DB/2229228/02
    ECHO   %~nx0 2229228/02
    ECHO.
    ECHO For detailed help, run: %~nx0 help
    EXIT /B 1
)

REM Check for help request
IF /I "%~1"=="help" GOTO :ShowHelp
IF /I "%~1"=="/h" GOTO :ShowHelp
IF /I "%~1"=="/?" GOTO :ShowHelp
IF /I "%~1"=="-h" GOTO :ShowHelp
IF /I "%~1"=="--help" GOTO :ShowHelp

REM Check if NX is installed
IF NOT EXIST "%UGII_BASE_DIR%\NXBIN\run_dotnet_nxopen.exe" (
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

REM ============================================================================
REM SECTION 5: SIMPLE MODE DETECTION (for display only)
REM ============================================================================

SET PART_ARG=%~1
SET RUN_MODE=Unknown

REM Simple detection for display purposes only
ECHO.%PART_ARG% | FINDSTR /I /C:".prt" >nul
IF !ERRORLEVEL! EQU 0 (
    SET RUN_MODE=Native
)

ECHO.%PART_ARG% | FINDSTR /B /C:"@DB/" >nul
IF !ERRORLEVEL! EQU 0 (
    SET RUN_MODE=Managed
)

ECHO.%PART_ARG% | FINDSTR /C:"/" >nul
IF !ERRORLEVEL! EQU 0 (
    IF "!RUN_MODE!"=="Unknown" SET RUN_MODE=Managed
)

IF "!RUN_MODE!"=="Unknown" SET RUN_MODE=Native

REM ============================================================================
REM SECTION 6: DISPLAY CONFIGURATION
REM ============================================================================

ECHO ============================================================================
ECHO Assembly Health Report - Starting (External Batch Mode)
ECHO ============================================================================
ECHO.
ECHO Configuration:
ECHO   NX Version:     %NX_VERSION%
ECHO   NX Install:     %UGII_BASE_DIR%
ECHO   Part:           %PART_ARG%
ECHO   Detected Mode:  !RUN_MODE!
ECHO   Application:    %APP_EXE%
ECHO.

REM ============================================================================
REM SECTION 7: LAUNCH APPLICATION
REM ============================================================================

ECHO Launching application in external batch mode (no NX UI)...
ECHO.

REM Pass ALL arguments directly to the application
REM The application will handle all parsing and validation
"%UGII_BASE_DIR%\NXBIN\run_dotnet_nxopen.exe" "%APP_EXE%" %*

REM Capture exit code
SET EXIT_CODE=!ERRORLEVEL!

REM ============================================================================
REM SECTION 8: REPORT RESULTS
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

EXIT /B !EXIT_CODE!

REM ============================================================================
REM HELP SUBROUTINE
REM ============================================================================

:ShowHelp
ECHO Launching help...
"%UGII_BASE_DIR%\NXBIN\run_dotnet_nxopen.exe" "%APP_EXE%" help
EXIT /B 0