# Assembly Health Report

## Overview

The **Assembly Health Report** is an NXOpen batch tool that analyzes NX assemblies and generates detailed performance and health reports. It can run in both **Native mode** (file system) and **Managed mode** (TeamCenter).

## Features

- **Assembly Load Time Analysis** - Measures time to load assembly and components
- **Part Count Statistics** - Counts total parts and identifies sub-assemblies
- **Reference Set Validation** - Detects improper reference sets (Empty, Entire Part)
- **Suppressed Part Detection** - Identifies suppressed components
- **Batch Mode Operation** - Runs without NX UI for automated workflows
- **Flexible Configuration** - Supports command-line, INI file, and batch file configuration

---

## Quick Start

### Native Mode (File System)
AssemblyHealthReport.bat C:\Parts\MyAssembly.prt (""C:\My Parts\My Assembly.prt"")

Or simply:
AssemblyHealthReport.bat ""2229228-02 My Assembly.prt"" (will check for Load Options Search Directories then search)


### Managed Mode (PDM or TeamCenter)
AssemblyHealthReport.bat @DB/2229228/02

Or simply:
AssemblyHealthReport.bat 2229228 (will assume and fixed to @DB/2229228)

---

## Usage

### Basic Syntax
AssemblyHealthReport.bat [PartNumber | PartNumber=<value>] [Options]

### Command-Line Options

All options support both `Key=Value` and `Key:Value` formats.

| Option | Description | Default |
|--------|-------------|---------|
| `PartNumber` | Part to analyze (required) | - |
| `PartLoadOption` | Component load strategy | `Partially Load Lightweight Display` |
| `EnablePartCount` | Enable part counting | `True` |
| `EnableOpenDiag` | Load DIAG components | `False` |
| `ReportPath` | Output report file path | `%TEMP%\AssemblyHealthReport_Report_<timestamp>.txt` |
| `UsageLogPath` | Usage log file path | `%TEMP%\AssemblyHealthReport_UsageLog.txt` |
| `IniPath` | Configuration file path | `<exe_dir>\AssemblyHealthReport.ini` |

---

## Load Options

Choose the appropriate load option based on your assembly size and analysis needs:

### 1. **Minimally Load Lightweight Display** ⚡ Fastest
- **Best for:** Very large assemblies (5000+ parts)
- **Memory usage:** Minimal
- **Graphics:** Lightweight representation
- **Use when:** Only timing and structure analysis needed

### 2. **Partially Load Lightweight Display** ⚡ Recommended (Default)
- **Best for:** Medium to large assemblies (100-5000 parts)
- **Memory usage:** Moderate
- **Graphics:** Balanced representation
- **Use when:** Standard health check and performance analysis

### 3. **Fully Load Lightweight Display** ⚡ Balanced
- **Best for:** Medium assemblies (100-1000 parts)
- **Memory usage:** Moderate-High
- **Graphics:** Full lightweight graphics
- **Use when:** Need better visual quality

### 4. **Partially Load** ⚡ Slower
- **Best for:** Small to medium assemblies (<500 parts)
- **Memory usage:** High
- **Graphics:** Partial geometry loaded
- **Use when:** Need some geometry data

### 5. **Fully Load** ⚡ Slowest
- **Best for:** Small assemblies (<100 parts)
- **Memory usage:** Very High
- **Graphics:** Full geometry loaded
- **Use when:** Need complete geometry access for analysis

---

## Examples

### Example 1: Basic Health Check (Native)
AssemblyHealthReport.bat MyAssembly.prt

### Example 2: Managed Mode with Custom Load Option
AssemblyHealthReport.bat 2229228/02 PartLoadOption="Fully Load"

### Example 3: Large Assembly (Optimized)
AssemblyHealthReport.bat MyLargeAssembly.prt PartLoadOption="Minimally Load Lightweight Display"

### Example 4: Custom Output Path
AssemblyHealthReport.bat MyAssembly.prt ReportPath="C:\Reports\MyReport.txt"

### Example 5: Disable Part Counting (Faster)
AssemblyHealthReport.bat MyAssembly.prt EnablePartCount="False"

### Example 6: Multiple Options
AssemblyHealthReport.bat MyAssembly.prt PartLoadOption="Fully Load" EnableOpenDiag="True" ReportPath="C:\Reports\MyReport.txt"

### Example 7: Uses All Defaults
AssemblyHealthReport.bat MyAssembly.prt

