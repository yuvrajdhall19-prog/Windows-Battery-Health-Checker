# Battery Check

[![Download Battery Check for Windows](https://img.shields.io/badge/Download_for_Windows-Battery_Check-0078D4?style=for-the-badge&logo=windows)](https://github.com/yuvrajdhall19-prog/Windows-Battery-Health-Checker/releases/download/battery/BatteryCheck.exe)

A Windows desktop app that guides you through creating a Windows battery report, then explains the battery capacity figures in plain language.

> The download badge works after a GitHub Release is published with `BatteryCheck.exe` attached as a release asset.

## Features

- Copies the Windows battery-report command and can open an Administrator Command Prompt
- Shows the report's save location on your Desktop
- Analyzes a selected battery-report HTML file on your PC
- Calculates capacity health from full-charge capacity divided by design capacity
- Shows cycle count when Windows reports it
- Flags unusual historical capacity rows
- Keeps report data on your computer; the app does not upload it

## Download and use

1. Download `BatteryCheck.exe` from the [latest release](https://github.com/yuvrajdhall19-prog/Windows-Battery-Health-Checker/releases/download/battery/BatteryCheck.exe).
2. Run the app.
3. If an old `battery-report.html` file is already on your Desktop, delete it first.
4. Click **Open Administrator Command Prompt**. The app copies the command for you.
5. Paste the command in the new window and press Enter. The report is saved to the Desktop path shown in Battery Check.
6. Return to the app, click **Select and Analyze Report**, and choose that HTML file.

You can also click **Copy command** and open an Administrator Command Prompt yourself. Battery Check itself does not need administrator access to read a report.

## How the health estimate works

The app calculates:

```text
full-charge capacity / design capacity × 100
```

It displays the result rounded to one decimal place. For example, `59,170 mWh / 59,160 mWh` displays as `100.0%`.

This is a capacity estimate based on values in the Windows report. It is not a hardware diagnostic, and estimated runtime varies with workload, brightness, and apps. Cycle count may be unavailable on some laptops.

## Build from source

On Windows, use the .NET Framework C# compiler (`csc.exe`) from a Developer Command Prompt:

```bat
csc /nologo /target:winexe /win32manifest:app.manifest /out:BatteryCheck.exe /reference:System.Windows.Forms.dll /reference:System.Drawing.dll BatteryCheck.cs
```

## License

This project is licensed under the MIT License. See [LICENSE](LICENSE).


