# Battery Check

Battery Check is a small Windows desktop app that helps people read a Windows battery report. It opens an administrator Command Prompt, copies the report command, and analyzes the HTML report locally.

The app opens maximized, keeps the main content centered on wide displays, and uses the full available width for the report and summary cards.

## Use the app

1. Download and run `BatteryCheck.exe`.
2. Click **Open Administrator Command Prompt**. Approve the Windows prompt if it appears.
3. If `battery-report.html` is already on your Desktop, delete the old file first. In the new window, paste the command that Battery Check copied, then press Enter. Windows saves the new report there.
4. Return to Battery Check, check the report location shown below the analyze button, then click **Select and Analyze Report** and choose that file.

You can also copy the command yourself and run it in an Administrator Command Prompt. The app does not need administrator access to analyze a report.

## What it reports

- Estimated capacity health, calculated as full-charge capacity divided by design capacity
- Full-charge capacity, design capacity, and battery cycle count when Windows provides it
- Historical capacity readings that are far above the design capacity
- A plain-language assessment based on the reported capacity

Capacity is only one part of battery condition. Runtime depends on workload, and this app does not run a hardware test. Report data stays on the computer; the app does not upload it.

## Build from source

The project uses Windows Forms and the .NET Framework C# compiler included with Windows developer tools. The application manifest enables crisp rendering at Windows display scaling settings. From a Developer Command Prompt, run:

```bat
csc /nologo /target:winexe /win32manifest:app.manifest /out:BatteryCheck.exe /reference:System.Windows.Forms.dll /reference:System.Drawing.dll BatteryCheck.cs
```

## License

MIT. See [LICENSE](LICENSE).
