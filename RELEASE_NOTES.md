# Release Notes

## CsvMail Sender v1.0.4

CsvMail Sender v1.0.4 is a security, reliability, and performance release focused on HTML injection/preview hardening, safer attachment and settings-import boundaries, CSV parser accuracy, batch SMTP connection reuse, and UI/workflow bug fixes.

### Security Improvements

- **HTML Tag Value Encoding**: Automatically HTML-encodes CSV tag values when rendering templates in `HTML` body format, preventing HTML injection and layout breakage from characters such as `<`, `>`, `&`, and quotes.
- **Whitelist HTML Preview Sanitizer & Navigation Lock**: Replaced the regex-based HTML preview sanitizer with a character-level parser/serializer using element, attribute, and CSS property allowlists, dropping active/style blocks (`<script>`, `<style>`, `<iframe>`, `<svg>`, etc.) and blocking non-blank navigation in the preview control.
- **CSV Attachment Path Sandboxing**: Restricted CSV `Attachment Column` paths to resolve within the source CSV file's directory, blocking `..` parent traversal, external absolute paths, and UNC network paths (`\\server\share\...`).
- **Safer Settings Import**: Stripped UNC paths from imported settings/profiles/templates, added a confirmation prompt to clear imported `Common Attachments` paths, removed automatic CSV loading immediately after import, and validated/saved all imported templates before removing old ones.
- **CSV Export Formula Neutralization**: Prefixed leading `=`, `+`, `-`, `@`, tab, and newline characters with `'` when exporting dry-run CSV reports and send results CSV files.
- **SMTP Password Cleanup**: Turning `Use Authentication` off and saving now clears any stored encrypted password for that profile.

### Bug Fixes and Reliability Improvements

- **Send Progress Modal Safety**: Protected `SendQueueService` session startup and log writes so unexpected I/O errors always complete the workflow cleanly and never leave the modal `Send Progress` dialog unclosable.
- **Template Duplicate Fix**: Fixed `Duplicate` so duplicating a template saves any pending edits first, switches to the new-template draft slot without overwriting the source template's draft, and copies all template fields (body format, CC/BCC, columns, common attachments, required tags).
- **Unified CSV State-Machine Parser**: Unified record and cell parsing so literal quotes inside unquoted fields (e.g. `15" Monitor`) no longer corrupt row boundaries, while preserving intentional trailing spaces and newlines inside quoted fields.
- **Collision-Safe Template Backups**: Added sequential suffixes when multiple template saves occur within the same millisecond.
- **Strict Rate Limiting Across Invalid Rows**: Enforced send interval, per-minute limit, and same-domain wait accurately even when invalid rows appear between valid rows.
- **Unified MimeKit Address Parsing**: Unified validation, splitting, and message construction on `MimeKit`, supporting quoted display names containing commas (such as `"Yamada, Taro" <taro@example.com>`) and safe `From Name` overrides.
- **Preflight Check & Dry-Run HTML Report Fixes**: Added `Template Syntax Error` and `Unsafe Attachment Path` issues, eliminated duplicate `Empty To` + `Invalid Email` reporting on blank addresses, and kept info-only rows (`No Attachments`, `Same Domain Concentration`) green (`ok-row`) in exported HTML reports.
- **Batch SMTP Connection Reuse & UI Polish**: Reused a single SMTP connection across a batch send session (with automatic reconnect on disconnect), fixed CSV-folder-relative attachment existence rates in Tag Details, preserved `FileQuality` when filtering folder CSVs, localized `Mail Preview` status filtering, refreshed `Send Progress` / `Send History` state after retrying or resending, and explicitly disposed dynamic WinForms controls, tooltips, timers, and wait handles.
- **In-App Software Updates**: Added an Onigiri Editor-style in-app updater (`Help > Check for Updates...`) supporting startup/periodic GitHub Releases checks, an update notification banner, release notes view, architecture-aware `.exe` downloads restricted to official GitHub Releases URLs with SHA-256 verification, in-place self-replacement & restart (or apply on exit), version skipping, and quick update settings.
- Updated README, release notes, and English/Japanese user manuals for `v1.0.4`.

---

## CsvMail Sender v1.0.4（日本語）

