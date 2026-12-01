# ✉️ CsvMail Sender

## CSVデータから差し込みメールを作成・確認・SMTP送信するWindows Formsアプリ

**CsvMail Sender は、CSVの行データをメールテンプレートに差し込み、プレビュー、送信前チェック、SMTPプロファイル、添付ファイル、スケジュール送信、送信履歴管理を備えたメール送信アプリです。**

[公式サイト](https://stayhomelab.net/csvmail-sender/) | [English](README.md) | [日本語](README.ja.md)

[概要](#概要) ・ [スクリーンショット](#スクリーンショット) ・ [主な機能](#主な機能) ・ [動作環境](#動作環境) ・ [ビルド](#ビルド) ・ [基本的な使い方](#基本的な使い方) ・ [テンプレートタグ](#テンプレートタグ) ・ [SMTP設定](#smtp設定) ・ [ドキュメント](#ドキュメント) ・ [注意事項](#注意事項)

![version](https://img.shields.io/badge/version-1.0.4-blue)
![license](https://img.shields.io/badge/license-MIT-green)
![platform](https://img.shields.io/badge/platform-Windows-orange)
![app](https://img.shields.io/badge/app-WinForms-purple)
![language](https://img.shields.io/badge/language-C%23-blueviolet)
![csv](https://img.shields.io/badge/CSV-supported-brightgreen)
![smtp](https://img.shields.io/badge/SMTP-MailKit-lightgrey)

[![Ko-fi](https://img.shields.io/badge/Ko--fi-Support%20StayHomeLabNet-ff5e5b?style=for-the-badge&logo=kofi&logoColor=white)](https://ko-fi.com/stayhomelabnet)
[![Buy Me a Coffee](https://img.shields.io/badge/Buy%20Me%20a%20Coffee-Support%20StayHomeLabNet-ffdd00?style=for-the-badge&logo=buymeacoffee&logoColor=black)](https://buymeacoffee.com/stayhomelabnet)

**CsvMail Sender が役に立った場合は、プロジェクトの支援をご検討ください。**

---

## 概要

CsvMail Sender は、CSV の行データをメールテンプレートに差し込み、複数宛先へメール送信するための Windows Forms アプリです。1つのCSVファイル、またはフォルダー内の複数CSVを読み込み、差し込み後のメールをプレビューし、送信前チェックを行ったうえで、選択した行をSMTP経由で送信できます。

現在のバージョン: `v1.0.4`

## スクリーンショット

![CsvMail Sender メイン画面](docs/images/CsvMailSender.ja.png)

![メールプレビュー](docs/images/CsvMailSenderMailPreview.ja.png)

## 主な機能

- 1つのCSVファイル、または複数CSVを含むフォルダーの読み込み
- UTF-8、UTF-8 BOM、Shift-JIS CP932 などの文字コード判定
- 重複CSVヘッダー、空CSVヘッダーの拒否
- CSVプレビューとメールプレビュー
- `[[氏名]]` や `[[プラン]]` のようなテンプレートタグ差し込み
- `[[if:会社名]]...[[else]]...[[endif]]` の条件分岐と入れ子条件
- `[[if:言語=JA]]...[[else]]...[[endif]]` のような比較条件分岐を件名・本文で利用
- Available Tags からのタグ挿入、`[[` 入力によるタグ補完
- 固定CC/BCC、CSV列によるCC/BCC指定
- 共通添付、CSV列による行ごとの添付
- CSV列内の添付パスを対象CSVフォルダー配下に制限し、パストラバーサル（`..`）やUNCパスをブロック
- Text / HTML メール切替（HTML形式ではCSV差し込み値を自動HTMLエスケープ）
- ホワイトリスト方式のHTMLプレビュー無害化と外部ナビゲーション遮断
- 不正/空メール、テンプレート構文エラー、危険な添付パス、空タグ、添付なし、重複、同一ドメイン集中などの送信前チェック
- ドライランレポートのCSV（数式インジェクション対策付き）/HTML出力
- 送信前の最終確認サマリー
- 複数SMTPプロファイル管理、認証なしSMTPリレー対応、バッチ送信中のSMTP接続再利用、テスト送信
- 送信間隔、1分あたり上限、同一ドメイン待機による送信速度制御
- メールプレビューと送信中画面での送信完了目安・残り時間目安の表示
- スケジュール送信
- 送信中の一時停止、再開、停止、失敗行の再送、結果出力、ログ表示
- Stop時のアクティブなSMTP処理キャンセルと安全な完了処理
- 送信履歴の検索、再送、選択分削除、全履歴削除、ログ表示
- テンプレート履歴、差分表示、復元
- 設定とテンプレートのatomic保存
- 英語 / 日本語 UI 切替
- Basic / Advanced UI モード切替
- 設定のエクスポート/インポート、設定ファイル場所を開く機能
- アプリ内アップデート機能（`ヘルプ > アップデートを確認...`、SHA-256検証付きダウンロード、自動置換・再起動）

## 動作環境

- Windows
- 開発時は .NET 10 SDK
- Windows Forms

主な依存パッケージ:

- MailKit

## ビルド

Visual Studio で `CsvMailSender.sln` を開くか、コマンドラインでビルドします。

```powershell
dotnet build "CsvMailSender.csproj"
```

テストプロジェクトを実行する場合:

```powershell
dotnet run --project "CsvMailSender.Tests\CsvMailSender.Tests.csproj"
```

## v1.0.4 の更新内容

- HTMLメール作成時にCSVタグの差し込み値を自動HTMLエスケープし、HTMLインジェクションや記号によるレイアウト崩れを防止しました。
- HTMLプレビューのサニタイザーを文字単位パーサーによるホワイトリスト方式に刷新し、`WebBrowser` の外部ナビゲーションを遮断しました。
- CSV添付列で指定できるパスを対象CSVフォルダー配下に制限し、`..` による上位参照・外部絶対パス・UNCパスをブロックするようにしました。
- 設定インポート時にUNCパスを除去し、共通添付パスのクリア確認を追加、インポート直後の自動CSV読み込みを抑止し、新テンプレートの検証・保存完了後に旧テンプレートを整理するようにしました。
- ドライランCSVレポートおよび送信結果CSV出力時に、先頭文字（`=`, `+`, `-`, `@` など）の数式インジェクション対策を追加しました。
- SMTP設定で `認証を使用` をOFFにして保存した際、暗号化パスワードを空にするようにしました。
- 送信ログの作成・書き込みでI/O例外が発生した場合でも、送信進捗ダイアログが閉じられなくなる不具合を修正しました。
- テンプレートの `複製` 実行時に、複製元テンプレートの下書きスロットを上書きしてしまう不具合を修正し、全項目を安全に複製するようにしました。
- `CsvParser` を単一ステートマシンに統合し、非クォートセル途中の `"` を含む行の正確な読み込みと、クォート内末尾スペース・改行の保持に対応しました。
- 短時間に連続してテンプレート保存した際のバックアップファイル名衝突を防止しました。
- 無効行が間に挟まった場合でも、送信間隔・1分あたり上限・同一ドメイン待機が確実に適用されるようにしました。
- メールアドレス検証と宛先分割を `MimeKit` ベースに統一し、カンマを含む引用符付き表示名（`"Yamada, Taro" <taro@example.com>`）や差出人名の上書きに対応しました。
- 送信前チェックとドライランHTMLレポートを改善しました（テンプレート構文エラー・安全でない添付パスの表示、空宛先の二重計上解消、`Info` のみの正常行を緑表示に修正）。
- バッチ送信中の単一SMTP接続再利用（切断時の自動再接続付き）、タグ詳細の相対添付存在率の修正、フォルダーCSV選択時の品質情報保持、日本語UIでのStatusフィルター対応、再送後の画面自動更新、動的生成コントロール・タイマーの明示的破棄を実装しました。
- Onigiri Editor の仕組みを参考に、アプリ内バージョン更新機能（`ヘルプ > アップデートを確認...`）を追加しました。起動時・定期的なGitHubリリース確認、メイン画面の更新通知バナー、リリースノート表示、URL許可リストおよびSHA-256検証付きバイナリダウンロード、ワンクリックでの自己置換・再起動（または終了時適用）、バージョン単位のスキップ、更新間隔などのクイック設定に対応しています。

## v1.0.3 の更新内容

- `[[if:Language=JA]]...[[else]]...[[endif]]` や `[[if:Language!=JA]]...[[endif]]` のような比較条件分岐を追加しました。
- 比較条件分岐は件名と本文の両方で使えるため、CSVの `Language` 列に応じて1つのテンプレートで英語/日本語を切り替えられます。
- `Language=EN` と `Language=JA` の分岐を試せるように、同梱サンプルCSVとテンプレートを更新しました。
- README、リリースノート、ユーザーマニュアルを v1.0.3 向けに更新しました。
- 認証なしSMTPに対応し、`Use Authentication` を追加しました。
- SMTP暗号化表示を `SSL/TLS`、`STARTTLS` に修正しました。
- メールプレビューと送信中画面に、送信完了までの目安と残り時間目安を表示しました。
- 送信間隔、1分あたり上限、同一ドメイン待機を考慮した所要時間計算を改善しました。
- 送信履歴に `選択分を削除` と `履歴をすべて削除` を追加しました。
- Stop時にアクティブなSMTP処理もキャンセルし、進捗画面が安全に完了するようにしました。
- CSV読み込み失敗時に、前回読み込んだCSVデータが内部に残らないようにしました。
- サンプルCSVの添付パスを、CSVフォルダー基準の相対パス仕様に合わせました。
- 送信直前にも添付ファイルの存在を確認するようにしました。
- CSV添付列の相対パスを、対象CSVファイルのあるフォルダー基準で解決するようにしました。
- 空CSVヘッダーを読み込み時に拒否するようにしました。
- 送信ログファイル名の衝突を避けるため、ミリ秒とGUIDを含めるようにしました。
- HTMLプレビューで外部URLリソースをブロックするようにしました。
- 設定/テンプレート保存のatomic化と、テンプレート名変更時の保存順を安全化しました。
- CSV読み込みプロファイルに送信間隔、1分あたり上限、同一ドメイン待機が保存されるようにしました。
- サンプル、CSV読み込み失敗、認証なしSMTP設定、送信キャンセル、履歴削除、テンプレート名変更保存のテストを追加しました。

## 基本的な使い方

1. `設定 > SMTP設定` でSMTPを設定します。
2. `参照` でCSVファイルを読み込むか、`フォルダー参照` で複数CSVを読み込みます。
3. `メール列` で宛先メールアドレス列を選択します。
4. `テンプレート編集` でテンプレートを選択または作成します。
5. 件名や本文に `[[氏名]]` のようなCSVタグを入れます。
6. `CSVプレビュー` でCSVの内容を確認します。
7. `メールプレビュー` で差し込み後のメール、添付、送信時間目安を確認します。
8. `送信前チェック` で問題を確認します。
9. メールプレビューから1行だけテスト送信します。
10. `送信開始` で最終確認サマリーを確認してから送信します。

## サンプル

`samples` フォルダーに英語版・日本語版のサンプルがあります。

| ファイル | 用途 |
| --- | --- |
| `sample_recipients_utf8.csv` | 英語版サンプルCSV |
| `sample_template_business_notice.txt` | 英語版テンプレート入力例 |
| `sample_template_business_notice.json` | 英語版テンプレートJSON |
| `sample_recipients_utf8.ja.csv` | 日本語版サンプルCSV |
| `sample_template_business_notice.ja.txt` | 日本語版テンプレート入力例 |
| `sample_template_business_notice.ja.json` | 日本語版テンプレートJSON |
| `sample_attachment.txt` | 添付確認用ファイル |

英語版CSVの列:

```text
Email, Name, Company, Department, Title, Plan, Expiration Date, Language, CC, BCC, Attachment, Notes
```

日本語版CSVの列:

```text
メール, 氏名, 会社名, 部署, 役職, プラン, 有効期限, 言語, CC, BCC, 添付ファイル, 備考
```

同梱サンプルCSVの添付列は `sample_attachment.txt` を参照します。相対添付パスは、CSVファイルがあるフォルダーを基準に解決されます。

## テンプレートタグ

基本タグ:

```text
[[氏名]] 様

現在のプラン: [[プラン]]
有効期限: [[有効期限]]
```

条件分岐の例:

```text
[[if:会社名]]
[[会社名]] [[部署]] [[役職]] の [[氏名]] 様
[[else]]
[[部署]] [[役職]] の [[氏名]] 様
[[endif]]
```

比較条件分岐の例:

```text
[[if:Language=EN]]
Dear [[Name]],

Thank you for your continued support.
[[else]]
[[Name]] 様

いつもお世話になっております。
[[endif]]
```

たとえばCSVの `Language` 列に、英語ユーザーなら `EN`、日本語ユーザーなら `JA` が入っている場合、1つのテンプレートで `EN` の行には英語、`JA` の行には日本語のメールを送れます。同じ書き方は件名にも使えます。

正確な列名を入れるには、`Available Tags` または件名/本文で `[[` 補完を使うのがおすすめです。

## SMTP設定

SMTP設定は次から開きます。

```text
設定 > SMTP設定
```

主な項目:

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

SMTPサーバーがユーザー名/パスワード認証を必要とする場合は `Use Authentication` をONにします。社内SMTPリレーなど、認証不要のSMTPサーバーではOFFにします。SMTPパスワードはローカルに保存され、設定エクスポートには含まれません。

`Test Send` でSMTP設定を確認できます。

## ドキュメント

詳しい操作手順:

- [英語版ユーザーマニュアル](docs/user-manual.en.md)
- [日本語版ユーザーマニュアル](docs/user-manual.ja.md)

## ディレクトリ構成

- `Forms`: Windows Forms 画面とUIコントローラー
- `Services`: CSV読み込み、テンプレート描画、SMTP送信、ログ、送信前チェック、設定移行
- `Models`: アプリ設定、テンプレート、CSVデータ、生成メール、送信ログ
- `Controls`: 共通WinFormsコントロール
- `Utils`: アプリパス、UIスタイル、アイコン、共通ユーティリティ
- `samples`: サンプルCSV、テンプレート、添付ファイル
- `docs`: ユーザーマニュアルとスクリーンショット

## 注意事項

- 実送信前に必ず `メールプレビュー`、`送信前チェック`、最終確認サマリーを確認してください。
- CSV の重複ヘッダーまたは空ヘッダーは読み込み時に拒否されます。
- 大量送信時は `送信間隔（秒）`、`1分あたり上限`、`同一ドメイン待機` を設定してください。
- SMTPサーバーの送信制限や認証方式は利用環境により異なります。
- Stopは可能な限り送信中処理をキャンセルしますが、SMTPサーバー側で処理中のメールがどう扱われるかはサーバー仕様に依存する場合があります。
- `ファイル > 設定ファイルの場所を開く` から `%APPDATA%\CsvMailSender` を開けます。
