# CsvMail Sender User Manual

CsvMail Sender is a Windows desktop app for sending personalized emails from CSV data. It reads recipient rows from one CSV file or a folder of CSV files, replaces template tags with row values, previews generated mail, checks for problems, and sends selected rows through SMTP.

Current version: `v1.0.4`

## Screenshots

Main window using the English sample CSV and template:

![CsvMail Sender main window](images/CsvMailSender.en.png)

Mail Preview using the English sample CSV and template:

![CsvMail Sender mail preview](images/CsvMailSenderMailPreview.en.png)

## 1. Main Workflow

Recommended safe workflow:

1. Configure SMTP in `Settings > SMTP Settings`.
2. Load a CSV file with `Browse`, or load a folder with `Browse Folder`.
3. Confirm delimiter, encoding, row count, and email column.
4. Select or edit a template.
5. Click `CSV Preview` to confirm the raw data.
6. Click `Mail Preview` to confirm rendered messages, attachments, and estimated send time.
7. Use `Preflight Check` to find mistakes before sending.
8. Send a test row from Mail Preview.
9. Click `Start Send` after reviewing the final summary.

For large sends, always test with a small CSV first.

## 2. UI Language and UI Mode

Change language from:

```text
Settings > Language > English
Settings > Language > Japanese
```

The selected language is saved and restored on next startup.

Change UI complexity from:

```text
View > UI Mode > Basic
View > UI Mode > Advanced
```

`Basic` keeps commonly used fields visible. `Advanced` shows additional controls such as CSV load profiles, folder watch, rate control, CC/BCC, body format, required tags, attachments, and detailed tag information.

## 3. SMTP Settings

Open:

```text
Settings > SMTP Settings
```

Fields:

| Field | Meaning |
| --- | --- |
| Profile | SMTP profile to edit or use |
| Host | SMTP server hostname |
| Port | SMTP port, such as 25, 587, or 465 |
| Encryption | SMTP encryption mode: `None`, `SSL/TLS`, or `STARTTLS` |
| Allow invalid server certificate | Allows invalid TLS certificates; use only for troubleshooting |
| Use Authentication | Turn on when the server requires username/password authentication |
| User | SMTP authentication user |
| Password | SMTP authentication password |
| Show Password | Temporarily reveals the password field |
| From Address | Sender email address |
| From Name | Sender display name |
| Test To | Recipient used by `Test Send` |

Use `Test Send` after editing SMTP settings.

Turn `Use Authentication` on for ordinary SMTP accounts that require a user name and password. Turn it off for trusted internal SMTP relays or other servers that do not require authentication. When authentication is off, `User` and `Password` are not required for sending, and saving with authentication off clears any stored encrypted password for that profile.

SMTP passwords are stored locally and are not included when exporting settings.

If only one PC fails with a certificate validation error while other PCs work with the same settings, the likely cause is the PC environment, such as a missing root certificate, incorrect system clock, SSL inspection software, antivirus interception, or corporate proxy settings.

## 4. CSV Loading

### 4.1 Load One CSV

1. Click `Browse` under `CSV File`.
2. Select a CSV file.
3. Confirm the detected delimiter and encoding.
4. Select the recipient column in `Email Column`.

The app supports UTF-8, UTF-8 with BOM, and Shift-JIS CP932, including Japanese text.

CSV files with duplicate headers are rejected. CSV files with empty header names are also rejected. These checks prevent ambiguous columns from silently overwriting row values or producing unknown behavior.

If a manual CSV load fails, the previous CSV data is cleared so old rows cannot be accidentally previewed or sent while the path points to a different CSV. Folder Watch reload failures can keep the previous data, because automated reloads may briefly fail while another process is writing files.

### 4.2 Load a CSV Folder

Click `Browse Folder` to load multiple CSV files from a folder. The app can combine compatible CSV files and show file-level quality warnings.

Use folder loading when you need to send from multiple CSV files in one operation. In Advanced mode, the folder watch and CSV file list rows are shown only while a folder source is active.

### 4.3 CSV Folder Quality Check

When a folder contains multiple CSV files, use `CSV Folder Quality Check` to review:

- File name
- Row count
- Column count
- Delimiter
- Encoding
- Email column
- Missing columns
- Extra columns
- Row format issues

This helps catch mismatched CSV files before previewing or sending.

### 4.4 CSV Load Profiles

In Advanced mode, CSV load profiles can save CSV-related settings such as:

- CSV path or folder path
- Delimiter mode
- Email column
- Selected template
- Folder watch setting
- Send interval
- Maximum sends per minute
- Same-domain wait