CsvMail Sender v1.0.4 は、HTML差し込み・プレビューのセキュリティ強化、添付ファイルおよび設定インポートの境界保護、CSVパーサーの精度向上、バッチ送信時のSMTP接続再利用、各種バグ修正を行ったセキュリティ・品質向上リリースです。

### セキュリティ強化

- **HTMLメール差し込み時の自動HTMLエスケープ**: 本文形式が `HTML` の場合、CSVタグの差し込み値を自動でHTMLエンコードし、HTMLインジェクションや `<`・`>`・`&` などの記号によるレイアウト崩れを防止しました。
- **ホワイトリスト方式のHTMLプレビュー無害化と遷移遮断**: 正規表現ベースのサニタイザーを廃止し、許可要素・許可属性・許可CSSプロパティのみを再構築するパーサー方式に刷新しました。`<script>` や `<style>` などの要素や外部URL/UNCパスを除去し、プレビュー画面での外部ナビゲーションも遮断します。
- **CSV添付パスのフォルダー外参照ブロック**: CSVの添付列で指定できるパスを対象CSVファイルのフォルダー配下に制限し、`..` による上位参照、外部の絶対パス、UNCパスをブロックするようにしました。
- **設定インポートの安全性強化**: インポート時にUNCパスを除去し、共通添付パスが含まれる場合のクリア確認ダイアログを追加、インポート直後の自動CSV読み込みを抑止し、全テンプレートの検証・保存完了後に旧テンプレートを整理するようにしました。
- **エクスポートCSVの数式インジェクション対策**: ドライランCSVレポートと送信結果CSVの出力時に、先頭が `=`, `+`, `-`, `@`, タブ, 改行で始まるセル値を無害化するようにしました。
- **SMTP認証OFF時のパスワード消去**: `認証を使用`（`Use Authentication`）をOFFにして保存した際、暗号化パスワードを空にするようにしました。

### バグ修正と品質・パフォーマンス改善

- **送信ログ例外時のUIロック防止**: ログファイルの作成・書き込み時にI/Oエラーが発生した場合でも、送信処理が安全に終了して進捗ダイアログを閉じられるようにしました。
- **テンプレート複製時の下書き上書き修正**: `複製`（`Duplicate`）押下時に複製元テンプレートの下書きスロットを上書きしてしまう問題を修正し、全設定項目を引き継いで新規スロットへ複製するようにしました。
- **CSVパーサーの単一ステートマシン統合**: 非クォートセル途中の `"`（例: `15" Monitor`）で行結合や未閉じエラーが起きないよう修正し、クォート内末尾のスペース・改行も保持するようにしました。
- **テンプレートバックアップの衝突防止**: 同一ミリ秒内に連続保存された場合でも連番サフィックスでバックアップ名の衝突を防ぐようにしました。
- **無効行混在時の送信レート制限修正**: 有効行の間に無効行が挟まった場合でも、送信間隔・1分あたり上限・同一ドメイン待機が確実に適用されるようにしました。
- **MimeKitベースのアドレス検証・分割統一**: カンマを含む引用符付き表示名（`"Yamada, Taro" <taro@example.com>`）のCC/BCC分割や、差出人名併用時の安全なメッセージ構築に対応しました。
- **送信前チェックとHTMLレポートの改善**: `テンプレート構文エラー` と `安全でない添付パス` の表示を追加し、宛先空欄時の二重エラー計上を解消、ドライランHTMLレポートで `Info` のみの正常行が緑（`ok-row`）で表示されるようにしました。
- **SMTP接続再利用とUI/リソース管理の改善**: バッチ送信中の単一SMTP接続再利用（切断時は自動再接続）、タグ詳細での相対添付ファイル存在率の修正、フォルダーCSV選択時の品質情報保持、日本語UIでのStatusフィルター対応、再送後の画面状態更新、動的生成コントロール・ツールチップ・タイマー等の明示的破棄を実装しました。
- **アプリ内バージョン更新機能**: Onigiri Editor と同様のアプリ内アップデート機能（`ヘルプ > アップデートを確認...`）を追加しました。起動時/定期的な GitHub リリース確認、更新通知バナー、リリースノート表示、公式GitHub Releases URLのみを許可し SHA-256 検証を行うバイナリダウンロード、自己置換によるワンクリック更新＆再起動（または終了時適用）、バージョン単位のスキップ、確認間隔などのクイック設定に対応しています。
- README、リリースノート、英語/日本語ユーザーマニュアルを `v1.0.4` 向けに更新しました。

