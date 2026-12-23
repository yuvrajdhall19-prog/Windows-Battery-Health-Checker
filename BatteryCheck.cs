using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace BatteryCheck
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }

    internal sealed class MainForm : Form
    {
        private readonly Panel contentPanel;
        private readonly TextBox commandBox;
        private readonly Label statusLabel;
        private readonly Label healthValueLabel;
        private readonly Label capacityLabel;
        private readonly RichTextBox summaryBox;
        private readonly string reportPath;

        private static readonly Color Navy = Color.FromArgb(25, 48, 74);
        private static readonly Color Blue = Color.FromArgb(28, 109, 184);
        private static readonly Color LightBlue = Color.FromArgb(235, 244, 252);
        private static readonly Color TextColor = Color.FromArgb(43, 52, 62);

        public MainForm()
        {
            Text = "Battery Check";
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.Sizable;
            MaximizeBox = true;
            MinimumSize = new Size(820, 760);
            ClientSize = new Size(1120, 820);
            WindowState = FormWindowState.Maximized;
            BackColor = Color.FromArgb(243, 246, 250);
            Font = new Font("Segoe UI", 10F, FontStyle.Regular);
            reportPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "battery-report.html");

            contentPanel = new Panel();
            contentPanel.BackColor = Color.White;
            contentPanel.Bounds = ClientRectangle;
            Controls.Add(contentPanel);

            Panel header = new Panel();
            header.Dock = DockStyle.Top;
            header.Height = 96;
            header.BackColor = Navy;
            Controls.Add(header);
            header.BringToFront();

            Label title = new Label();
            title.Text = "Battery Check";
            title.ForeColor = Color.White;
            title.Font = new Font("Segoe UI Semibold", 23F, FontStyle.Bold);
            title.Location = new Point(24, 14);
            title.AutoSize = true;
            header.Controls.Add(title);

            Label subtitle = new Label();
            subtitle.Text = "Create a Windows report, then get a clear battery health summary.";
            subtitle.ForeColor = Color.FromArgb(220, 231, 241);
            subtitle.Location = new Point(27, 58);
            subtitle.AutoSize = true;
            header.Controls.Add(subtitle);

            Label stepTitle = MakeLabel("1. Create a battery report", 26, 118, 18F, true);
            contentPanel.Controls.Add(stepTitle);

            Label instructions = MakeLabel(
                "Copy the command, open an Administrator Command Prompt, paste it, and press Enter.",
                28, 152, 10F, false);
            instructions.ForeColor = Color.FromArgb(92, 101, 111);
            contentPanel.Controls.Add(instructions);

            commandBox = new TextBox();
            commandBox.ReadOnly = true;
            commandBox.Text = BuildCommand(reportPath);
            commandBox.Location = new Point(28, 184);
            commandBox.Size = new Size(764, 32);
            commandBox.Font = new Font("Consolas", 9.5F);
            commandBox.BackColor = Color.FromArgb(247, 249, 251);
            commandBox.BorderStyle = BorderStyle.FixedSingle;
            commandBox.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            contentPanel.Controls.Add(commandBox);

            Button copyButton = MakeButton("Copy command", 28, 230, 145, 38, false);
            copyButton.Click += delegate
            {
                try
                {
                    Clipboard.SetText(commandBox.Text);
                    SetStatus("Command copied. Paste it into the Administrator Command Prompt and press Enter.");
                }
                catch (Exception ex)
                {
                    SetStatus("Could not copy the command: " + ex.Message);
                }
            };
            contentPanel.Controls.Add(copyButton);

            Button adminButton = MakeButton("Open Administrator Command Prompt", 185, 230, 270, 38, true);
            adminButton.Click += delegate
            {
                try
                {
                    Clipboard.SetText(commandBox.Text);
                    ProcessStartInfo startInfo = new ProcessStartInfo();
                    startInfo.FileName = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "cmd.exe");
                    startInfo.UseShellExecute = true;
                    startInfo.Verb = "runas";
                    Process.Start(startInfo);
                    SetStatus("The command is copied. In the Administrator Command Prompt, paste it and press Enter.");
                }
                catch (System.ComponentModel.Win32Exception ex)
                {
                    if (ex.NativeErrorCode == 1223)
                        SetStatus("Administrator access was cancelled. You can still copy the command and run it yourself.");
                    else
                        SetStatus("Could not open an Administrator Command Prompt: " + ex.Message);
                }
                catch (Exception ex)
                {
                    SetStatus("Could not open an Administrator Command Prompt: " + ex.Message);
                }
            };
            contentPanel.Controls.Add(adminButton);

            Label warningLabel = MakeLabel(
                "Before generating a new report, delete any existing battery-report.html from your Desktop.",
                28, 278, 9.5F, true);
            warningLabel.ForeColor = Color.FromArgb(157, 91, 20);
            warningLabel.MaximumSize = new Size(764, 28);
            contentPanel.Controls.Add(warningLabel);

            Label stepTwoTitle = MakeLabel("2. Open the report for analysis", 26, 322, 18F, true);
            contentPanel.Controls.Add(stepTwoTitle);

            Label stepTwoText = MakeLabel(
                "Choose the HTML report. Battery Check reads it on this PC and shows the results below.",
                28, 356, 10F, false);
            stepTwoText.ForeColor = Color.FromArgb(92, 101, 111);
            contentPanel.Controls.Add(stepTwoText);

            Button analyzeButton = MakeButton("Select and Analyze Report", 28, 390, 225, 42, true);
            analyzeButton.Click += delegate { ChooseAndAnalyzeReport(); };
            contentPanel.Controls.Add(analyzeButton);

            statusLabel = MakeLabel("Waiting for a battery report.", 266, 398, 9.5F, false);
            statusLabel.ForeColor = Color.FromArgb(80, 91, 103);
            statusLabel.MaximumSize = new Size(525, 44);
            contentPanel.Controls.Add(statusLabel);

            Label locationLabel = MakeLabel("Report location: " + reportPath, 28, 443, 9.5F, false);
            locationLabel.ForeColor = Color.FromArgb(80, 91, 103);
            locationLabel.MaximumSize = new Size(764, 36);
            contentPanel.Controls.Add(locationLabel);

            Panel resultCard = new Panel();
            resultCard.Location = new Point(28, 476);
            resultCard.Size = new Size(764, 145);
            resultCard.BackColor = LightBlue;
            resultCard.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            contentPanel.Controls.Add(resultCard);

            Label resultCaption = MakeLabel("ESTIMATED BATTERY HEALTH", 18, 15, 9F, true);
            resultCaption.ForeColor = Color.FromArgb(70, 90, 111);
            resultCard.Controls.Add(resultCaption);

            healthValueLabel = MakeLabel("—", 16, 35, 31F, true);
            healthValueLabel.ForeColor = Navy;
            resultCard.Controls.Add(healthValueLabel);

            capacityLabel = MakeLabel("Full charge and design capacity will appear here.", 18, 104, 9.5F, false);
            capacityLabel.ForeColor = Color.FromArgb(70, 90, 111);
            resultCard.Controls.Add(capacityLabel);

            Label detailsTitle = MakeLabel("Summary", 28, 635, 13F, true);
            contentPanel.Controls.Add(detailsTitle);

            summaryBox = new RichTextBox();
            summaryBox.ReadOnly = true;
            summaryBox.BorderStyle = BorderStyle.None;
            summaryBox.BackColor = Color.White;
            summaryBox.ForeColor = TextColor;
            summaryBox.Font = new Font("Segoe UI", 10F);
            summaryBox.Location = new Point(28, 663);
            summaryBox.Size = new Size(764, 85);
            summaryBox.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            summaryBox.ScrollBars = RichTextBoxScrollBars.Vertical;
            summaryBox.Text = "Your analysis will appear here after you open a report.\nBattery Check compares full-charge capacity with design capacity.";
            contentPanel.Controls.Add(summaryBox);

            Action updateLayout = delegate
            {
                int panelWidth = Math.Min(1400, Math.Max(820, ClientSize.Width));
                int left = Math.Max(0, (ClientSize.Width - panelWidth) / 2);
                contentPanel.Bounds = new Rectangle(left, 0, panelWidth, ClientSize.Height);
                int innerWidth = panelWidth - 56;
                commandBox.Width = innerWidth;
                resultCard.Width = innerWidth;
                summaryBox.Width = innerWidth;
                summaryBox.Height = Math.Max(85, ClientSize.Height - summaryBox.Top - 24);
                title.Left = left + 24;
                subtitle.Left = left + 27;
                warningLabel.MaximumSize = new Size(innerWidth, 32);
                locationLabel.MaximumSize = new Size(innerWidth, 36);
                statusLabel.MaximumSize = new Size(Math.Max(250, panelWidth - 295), 44);
            };
            Resize += delegate { updateLayout(); };
            updateLayout();
            Shown += delegate
            {
                updateLayout();
                commandBox.SelectionStart = 0;
                commandBox.SelectionLength = 0;
            };
        }

        private static string BuildCommand(string report)
        {
            return "powercfg /batteryreport /output \"" + report + "\"";
        }

        private static Label MakeLabel(string text, int x, int y, float size, bool bold)
        {
            Label label = new Label();
            label.Text = text;
            label.Location = new Point(x, y);
            label.AutoSize = true;
            label.Font = new Font(bold ? "Segoe UI Semibold" : "Segoe UI", size,
                bold ? FontStyle.Bold : FontStyle.Regular);
            label.ForeColor = TextColor;
            return label;
        }

        private static Button MakeButton(string text, int x, int y, int width, int height, bool primary)
        {
            Button button = new Button();
            button.Text = text;
            button.Location = new Point(x, y);
            button.Size = new Size(width, height);
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderSize = primary ? 0 : 1;
            button.FlatAppearance.BorderColor = Color.FromArgb(196, 205, 214);
            button.BackColor = primary ? Blue : Color.White;
            button.ForeColor = primary ? Color.White : TextColor;
            button.Font = new Font("Segoe UI Semibold", 9.5F, FontStyle.Bold);
            button.Cursor = Cursors.Hand;
            return button;
        }

        private void SetStatus(string message)
        {
            statusLabel.Text = message;
        }

        private void ChooseAndAnalyzeReport()
        {
            using (OpenFileDialog dialog = new OpenFileDialog())
            {
                dialog.Title = "Select a Windows battery report";
                dialog.Filter = "Battery report (*.html;*.htm)|*.html;*.htm|All files (*.*)|*.*";
                dialog.CheckFileExists = true;
                dialog.Multiselect = false;
                string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                if (Directory.Exists(desktop)) dialog.InitialDirectory = desktop;

                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    AnalyzeReport(dialog.FileName);
                }
            }
        }

        private void AnalyzeReport(string path)
        {
            try
            {
                string html = File.ReadAllText(path);
                string text = HtmlToPlainText(html);

                long design = ReadMwh(text, "DESIGN\\s+CAPACITY");
                long full = ReadMwh(text, "FULL\\s+CHARGE\\s+CAPACITY");
                if (design <= 0 || full <= 0)
                {
                    MessageBox.Show(this,
                        "I couldn't find the battery capacity fields in that file. Please choose a Windows battery-report HTML file.",
                        "Report not recognized", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                double health = 100.0 * full / design;
                string healthText = health.ToString("0.0") + "%";
                string cycleText = ReadCycleCount(text);
                string assessment;
                if (health >= 90.0)
                    assessment = "The reported battery capacity looks healthy. It is close to the battery's design capacity.";
                else if (health >= 80.0)
                    assessment = "Some capacity wear is present. The battery may still be fine, though runtime can be shorter than when new.";
                else if (health >= 70.0)
                    assessment = "There is noticeable capacity wear. Expect shorter runtime; consider a replacement if that affects your use.";
                else
                    assessment = "The battery has substantial reported capacity loss. If runtime is poor, ask the laptop maker or a repair shop about replacement.";

                healthValueLabel.Text = healthText;
                capacityLabel.Text = "Full charge: " + FormatMwh(full) + " mWh     |     Design: " + FormatMwh(design) + " mWh";

                string summary = "Assessment: " + assessment + Environment.NewLine +
                    "Health estimate: " + healthText + " (" + FormatMwh(full) + " mWh full charge / " + FormatMwh(design) + " mWh design)" + Environment.NewLine +
                    "Cycle count: " + cycleText + Environment.NewLine +
                    "Runtime varies with brightness, apps, and workload. This is a capacity estimate, not a hardware diagnostic.";

                int unusualHistoryCount = CountUnusualHistoryValues(html, design);
                if (unusualHistoryCount > 0)
                {
                    summary += Environment.NewLine +
                        "Report note: " + unusualHistoryCount.ToString() +
                        " historical period" + (unusualHistoryCount == 1 ? " has" : "s have") +
                        " capacity readings more than 20% above the current design capacity. Those records look inconsistent; use the current figures above for the health estimate.";
                }

                summaryBox.Text = summary;
                SetStatus("Analyzed: " + path);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "I couldn't read that report.\n\n" + ex.Message,
                    "Could not read report", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static string HtmlToPlainText(string html)
        {
            string safe = Regex.Replace(html, @"(?is)<(script|style)\b.*?</\1\s*>", " ");
            safe = Regex.Replace(safe, @"(?is)<!--.*?-->", " ");
            safe = Regex.Replace(safe, @"<[^>]*>", " ");
            safe = System.Net.WebUtility.HtmlDecode(safe);
            return Regex.Replace(safe, @"\s+", " ").Trim();
        }

        private static long ReadMwh(string text, string labelPattern)
        {
            Match match = Regex.Match(text,
                @"\b" + labelPattern + @"\s+([\d,\.\s]+?)\s*mWh\b",
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
            if (!match.Success) return 0;

            string digits = Regex.Replace(match.Groups[1].Value, @"[^0-9]", "");
            long value;
            if (Int64.TryParse(digits, out value)) return value;
            return 0;
        }

        private static string ReadCycleCount(string text)
        {
            Match match = Regex.Match(text, @"\bCYCLE\s+COUNT\s+([\d,]+|-)",
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
            if (!match.Success || match.Groups[1].Value == "-") return "Not reported by this battery";

            string digits = Regex.Replace(match.Groups[1].Value, @"[^0-9]", "");
            long count;
            return Int64.TryParse(digits, out count) ? count.ToString("N0") : "Not reported by this battery";
        }

        private static int CountUnusualHistoryValues(string html, long design)
        {
            Match section = Regex.Match(html,
                @"<h2\b[^>]*>\s*Battery\s+capacity\s+history\s*</h2>(.*?)<h2\b[^>]*>\s*Battery\s+life\s+estimates\s*</h2>",
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
            if (!section.Success) return 0;

            MatchCollection rows = Regex.Matches(section.Groups[1].Value,
                @"<tr\b[^>]*>(.*?)</tr>", RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.CultureInvariant);
            int count = 0;
            foreach (Match row in rows)
            {
                string rowText = HtmlToPlainText(row.Groups[1].Value);
                MatchCollection matches = Regex.Matches(rowText,
                    @"([\d][\d,.]*)\s*mWh\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
                if (matches.Count < 2) continue;

                long full = ParseMwh(matches[0].Groups[1].Value);
                long historicalDesign = ParseMwh(matches[1].Groups[1].Value);
                if (full > design * 1.2 || historicalDesign > design * 1.2) count++;
            }
            return count;
        }

        private static long ParseMwh(string number)
        {
            string digits = Regex.Replace(number, @"[^0-9]", "");
            long value;
            return Int64.TryParse(digits, out value) ? value : 0;
        }

        private static string FormatMwh(long value)
        {
            return value.ToString("N0");
        }
    }
}