### Example 8: Overrides PartLoadOption, Keeps Other Defaults
AssemblyHealthReport.bat MyAssembly.prt PartLoadOption="Fully Load"


## Configuration File (Optional)

You can create an `AssemblyHealthReport.ini` file in the same directory as the executable to set default values.

### Example INI File

; Assembly Health Report Configuration PartLoadOption=Partially Load Lightweight Display EnablePartCount=True EnableOpenDiag=False

**Note:** Command-line arguments override INI file settings.

---

## Output Files

### 1. Health Report
- **Location:** `%TEMP%\AssemblyHealthReport_Report_<timestamp>.txt` (default)
- **Contains:**
  - User and system information
  - Assembly load times
  - Component load times
  - Part count statistics
  - Reference set warnings
  - Suppressed part warnings

### 2. Usage Log
- **Location:** `%TEMP%\AssemblyHealthReport_UsageLog.txt` (default)
- **Contains:**
  - Timestamp of each run
  - User and computer information
  - Part analyzed
  - Load options used

### 3. NX Syslog
- **Location:** `%UGII_TMP_DIR%\syslog` or `%TEMP%\syslog`
- **Contains:**
  - Detailed NX errors and warnings
  - Check this for troubleshooting

---

## Batch File Configuration

The `AssemblyHealthReport.bat` file contains several configuration sections:

### Section 1: NX Environment

SET NX_VERSION=2406 SET UGII_BASE_DIR=C:\Program Files\Siemens\NX %NX_VERSION%

### Section 3: TeamCenter Configuration (Optional)

REM SET TC_ROOT=C:\Program Files\Siemens\Teamcenter14 REM SET PATH=%TC_ROOT%\bin;%PATH%

Uncomment these lines if using TeamCenter managed mode.

### Section 4: Application Defaults

SET DEFAULT_LOAD_OPTION=Partially Load Lightweight Display SET DEFAULT_PART_COUNT=True 
SET DEFAULT_OPEN_DIAG=False

---

## Troubleshooting

### Error: "Unable to load DLL 'libuginit'"
**Cause:** NX environment variables not set properly.

**Fix:**
1. Verify `UGII_BASE_DIR` is set correctly in the batch file
2. Ensure NX is installed at the specified path
3. Check that NX version matches your installation

### Error: "Part not found"
**Cause:** Invalid part identifier or inaccessible file.

**Fix:**
- **Native mode:** Verify file path exists
- **Managed mode:** Ensure TeamCenter login and part exists in database

### Error: "TeamCenter login failed"
**Cause:** Not logged into TeamCenter.

**Fix:**
1. Login to TeamCenter before running the tool
2. Verify TeamCenter environment variables are set
3. Uncomment TeamCenter configuration in batch file

### Report shows errors
**Cause:** Various assembly or component issues.

**Fix:**
1. Check NX syslog for detailed error information
2. Verify all assembly components are accessible
3. Check for missing or suppressed parts
4. Review reference set warnings

---

## Scheduled Tasks

To run automatically using Windows Task Scheduler:

1. **Create Task:**
   - Open Task Scheduler
   - Create Basic Task
   - Name: "Assembly Health Report"

2. **Set Trigger:**
   - Daily, Weekly, or specific time

3. **Set Action:**
   - Action: Start a program
   - Program: `C:\Path\To\AssemblyHealthReport.bat`
   - Arguments: `2229228/02 ReportPath="C:\Reports\Daily.txt"`

4. **Configure Settings:**
   - Run whether user is logged in or not
   - Run with highest privileges (if needed)

---

## Best Practices

1. **Choose appropriate load option** based on assembly size
2. **Disable part counting** for very large assemblies to save time
3. **Review syslog** for detailed error information
4. **Use custom report paths** for organized output
5. **Test interactively** before scheduling automated runs
6. **Monitor usage log** to track tool utilization

---

## Technical Details

- **Language:** Visual Basic .NET
- **Framework:** NXOpen API
- **NX Version:** 2406+ (configurable)
- **Execution Mode:** Batch (no UI)
- **Exit Codes:**
  - `0` = Success
  - `1` = Error (see report/syslog for details)

---

## Support

For issues or questions:
1. Check this help file
2. Review NX syslog: `%UGII_TMP_DIR%\syslog`
3. Check usage log: `%TEMP%\AssemblyHealthReport_UsageLog.txt`
4. Contact your NX administrator

---

## Version History

- **1.0** - Initial release
  - Basic assembly health reporting
  - Native and managed mode support
  - Configurable load options
  - Part counting and warnings

---

## Additional Examples