---

## CsvMail Sender v1.0.3

CsvMail Sender v1.0.3 adds comparison-based template conditionals and refreshes the bundled samples and documentation so one template can switch English/Japanese content from CSV data.

### Highlights

- Added comparison conditionals such as `[[if:Language=JA]]...[[else]]...[[endif]]` and `[[if:Language!=JA]]...[[endif]]`.
- Comparison conditionals can be used in both Subject and Body.
- A single template can now branch on a CSV `Language` column, sending English content to `EN` rows and Japanese content to `JA` rows.
- Updated bundled sample CSV and template files to demonstrate `Language=EN` and `Language=JA` branching.
- Updated README, release notes, and English/Japanese user manuals for v1.0.3.
- Updated the application version to `v1.0.3`.

### Template Example

```text
[[if:Language=EN]]
Dear [[Name]],

Your current plan is [[Plan]].
[[else]]
[[Name]] 様

現在のご利用プランは [[Plan]] です。
[[endif]]
```

The same conditional syntax can be used in the Subject field.

---

## CsvMail Sender v1.0.3（日本語）

CsvMail Sender v1.0.3 は、CSVの値を比較してテンプレート内の文章を切り替える条件分岐を追加し、1つのテンプレートで英語/日本語メールを送り分けられるようにしたリリースです。

### 主なポイント

- `[[if:Language=JA]]...[[else]]...[[endif]]` や `[[if:Language!=JA]]...[[endif]]` のような比較条件分岐を追加しました。
- 比較条件分岐は本文だけでなく件名にも使えます。
- CSVの `Language` 列に、英語ユーザーなら `EN`、日本語ユーザーなら `JA` が入っている場合、1つのテンプレートで `EN` の行には英語、`JA` の行には日本語のメールを送れます。
- `Language=EN` と `Language=JA` の分岐を試せるように、同梱サンプルCSVとテンプレートを更新しました。
- README、リリースノート、英語/日本語ユーザーマニュアルを v1.0.3 向けに更新しました。
- アプリバージョンを `v1.0.3` に更新しました。

### テンプレート例

```text
[[if:Language=EN]]
Dear [[Name]],

Your current plan is [[Plan]].
[[else]]
[[Name]] 様

現在のご利用プランは [[Plan]] です。
[[endif]]
```

同じ条件分岐は件名にも使えます。

---

## CsvMail Sender v1.0.2

CsvMail Sender v1.0.2 is a safety and documentation release focused on SMTP flexibility, send progress clarity, stronger CSV/attachment safeguards, and release-readiness documentation.

### Highlights

- Added privacy-safe send log defaults and a `Settings > Send Log Settings` screen for body, BCC, attachment path, and retention controls.
- Added malformed CSV detection for unclosed quoted fields and unexpected characters after closing quotes.
- Added stronger template syntax errors for unmatched `[[if:...]]`, `[[else]]`, and `[[endif]]`.
- Expanded Preflight Check warnings for unresolved rendered tags, same content for all rows, empty To, and large BCC usage.
- Strengthened HTML preview sanitizing for `srcset`, SVG/Math content, encoded JavaScript URLs, and CSS `url(...)`.
- Added authentication-free SMTP support with a `Use Authentication` option.
- Added estimated total send time and estimated remaining time to Mail Preview and Send Progress.
- Added selected-history deletion and all-history deletion to Send History.
- Improved Stop so an active SMTP operation is cancelled safely and the progress workflow still completes.
- Fixed manual CSV load failure handling so stale previously loaded CSV data is cleared.
- Updated README files and regenerated the English/Japanese user manuals for v1.0.2.
- Updated the application version to `v1.0.2`.

### CSV, Samples, and Attachments