Use profiles when you repeatedly send from the same folder or customer list format. Profile reload also restores the related send-rate controls.

### 4.5 Folder Watch

Folder Watch can reload when CSV files are added or changed in the selected folder. Use this when another system exports CSV files into a watched folder.

## 5. Samples

The `samples` folder contains ready-to-use data:

| File | Purpose |
| --- | --- |
| `sample_recipients_utf8.csv` | English sample CSV |
| `sample_template_business_notice.txt` | English sample template for manual entry |
| `sample_template_business_notice.json` | English template JSON |
| `sample_recipients_utf8.ja.csv` | Japanese sample CSV |
| `sample_template_business_notice.ja.txt` | Japanese sample template for manual entry |
| `sample_template_business_notice.ja.json` | Japanese template JSON |
| `sample_attachment.txt` | Sample attachment file |

English sample columns:

```text
Email, Name, Company, Department, Title, Plan, Expiration Date, Language, CC, BCC, Attachment, Notes
```

Japanese sample columns:

```text
メール, 氏名, 会社名, 部署, 役職, プラン, 有効期限, 言語, CC, BCC, 添付ファイル, 備考
```

The sample CSVs use `sample_attachment.txt` in the attachment column. Because relative attachment paths are resolved from the folder containing the source CSV, this resolves to `samples/sample_attachment.txt`.

## 6. Template Editor

Templates are edited in the right column.

Important fields:

| Field | Meaning |
| --- | --- |
| Template | Select an existing template |
| Template Name | Template name |
| Subject | Email subject |
| Body | Email body |
| Body Format | Text or HTML |
| CC | Fixed CC addresses |
| BCC | Fixed BCC addresses |
| CC Column | CSV column used for CC |
| BCC Column | CSV column used for BCC |
| Attachment Column | CSV column containing attachment paths |
| Common Attachments | Files attached to every generated email |
| Required Tags | Tags that should not be empty |

Click `Save Template` after editing. Draft edits are preserved, but saving makes the template available as a named template.

Template JSON is saved with safer atomic writes. If a template is renamed, the new file is written first and the old file is deleted only after the new save succeeds.

## 7. Tags and Template Syntax

### 7.1 Basic Tags

Use `[[ColumnName]]` to insert CSV values.

Example:

```text
Dear [[Name]],

Current plan: [[Plan]]
Expiration date: [[Expiration Date]]
```

For the Japanese sample:

```text
[[氏名]] 様
現在のプラン: [[プラン]]
有効期限: [[有効期限]]
```

### 7.2 Available Tags

`Available Tags` shows CSV column tags. Click a tag button to insert it at the current cursor position in `Subject` or `Body`.

The detailed tag list can show sample values, empty rate, email-like rate, duplicates, attachment existence rate, and where each tag is used.

### 7.3 Autocomplete

Type `[[` in Subject or Body to show tag suggestions. Select a suggestion to insert the tag without scrolling back to the top.

### 7.4 Conditional Blocks

Use conditional blocks to change text when a CSV column is empty or not empty.

```text
[[if:Company]]
[[Name]], [[Title]] at [[Company]]
[[else]]
[[Name]], [[Title]]
[[endif]]
```

You can also compare a CSV value directly:

```text
[[if:Language=EN]]
Dear [[Name]],
[[else]]
[[Name]] 様
[[endif]]
```

For example, when the CSV has a `Language` column with `EN` for English users and `JA` for Japanese users, one template can send English text to `EN` rows and Japanese text to `JA` rows:

```text
[[if:Language=EN]]
Dear [[Name]],

Your current plan is [[Plan]].
[[else]]
[[Name]] 様

現在のご利用プランは [[Plan]] です。
[[endif]]
```

The same syntax can be used in `Subject`, for example:

```text
[[if:Language=EN]]Plan notice for [[Name]][[else]][[Name]] 様 ご利用プランのご案内[[endif]]
```

`[[if:Column=value]]` and `[[if:Column!=value]]` compare values without case sensitivity.

Conditional blocks can be nested. Only the selected branch is rendered and validated, so tags inside an unselected branch do not cause unknown-tag errors.

## 8. CC, BCC, and Attachments

CC and BCC can be fixed values or loaded from CSV columns.

Attachment options:

- `Common Attachments`: same files for all emails
- `Attachment Column`: per-row attachment paths from CSV

Multiple CC/BCC addresses can be separated by comma, semicolon, or new lines. Quoted display names containing commas (such as `"Yamada, Taro" <taro@example.com>`) are also supported.

When `Body Format` is set to `HTML`, CSV tag values inserted into the body are automatically HTML-encoded so recipient data containing `<`, `>`, `&`, or quotes does not break the layout or inject HTML.

