# ✉️ CsvMail Sender

## CSV-based personalized email sender for Windows with templates, previews, SMTP profiles, and preflight checks

**CsvMail Sender sends personalized email from CSV data, with template tags, message previews, preflight checks, SMTP profiles, attachments, send scheduling, and safer send history handling.**

[Official Website](https://stayhomelab.net/en/what-is-csvmail-sender/) | [English](README.md) | [日本語](README.ja.md)

[Overview](#overview) ・ [Screenshots](#screenshots) ・ [Key Features](#key-features) ・ [Requirements](#requirements) ・ [Build](#build) ・ [Quick Start](#quick-start) ・ [Template Tags](#template-tags) ・ [SMTP Settings](#smtp-settings) ・ [Documentation](#documentation) ・ [Safety Notes](#safety-notes)

![version](https://img.shields.io/badge/version-1.0.4-blue)
![license](https://img.shields.io/badge/license-MIT-green)
![platform](https://img.shields.io/badge/platform-Windows-orange)
![app](https://img.shields.io/badge/app-WinForms-purple)
![language](https://img.shields.io/badge/language-C%23-blueviolet)
![csv](https://img.shields.io/badge/CSV-supported-brightgreen)
![smtp](https://img.shields.io/badge/SMTP-MailKit-lightgrey)

[![Ko-fi](https://img.shields.io/badge/Ko--fi-Support%20StayHomeLabNet-ff5e5b?style=for-the-badge&logo=kofi&logoColor=white)](https://ko-fi.com/stayhomelabnet)
[![Buy Me a Coffee](https://img.shields.io/badge/Buy%20Me%20a%20Coffee-Support%20StayHomeLabNet-ffdd00?style=for-the-badge&logo=buymeacoffee&logoColor=black)](https://buymeacoffee.com/stayhomelabnet)

**If CsvMail Sender is useful to you, please consider supporting the project.**

---

## Overview

CsvMail Sender is a Windows Forms app for sending personalized email from CSV data. It loads one CSV file or a folder of CSV files, replaces template tags with row values, previews generated messages, checks for problems before sending, and sends selected rows through SMTP.

Current version: `v1.0.4`

## Screenshots

![CsvMail Sender main window](docs/images/CsvMailSender.en.png)

![Mail Preview](docs/images/CsvMailSenderMailPreview.en.png)

## Key Features

- Load a single CSV file or a folder containing multiple CSV files.
- Detect common encodings, including UTF-8, UTF-8 with BOM, and Shift-JIS CP932.
- Reject duplicate or empty CSV headers before ambiguous data can be used.
- Reject malformed CSV such as unclosed quoted fields or unexpected characters after a closing quote.
- Warn when a CSV file has a large row count or file size.
- Preview CSV data and generated emails before sending.
- Use template tags such as `[[Name]]` and `[[Plan]]`.
- Use conditionals such as `[[if:Company]]...[[else]]...[[endif]]`, including nested conditionals.
- Use comparison conditionals such as `[[if:Language=JA]]...[[else]]...[[endif]]`.
- Insert tags from Available Tags or with `[[` autocomplete.
- Use fixed CC/BCC values or CC/BCC columns from the CSV.
- Attach common files or per-row files from an attachment column.
- Resolve relative attachment paths from the folder that contains the source CSV, and block unsafe traversal, external, or UNC paths in CSV attachment columns.
- Send text or HTML email, with automatic HTML encoding for CSV tag values in HTML mode.
- Sanitize HTML preview with a whitelist parser and block external navigation/URLs.
- Run Preflight Check for invalid/empty addresses, template syntax errors, unsafe attachment paths, missing tags, unresolved rendered tags, missing attachments, duplicates, same content for all rows, large BCC usage, and same-domain concentration.
- Export dry-run reports as CSV (with spreadsheet formula neutralization) or HTML.
- Review a final send summary before sending.
- Manage multiple SMTP profiles, including authentication-free SMTP relay settings, and reuse a single SMTP connection during batch sends.
- Test SMTP sending before bulk send.
- Control send speed with interval, per-minute limit, and same-domain wait.
- Show estimated total send time and estimated remaining time in preview and progress windows.
- Schedule sending for a future time.
- Pause, resume, stop, retry failed rows, export results, and open logs while sending.
- Cancel an active SMTP operation safely when Stop is pressed.
- Review send history, resend rows, delete selected history, delete all history, export results, and open logs.
- Configure send log privacy, including whether mail body, BCC addresses, full attachment paths, and old logs are retained.
- Keep template backups, compare versions, and restore previous templates.
- Save settings and templates with safer atomic writes.
- Switch between English and Japanese UI.
- Switch between Basic and Advanced UI modes.
- Export/import settings and open the settings file location.
- Check for, download (with SHA-256 verification), and apply app updates in-app (`Help > Check for Updates...`).

## Requirements

- Windows
- .NET 10 SDK for development
- Windows Forms

Main dependency:

- MailKit

## Build

Open `CsvMailSender.sln` in Visual Studio, or build from the command line:

```powershell
dotnet build "CsvMailSender.csproj"
```

Run the lightweight test project:

```powershell
dotnet run --project "CsvMailSender.Tests\CsvMailSender.Tests.csproj"
```

## What's New in v1.0.4

- Hardened HTML email generation by HTML-encoding CSV tag values automatically in HTML mode.
- Replaced the regex-based HTML preview sanitizer with a whitelist parser/serializer and blocked non-blank WebBrowser navigation.
- Restricted CSV attachment column paths to stay within the source CSV folder, blocking `..` traversal, external absolute paths, and UNC paths.
- Hardened settings import by stripping UNC paths, prompting to clear imported common attachment paths, avoiding automatic CSV reload on import, and replacing old templates only after new templates are validated and saved.
- Added spreadsheet formula neutralization (`=`, `+`, `-`, `@`, tab/newline prefixes) when exporting dry-run CSV reports and send results CSV files.
- Cleared stored encrypted SMTP passwords when `Use Authentication` is turned off.
- Fixed a UI modal lockup in `Send Progress` if send log creation or writing fails with an I/O error.
- Fixed template `Duplicate` so duplicating a template no longer overwrites the source template's draft slot and copies all template fields cleanly.
- Unified `CsvParser` into a single quote-aware state machine so mid-field quotes in unquoted cells and trailing spaces inside quoted cells are handled accurately.
- Prevented template backup filename collisions during rapid consecutive saves.
- Enforced send rate limits (`Interval`, `Max / Min`, `Same Domain Wait`) reliably even when invalid rows appear between valid rows.
- Unified email validation and recipient splitting on `MimeKit`, supporting quoted display names with commas (such as `"Yamada, Taro" <taro@example.com>`) and safe `From Name` overrides.
- Improved `Preflight Check` and dry-run HTML reports (added `Template Syntax Error` and `Unsafe Attachment Path` issues, removed duplicate `Empty To` + `Invalid Email` reporting, and kept info-only rows green in HTML reports).
- Reused a single SMTP connection across a batch send session (with automatic reconnect on disconnect), fixed CSV-folder-relative attachment existence rates in Tag Details, preserved `FileQuality` when filtering folder CSVs, localized `Mail Preview` status filtering, refreshed UI state after retrying/resending, and explicitly disposed dynamic WinForms controls and timers.
- Added in-app version updates (`Help > Check for Updates...`) inspired by Onigiri Editor: startup/periodic GitHub Releases checks, non-intrusive update banner, release notes viewer, architecture-aware binary download with URL allowlisting and SHA-256 verification, in-place self-replacement & restart (or apply on exit), version skipping, and quick update settings.

## What's New in v1.0.3

- Added comparison conditionals for template text such as `[[if:Language=JA]]...[[else]]...[[endif]]` and `[[if:Language!=JA]]...[[endif]]`.
- Comparison conditionals can be used in both Subject and Body, allowing one template to switch English/Japanese content from a CSV `Language` column.
- Updated bundled sample CSV and template files to demonstrate `Language=EN` and `Language=JA` branching.
- Updated README, release notes, and user manuals for v1.0.3.
- Added authentication-free SMTP support with `Use Authentication`.
- Fixed SMTP encryption labels to show `SSL/TLS` and `STARTTLS`.
- Added send-time estimates and remaining-time estimates to Mail Preview and Send Progress.
- Improved send-time estimation for interval, per-minute limits, and same-domain waits.
- Added selected-history deletion and all-history deletion to Send History.
- Added safer Stop behavior that cancels an active SMTP operation and still completes the progress workflow cleanly.
- Fixed CSV load failure handling so stale previously loaded CSV data is cleared after manual load failure.
- Fixed bundled sample CSV attachment paths for the CSV-folder-relative attachment behavior.
- Added send-before-attachment existence checks.
- Added relative attachment path resolution from the source CSV folder.
- Added empty CSV header rejection.
- Added safer send log filenames with millisecond timestamp and GUID.
- Added external URL blocking in HTML preview.
- Added atomic settings/template writes and safer template rename saving.
- Added profile persistence for send interval, per-minute limit, and same-domain wait.
- Added tests for samples, CSV load failure, SMTP authentication-free settings, send cancellation, history deletion, and template rename safety.
- Added privacy-safe send log defaults, send log retention settings, malformed CSV errors, stronger template syntax errors, expanded Preflight warnings, SMTP send-flow cleanup, stricter rate-limit semantics, and stronger HTML preview sanitizing.

## Quick Start

1. Open `Settings > SMTP Settings` and configure SMTP.
2. Click `Browse` to load a CSV file, or `Browse Folder` to load multiple CSV files.
3. Select the recipient column in `Email Column`.
4. Select or create a template in `Template Editor`.
5. Insert CSV tags into Subject or Body, for example `[[Name]]`.
6. Click `CSV Preview` to verify the raw data.
7. Click `Mail Preview` to verify rendered messages, attachments, and estimated send time.
8. Click `Preflight Check` to catch issues before sending.
9. Send one test row from Mail Preview.
10. Click `Start Send` and review the final send summary.

## Samples

The `samples` folder contains English and Japanese sample data.

| File | Purpose |
| --- | --- |
| `sample_recipients_utf8.csv` | English sample CSV |
| `sample_template_business_notice.txt` | English sample template text |
| `sample_template_business_notice.json` | English sample template JSON |
| `sample_recipients_utf8.ja.csv` | Japanese sample CSV |
| `sample_template_business_notice.ja.txt` | Japanese sample template text |
| `sample_template_business_notice.ja.json` | Japanese sample template JSON |
| `sample_attachment.txt` | Sample attachment file |

English sample columns:

```text
Email, Name, Company, Department, Title, Plan, Expiration Date, Language, CC, BCC, Attachment, Notes
```

Japanese sample columns:

```text
メール, 氏名, 会社名, 部署, 役職, プラン, 有効期限, 言語, CC, BCC, 添付ファイル, 備考
```

The bundled sample CSVs reference `sample_attachment.txt`. Relative attachment paths are resolved from the folder that contains the source CSV.

## Template Tags

Basic tag:

```text
Dear [[Name]],

Current plan: [[Plan]]
Expiration date: [[Expiration Date]]
```

Conditional example:

```text
[[if:Company]]
[[Name]], [[Title]] at [[Company]]
[[else]]
[[Name]], [[Title]]
[[endif]]
```

Comparison conditional example:

```text
[[if:Language=EN]]
Dear [[Name]],

Thank you for your continued support.
[[else]]
[[Name]] 様

いつもお世話になっております。
[[endif]]
```

For example, if the CSV `Language` column contains `EN` for English users and `JA` for Japanese users, one template can send English mail to `EN` rows and Japanese mail to `JA` rows. The same conditional syntax also works in the Subject field.

Supported condition forms:

```text
[[if:ColumnName]]          true when the CSV value is not empty
[[if:ColumnName=value]]    true when the CSV value equals value
[[if:ColumnName!=value]]   true when the CSV value does not equal value
```

Use `Available Tags` or type `[[` in Subject/Body to insert exact CSV column names.

## SMTP Settings

Open:

```text
Settings > SMTP Settings
```

Important fields:

- Profile
- Host
- Port
- Encryption
- Allow invalid server certificate
- Use Authentication
- User
- Password
- From Address
- From Name
- Test To

Turn `Use Authentication` on when your SMTP server requires username/password authentication. Turn it off for trusted internal SMTP relays or other servers that do not require authentication. SMTP passwords are stored locally and are not included when exporting settings.

Use `Test Send` to confirm the SMTP settings.

When `Allow invalid server certificate` is enabled, CsvMail Sender shows a warning because this disables SMTP server certificate validation and can allow interception or impersonation. Leave it off unless you are deliberately testing against a known development server.

## Send Log Privacy

Open:

```text
Settings > Send Log Settings
```

By default, send logs do not store mail bodies, BCC addresses, or full attachment paths. Attachment file names may be retained for review, but history rows without enough saved content cannot be resent. You can also configure automatic deletion of old send logs.

## Documentation

Detailed manuals:

- [English user manual](docs/user-manual.en.md)
- [Japanese user manual](docs/user-manual.ja.md)

## Project Layout

- `Forms`: Windows Forms screens and UI controllers
- `Services`: CSV loading, template rendering, SMTP sending, logs, preflight checks, settings transfer
- `Models`: App settings, templates, CSV data, generated mail, send logs
- `Controls`: Shared WinForms controls
- `Utils`: App paths, UI style, icons, utility helpers
- `samples`: Sample CSV files, templates, and attachment
- `docs`: User manuals and screenshots

## Safety Notes

- Always review `Mail Preview`, `Preflight Check`, and the final send summary before sending.
- CSV files with duplicate or empty headers are rejected.
- Malformed CSV files with unclosed quoted fields or invalid characters after a closing quote are rejected with a physical line number.
- HTML preview is hardened against active content and external resources, but it is not a complete HTML sandbox. Do not load untrusted HTML files.
- Send logs are privacy-safe by default; only enable body, BCC, or full attachment path logging when the operational need outweighs the data exposure risk.
- For large sends, configure `Interval (sec)`, `Max / Min`, and `Same Domain Wait`.
- SMTP provider limits and authentication requirements vary by environment.
- `Stop` cancels the active send operation where possible, but whether a remote SMTP server accepts or rejects an in-flight message can depend on the server.
- Use `File > Open Settings File Location` to open `%APPDATA%\CsvMailSender`.