- Relative attachment paths in CSV attachment columns are resolved from the folder that contains the source CSV file.
- Bundled sample CSV attachment paths now use `sample_attachment.txt`, matching the CSV-folder-relative behavior.
- Attachments are checked again immediately before sending, so missing files are not silently skipped.
- Empty CSV headers are rejected during load.
- CSV load profiles now save and restore send interval, per-minute limit, and same-domain wait.
- Manual CSV load failure clears `LoadedCsv` and `CurrentCsv`; folder-watch automatic reload failures can keep the previous data.

### SMTP and Sending

- SMTP authentication can be disabled for trusted internal SMTP relays.
- SMTP encryption labels now display `SSL/TLS` and `STARTTLS`.
- Stop cancels the active send operation through the send cancellation token and handles `OperationCanceledException` inside the queue service.
- Send duration estimation accounts for send interval, per-minute limit, same-domain waits, and measured send duration during progress.

### Logs, History, and Storage

- Send logs no longer store mail bodies, BCC addresses, or full attachment paths by default.
- Send log retention can automatically delete old JSON Lines and CSV log files.
- History rows without enough saved content are blocked from resend to avoid unsafe partial resends.
- Send log filenames now include milliseconds and a GUID to avoid collisions.
- Send History can delete selected JSON Lines history rows and delete all history logs.
- Settings and template saves use atomic writes.
- Template rename saves now write the new file first, then delete the old file after the new save succeeds.

### Preview and Safety

- Enabling invalid SMTP server certificates now shows an explicit warning in the SMTP settings UI.
- CSV loading now reports malformed quoted fields with physical line numbers.
- Preflight duplicate body comparison now uses a hash key instead of retaining full body text in comparison keys.
- HTML preview blocks external URLs and active content more aggressively.
- The `Ask` send-error mode is no longer shown in the UI; legacy saved `Ask` values are mapped back to `Stop`.
- Folder-specific CSV labels are hidden when folder loading is not active.

### Tests

- Added tests for bundled samples, CSV load failure cleanup, authentication-free SMTP persistence, SMTP profile cloning, settings import behavior, active-send cancellation, history deletion, send duration estimation, and template rename safety.

### Notes

- SMTP passwords remain local and are not exported through settings transfer.
- Older CSV send logs cannot delete individual rows; use `Delete All History` for older CSV logs.
- Always review Mail Preview, Preflight Check, and the final send summary before real sends.

---

## CsvMail Sender v1.0.2（日本語）

CsvMail Sender v1.0.2 は、SMTP設定の柔軟性、送信進捗の見やすさ、CSV/添付ファイルまわりの安全性、公開前ドキュメント整備を中心にしたリリースです。

### 主なポイント

- `Use Authentication` を追加し、認証なしSMTPに対応しました。
- Mail Preview と Send Progress に、送信完了までの目安と残り時間目安を表示しました。
- Send History に、選択分削除と全履歴削除を追加しました。
- Stop時にアクティブなSMTP処理を安全にキャンセルし、進捗処理が完了できるようにしました。
- 手動CSV読み込み失敗時に、前回CSVデータが内部に残らないようにしました。
- README と英語/日本語ユーザーマニュアルを v1.0.2 向けに再生成しました。
- アプリバージョンを `v1.0.2` に更新しました。

### CSV、サンプル、添付ファイル

- CSV添付列の相対パスを、対象CSVファイルのあるフォルダー基準で解決するようにしました。
- 同梱サンプルCSVの添付パスを `sample_attachment.txt` に修正し、新しい相対パス仕様と一致させました。
- 送信直前にも添付ファイル存在確認を行い、存在しない添付を黙って無視しないようにしました。
- 空CSVヘッダーを読み込み時に拒否するようにしました。
- CSV読み込みプロファイルに、送信間隔、1分あたり上限、同一ドメイン待機を保存/復元するようにしました。
- 手動CSV読み込み失敗時は `LoadedCsv` と `CurrentCsv` をクリアし、フォルダー監視の自動再読み込み失敗時は前回データを維持できるようにしました。

### SMTPと送信

- 社内SMTPリレーなどの認証不要SMTPで、SMTP認証をOFFにできるようにしました。
- SMTP暗号化の表示を `SSL/TLS`、`STARTTLS` に修正しました。
- Stop時に送信キャンセルトークンでアクティブなSMTP処理をキャンセルし、キュー側で `OperationCanceledException` を安全に処理するようにしました。
- 送信時間見積もりで、送信間隔、1分あたり上限、同一ドメイン待機、送信中に測定した1通あたりの処理時間を考慮するようにしました。