For security, attachment paths in the CSV `Attachment Column` must resolve inside the folder that contains the source CSV file. Parent traversal (`..`), paths outside the CSV folder, and UNC network paths (`\\server\share\...`) are blocked and reported as validation/preflight errors. When loading a folder of CSV files, each row uses its own source CSV folder. Files added to `Common Attachments` in the template editor can reference any local path you select.

If an attachment file does not exist, Mail Preview and Preflight Check report it. The app also checks attachments again immediately before sending in case a file was moved or deleted after preview.

## 9. CSV Preview

Click `CSV Preview` to review the loaded raw CSV data.

Check:

- Text encoding is correct
- Japanese text is not garbled
- Row count and column count are correct
- The intended CSV files are selected when using folder loading
- Headers match the tags used by the template

## 10. Mail Preview

Click `Mail Preview` to review generated emails before sending.

The upper area contains:

- Filter column
- Filter mode
- Filter value
- Apply/Clear filter
- Check/Uncheck visible rows
- Campaign info summary
- Estimated total send time

The preview list shows:

- Send checkbox
- Row number
- To address
- Subject
- Status

The lower preview area shows:

- To / CC / BCC
- Subject
- Body format
- Attachments
- Validation status
- Rendered body
- Source body

Use the draggable separators to adjust the height of the filter area, row list, and mail preview area.

HTML preview sanitizes markup with a whitelist parser/serializer, drops active elements such as `<script>` and `<style>`, strips dangerous URLs/CSS, and blocks non-blank navigation in the preview control. Status filtering works against both English and localized validation messages.

## 11. Test Selected Row

In Mail Preview, select a row and click `Test Selected Row`. The app sends one rendered message using that row's data.

Use this before bulk sending to confirm:

- SMTP settings work
- Tags are replaced correctly
- Subject and body are correct
- CC/BCC and attachment behavior are correct

## 12. Campaign Info

Click `Campaign Info` in Mail Preview to set optional send metadata:

- Project
- Campaign
- Memo

Campaign info is stored in the send log and helps identify what a past send was for.

## 13. Preflight Check

Click `Preflight Check` before sending.

Checks include:

- Empty or invalid To address
- Empty subject
- Empty body
- Template syntax errors (`[[if:...]]`, `[[else]]`, `[[endif]]`, unclosed `[[`)
- Empty required tags
- Unknown CSV tags
- Unsafe CSV attachment paths (outside CSV folder or UNC paths)
- Missing attachment files
- Invalid CC/BCC
- Duplicate mail content
- Duplicate recipients across CSV files
- Previously sent duplicates
- Same-domain concentration

Use horizontal scrolling when the issue table has many columns.

You can export dry-run reports as CSV (with spreadsheet formula neutralization) or HTML.

## 14. Final Send Summary

Before starting an actual send, the app shows a final summary:

- Send count
- Error issues
- Warning issues
- Duplicate issues
- No-attachment count
- Top recipient domains

If blocking errors exist, sending is disabled until they are fixed or excluded.

## 15. Sending

### 15.1 Start Send

Click `Start Send` from the main window or Mail Preview. Review the final summary and click `Start Send` again to begin.

### 15.2 Schedule Send

Click `Schedule Send` in Mail Preview to choose a future date and time.

Important notes:

- Keep CsvMail Sender open until the scheduled time.
- You can start immediately or cancel while waiting.

### 15.3 Pause, Stop, and Retry

During sending, the progress window shows current progress, result rows, estimated total send time, and estimated remaining time. You can:

- Pause / Resume
- Stop
- Retry failed rows
- Export results
- Open the log

Stop releases paused or countdown-waiting sends. In v1.0.2 and later, Stop also cancels the active SMTP operation through the send cancellation token and then completes the progress workflow cleanly.

If Stop is pressed while a message is already being sent, the app marks the interrupted send as failed with `Sending stopped.` and stops the queue. Whether the remote SMTP server accepts or discards an already in-flight message can depend on the server.

During a batch send, CsvMail Sender reuses a single SMTP connection across rows (reconnecting automatically if the server disconnects) to reduce connection overhead and rate-limit friction. Retrying failed rows updates the parent progress grid immediately so succeeded rows are not resent twice.

### 15.4 Send Error Mode

The send error mode controls what happens when a row fails during sending.

| Mode | Behavior |
| --- | --- |
| Stop | Stop the queue after the failed row is logged |
| Skip and Continue | Log the failed row and continue with the next row |

The legacy `Ask` mode is not shown in the UI. If an old settings file still contains `Ask`, it is treated as `Stop`.