### ログ、履歴、保存

- 送信ログファイル名にミリ秒とGUIDを含め、衝突しにくくしました。
- 送信履歴で、JSON Lines形式ログの選択行削除と、全履歴ログ削除ができるようにしました。
- 設定とテンプレートの保存をatomic writeにしました。
- テンプレート名変更時は、新ファイル保存成功後に旧ファイルを削除する順序にしました。

### プレビューと安全性

- HTMLプレビューで外部URLとアクティブコンテンツをより強くブロックするようにしました。
- 未実装だった `Ask` エラー時モードをUIから外し、古い設定に残る `Ask` は `Stop` に戻すようにしました。
- CSVフォルダー関連ラベルは、フォルダー読み込み中でない場合は非表示にしました。

### テスト

- 同梱サンプル、CSV読み込み失敗時のクリア、認証なしSMTP設定の保存/複製/インポート、送信中キャンセル、履歴削除、送信時間見積もり、テンプレート名変更保存のテストを追加しました。

### 注意事項

- SMTPパスワードはローカル保存のみで、設定エクスポートには含まれません。
- 古いCSV形式の送信ログは行単位削除できません。削除する場合は `履歴をすべて削除` を使ってください。
- 実送信前には必ず Mail Preview、Preflight Check、最終確認サマリーを確認してください。

---

## CsvMail Sender v1.0.1

CsvMail Sender v1.0.1 is a maintenance release focused on release readiness, safer edge-case handling, and internal maintainability.

### Fixes and Safety Improvements

- Fixed Stop so sending can stop cleanly while paused or waiting between messages.
- Settings now fall back to defaults when the settings JSON is damaged instead of blocking startup.
- Damaged template JSON files are skipped instead of preventing other templates from loading.
- CSV files with duplicate headers are rejected before duplicate column names can silently overwrite row values.
- Template storage now avoids file name collisions when different template names sanitize to the same file name.
- Nested template conditionals are now supported.

### Maintenance

- Added `.gitignore` rules for build outputs, local IDE files, archives, and temporary files.
- Refactored startup handling, CSV encoding detection, template conditional parsing, template file naming, and shared test helpers into smaller focused classes/files.
- Updated README and user manuals for v1.0.1.
- Updated the application version to `v1.0.1`.

### Notes

- Existing legacy template files remain readable and are migrated to the safer storage name when saved again.
- Always run Mail Preview and Preflight Check before real sends.

---

## CsvMail Sender v1.0.1（日本語）

CsvMail Sender v1.0.1 は、公開前の安定化、エッジケース対応、内部保守性の改善を中心にしたメンテナンスリリースです。

### 修正と安全性向上

- 一時停止中または次送信までの待機中に Stop しても、送信進捗画面が固まらず完了できるようにしました。
- 設定 JSON が壊れている場合でも、起動を止めず初期設定で復帰するようにしました。
- 壊れたテンプレート JSON はその 1 件だけをスキップし、他のテンプレートは読み込めるようにしました。
- CSV の重複ヘッダーを読み込み時に拒否し、同名列による値の静かな上書きを防ぐようにしました。
- テンプレート名から作る保存ファイル名が衝突しないようにしました。
- 入れ子の条件分岐テンプレートに対応しました。

### 保守性改善

- `.gitignore` を追加し、ビルド生成物、IDE のローカルファイル、アーカイブ、テンポラリファイルを除外しました。
- 起動処理、CSV 文字コード判定、テンプレート条件分岐解析、テンプレート保存ファイル名生成、テスト支援処理を小さなクラス/ファイルに分離しました。
- README とユーザーマニュアルを v1.0.1 向けに更新しました。
- アプリバージョンを `v1.0.1` に更新しました。

### 注意事項

- 既存の旧形式テンプレートファイルは引き続き読み込めます。保存し直すと、衝突しにくい新しい保存名へ移行されます。
- 実送信前には必ず Mail Preview と Preflight Check を確認してください。

---

## CsvMail Sender v1.0.0

CsvMail Sender v1.0.0 is the first stable release. This version focuses on safer CSV-based mail sending, Japanese/English operation, richer previews, stronger preflight checks, and practical workflow features for business use.

### Highlights

- Added English and Japanese UI support with language switching from the Settings menu.
- Added Basic and Advanced UI modes so everyday operation can stay simple while advanced controls remain available.
- Added English and Japanese sample CSV files, sample templates, and user manuals.
- Added updated screenshots and documentation under `docs`.
- Updated the application version to `v1.0.0`.

### CSV Loading

- Supports UTF-8, UTF-8 with BOM, and Shift-JIS CP932.
- Handles Japanese CSV data without garbling.
- Supports quoted CSV fields, delimiters inside quotes, and multiline quoted fields.
- Supports loading multiple CSV files from a folder.
- Added CSV file selection for folder-based loading.
- Added folder watch support for automatic reload.
- Added CSV Folder Quality Check for file name, row count, column count, delimiter, encoding, email column, missing columns, extra columns, and row format issues.
- Improved delimiter recovery when a saved delimiter setting does not match the loaded CSV.

### Template Editing

- Integrated template editing into the main screen.
- Added template draft auto-save and restoration.
- Added template history, backup preview, diff display, and restore.
- Added tag insertion from Available Tags.
- Added `[[` autocomplete for CSV column tags.
- Added conditional template blocks with `[[if:Column]]`, `[[else]]`, and `[[endif]]`.
- Added required tag handling.
- Added detailed tag information such as sample value, empty rate, duplicate count, attachment existence rate, and used-in information.
- Added support for text and HTML body formats.

### Mail Preview and Sending

- Added Mail Preview with row selection, filtering, and rendered/source preview tabs.
- Added draggable separators for the filter area, row list, and mail preview area.
- Added selected-row test sending.
- Added campaign info fields for project, campaign, and memo.
- Added final send summary before sending.
- Added scheduled sending.
- Added send progress screen with pause, resume, stop, retry failed, result export, and open log.
- Added send rate controls: interval, maximum per minute, and same-domain wait.

### Safety and Validation

- Added Preflight Check for invalid email addresses, empty subject/body, empty required tags, unknown tags, missing attachments, invalid CC/BCC, duplicate mail content, duplicate recipients across CSV files, previously sent duplicates, and same-domain concentration.
- Added CSV and HTML dry-run report export.
- Added duplicate send prevention warnings based on send history.
- Added clearer validation and troubleshooting messages in both English and Japanese.

### SMTP and Settings

- Added multiple SMTP profile management.
- Added SMTP test send.
- Preserves encryption settings correctly.
- Added optional invalid server certificate allowance for troubleshooting.
- Added settings export/import for app settings, CSV load profiles, and templates.
- SMTP passwords are not exported.
- Added `File > Open Settings File Location`.

### Logs and History

- Changed send history storage to JSON Lines to avoid breakage when message bodies contain line breaks.
- Added send history search, status filtering, body review, resend support, and log opening.
- Added campaign info to send logs.

### Documentation

- Updated `README.md` and `README.ja.md`.
- Added comprehensive user manuals:
- `docs/user-manual.en.md`
- `docs/user-manual.ja.md`
- Added screenshots under `docs/images`.

### Notes

- Always review Mail Preview and Preflight Check before sending real email.
- For large sends, configure conservative rate limits that match your SMTP provider's rules.
- If SMTP certificate validation fails only on one PC while other PCs work with the same settings, check that PC's certificate store, system clock, antivirus, proxy, and SSL inspection settings.

---

# リリースノート

## CsvMail Sender v1.0.0

CsvMail Sender v1.0.0 は、最初の安定版リリースです。CSVを使った一括メール送信を安全に行うため、日本語/英語対応、プレビュー強化、送信前チェック、送信履歴、テンプレート管理など、実務利用に必要な機能を整えました。

### 主なポイント

- 設定メニューから英語/日本語UIを切り替え可能になりました。
- Basic / Advanced UIモードを追加し、普段使いはシンプルに、必要なときだけ詳細機能を表示できます。
- 英語版・日本語版のサンプルCSV、サンプルテンプレート、ユーザーマニュアルを整備しました。
- `docs` 配下に最新スクリーンショットとマニュアルを追加しました。
- アプリバージョンを `v1.0.0` に更新しました。