## 16. Send Rate Control

Rate controls reduce delivery risk and help comply with SMTP provider limits.

| Field | Meaning |
| --- | --- |
| Interval (sec) | Wait time between emails |
| Max / Min | Maximum sends per minute |
| Same Domain Wait | Wait before sending another message to the same recipient domain |

For large sends, use conservative values and follow your provider's published limits.

The send-time estimate accounts for the selected rows, interval, per-minute limit, same-domain wait, and measured send duration during progress. It is an estimate, not a delivery guarantee.

## 17. Send History

Open:

```text
View > Send History
```

You can:

- Search past sends
- Filter by status
- Review To / CC / BCC / subject / body
- Review campaign info
- Resend selected rows when enough data exists
- Open log files
- Delete selected history rows
- Delete all send history

Send history is stored as JSON Lines so message bodies with line breaks do not corrupt the log.

Selected deletion is available for JSON Lines history rows. Older CSV logs cannot delete individual rows; use `Delete All History` if you need to remove older CSV log files.

## 18. Template History

Use the `History` button in Template Editor.

You can:

- View saved backups
- Compare current template and backup
- Restore a backup into the editor

After restoring, click `Save Template` to make it the current version.

## 19. Settings Export, Import, and Location

Use:

```text
File > Export Settings...
File > Import Settings...
File > Open Settings File Location
```

Export/import includes app settings, CSV load profiles, template drafts, and templates. SMTP passwords and SMTP profiles are not exported. When importing settings, the current SMTP settings and profiles are preserved, UNC paths are stripped, you can choose to clear imported common attachment paths for safety, and existing templates are only cleaned up after all imported templates have been validated and saved.

`Open Settings File Location` opens the app data folder:

```text
%APPDATA%\CsvMailSender
```

Settings are saved with safer atomic writes. If `settings.json` is damaged, the app starts with defaults instead of blocking startup.

## 20. Troubleshooting

### Japanese text is garbled

Open `CSV Preview` and confirm the detected encoding. Save the CSV as UTF-8 or Shift-JIS CP932 if needed.

### Mail Preview shows unknown tags

The template tag names do not match CSV headers. Use `Available Tags` or `[[` autocomplete to insert exact column names.

### The send button is disabled

Check:

- At least one row is checked
- Invalid checked rows are unchecked or fixed
- Email Column is correct
- SMTP settings are configured
- Template has been saved or selected

### Test mail does not arrive

Check:

- Host, Port, and Encryption
- `Use Authentication` setting
- User and Password if authentication is on
- From Address permission
- Test To address
- App password requirement
- Firewall, antivirus, or proxy
- Server certificate trust on this PC

### Attachments are missing

Confirm that paths in `Attachment Column` or `Common Attachments` exist and are accessible from the current PC. For CSV relative paths, confirm they are relative to the source CSV folder.

### Multiple CSV files do not combine correctly

Use `CSV Folder Quality Check` and confirm that headers, delimiter, and email column are compatible.

### A CSV load failed after another CSV was loaded

Manual load failures clear the previous CSV data to prevent accidental sends from stale rows. Load a valid CSV again before previewing or sending.

### App starts with default settings

If `settings.json` is damaged, the app starts with default settings instead of blocking startup. Open `%APPDATA%\CsvMailSender` from `File > Open Settings File Location` if you need to inspect or back up the damaged file manually.

### Some templates are missing

If a template JSON file is damaged, the app skips that template and continues loading the others. Restore the template from `History` if a valid backup is available, or recreate it from your notes.

## 21. In-App Software Updates

Open:

```text
Help > Check for Updates...
```

CsvMail Sender can check GitHub Releases for new versions in the background on startup and periodically, or whenever you click `Check Now`.

Features:

- **Update Notification Banner**: When a newer version is available (and not skipped), a compact banner appears at the top of the main window with `Check & Update` and `Dismiss`.
- **Safe Download & Verification**: Downloads are restricted to official `CsvMail-Sender` GitHub Releases URLs, automatically pick `CsvMailSender.exe` (x64) or `CsvMailSenderARM64.exe` (ARM64), and verify the SHA-256 digest when provided by GitHub Releases.
- **Update & Restart / Apply on Exit**: After downloading, click `Update & Restart` to safely replace the running `.exe` (with `.bak` rollback protection) and relaunch, or check `Apply downloaded update when exiting` to apply it when you close the app.
- **Skip & Quick Settings**: Skip a specific version, toggle startup update checks, enable automatic background downloads, and choose the check interval (`Startup only`, `1h`, `6h`, `12h`, `24h`).