### CSV読み込み

- UTF-8、UTF-8 BOM、Shift-JIS CP932 に対応しました。
- 日本語を含むCSVを文字化けしにくく読み込めます。
- クォート付きCSV、クォート内の区切り文字、複数行フィールドに対応しました。
- フォルダー指定による複数CSV読み込みに対応しました。
- フォルダー読み込み時にCSVごとの送信対象ON/OFFを選べます。
- フォルダー監視による自動再読み込みに対応しました。
- CSV Folder Quality Check を追加し、ファイル名、行数、列数、区切り文字、文字コード、メール列、不足列、追加列、行フォーマット問題を確認できます。
- 保存済み区切り文字設定がCSVと合わない場合の復旧を改善しました。

### テンプレート編集

- テンプレート編集をメイン画面に統合しました。
- テンプレート下書きの自動保存と復元に対応しました。
- テンプレート履歴、バックアッププレビュー、差分表示、復元に対応しました。
- Available Tags からのタグ挿入に対応しました。
- `[[` 入力によるCSV列タグの補完に対応しました。
- `[[if:列名]]`、`[[else]]`、`[[endif]]` による簡易条件分岐に対応しました。
- 必須タグの指定に対応しました。
- サンプル値、空欄率、重複数、添付ファイル存在率、使用箇所などのタグ詳細表示を追加しました。
- Text / HTML の本文形式切替に対応しました。

### メールプレビューと送信

- 行選択、フィルター、表示/ソース切替を備えた Mail Preview を追加しました。
- フィルターエリア、行一覧、メールプレビューエリアの高さをドラッグで調整できます。
- 選択行のテスト送信に対応しました。
- プロジェクト、キャンペーン、メモを記録するキャンペーン情報を追加しました。
- 送信前の最終確認サマリーを追加しました。
- スケジュール送信に対応しました。
- 送信進捗画面で、一時停止、再開、停止、失敗分の再送、結果出力、ログ表示ができます。
- 送信間隔、1分あたり上限、同一ドメイン待機による送信速度制御を追加しました。

### 安全性と検証

- 送信前チェックで、不正メールアドレス、件名空欄、本文空欄、必須タグ空欄、未知のタグ、添付ファイル未存在、CC/BCC不正、重複メール、CSV間の宛先重複、過去送信済み重複、同一ドメイン集中を確認できます。
- ドライランレポートをCSV/HTMLで出力できます。
- 送信履歴に基づく重複送信警告を追加しました。
- 英語/日本語の検証メッセージとトラブルシューティング表示を改善しました。

### SMTPと設定

- 複数SMTPプロファイル管理に対応しました。
- SMTPテスト送信に対応しました。
- Encryption設定が正しく保存されるようにしました。
- トラブルシューティング用に、無効なサーバー証明書の許可オプションを追加しました。
- アプリ設定、CSV読み込みプロファイル、テンプレートのエクスポート/インポートに対応しました。
- SMTPパスワードはエクスポート対象外です。
- `ファイル > 設定ファイルの場所を開く` を追加しました。

### ログと履歴

- 送信履歴を JSON Lines 形式に変更し、本文に改行が含まれていてもログが壊れにくくなりました。
- 送信履歴の検索、ステータス絞り込み、本文確認、再送、ログ表示に対応しました。
- 送信ログにキャンペーン情報を記録できます。

### ドキュメント

- `README.md` と `README.ja.md` を更新しました。
- 詳細マニュアルを追加しました。
- `docs/user-manual.en.md`
- `docs/user-manual.ja.md`
- `docs/images` にスクリーンショットを追加しました。

### 注意事項

- 実送信前には必ず Mail Preview と Preflight Check を確認してください。
- 大量送信では、SMTP提供元の制限に合わせて余裕のある送信速度を設定してください。
- 同じSMTP設定で他のPCは成功し、1台だけ証明書検証エラーが出る場合は、そのPCの証明書ストア、時刻、ウイルス対策、プロキシ、SSL検査設定を確認してください。
