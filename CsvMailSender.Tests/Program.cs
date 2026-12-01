using System.Text;
using CsvMailSender.Forms;
using CsvMailSender.Models;
using CsvMailSender.Services;

Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

var tests = new (string Name, Action Test)[]
{
    ("CsvLoader reads Shift-JIS Japanese CSV", CsvLoaderTests.ReadsShiftJisJapaneseCsv),
    ("CsvLoader handles quoted delimiters and multiline fields", CsvLoaderTests.HandlesQuotedDelimitersAndMultilineFields),
    ("CsvLoader auto delimiter ignores delimiters inside quotes", CsvLoaderTests.AutoDelimiterIgnoresQuotedDelimiters),
    ("CsvLoader recovers from wrong delimiter when header would be one column", CsvLoaderTests.RecoversFromWrongDelimiterWhenHeaderWouldBeOneColumn),
    ("CsvLoader loads a folder of CSV files", CsvLoaderTests.LoadsFolderOfCsvFiles),
    ("CsvLoader reports folder CSV quality", CsvLoaderTests.ReportsFolderCsvQuality),
    ("CsvLoader rejects duplicate headers", CsvLoaderTests.RejectsDuplicateHeaders),
    ("CsvLoader rejects empty headers", CsvLoaderTests.RejectsEmptyHeaders),
    ("CsvLoader rejects unclosed quoted fields", CsvLoaderTests.RejectsUnclosedQuotedFields),
    ("CsvLoader rejects characters after closing quote", CsvLoaderTests.RejectsCharactersAfterClosingQuote),
    ("CsvLoader warns about large row counts", CsvLoaderTests.WarnsAboutLargeRowCounts),
    ("CsvDataSet filter keeps selected source files", CsvLoaderTests.FiltersFolderRowsBySourceFile),
    ("CsvWorkflowController clears stale CSV after manual load failure", CsvWorkflowControllerTests.ClearsStaleCsvAfterManualLoadFailure),
    ("CsvSelectionService keeps selected source files", CsvSelectionServiceTests.KeepsSelectedSourceFiles),
    ("Csv selection preserves existing choices and selects new files", CsvLoaderTests.PreservesExistingChoicesAndSelectsNewFiles),
    ("TemplateRenderer renders tags, conditionals, recipients, and attachments", TemplateRendererTests.RendersTemplateFeatures),
    ("GeneratedMailBuilder renders all CSV rows", TemplateRendererTests.GeneratedMailBuilderRendersAllRows),
    ("TemplateRenderer carries source CSV file path", TemplateRendererTests.CarriesSourceCsvFilePath),
    ("TemplateRenderer resolves relative attachment paths from CSV folder", TemplateRendererTests.ResolvesRelativeAttachmentPathsFromCsvFolder),
    ("TemplateRenderer renders bundled sample files", TemplateRendererTests.RendersBundledSampleFiles),
    ("TemplateStore loads Japanese sample template JSON", TemplateRendererTests.LoadsJapaneseSampleTemplateJson),
    ("TemplateRenderer only reports empty values for required tags", TemplateRendererTests.ReportsOnlyRequiredEmptyTags),
    ("TemplateRenderer reports validation errors", TemplateRendererTests.ReportsValidationErrors),
    ("TemplateRenderer reports conditional syntax errors", TemplateRendererTests.ReportsConditionalSyntaxErrors),
    ("TemplateRenderer renders comparison conditionals", TemplateRendererTests.RendersComparisonConditionals),
    ("TemplateRenderer renders nested conditionals", TemplateRendererTests.RendersNestedConditionals),
    ("TemplateDraftService migrates legacy draft fields", TemplateDraftServiceTests.MigratesLegacyDraftFields),
    ("SettingsStore returns defaults for corrupt settings JSON", SettingsStoreTests.ReturnsDefaultsForCorruptJson),
    ("SettingsStore persists SMTP authentication setting", SmtpSettingsPersistenceTests.PersistsUseAuthenticationFalse),
    ("SMTP profile clones preserve authentication setting", SmtpSettingsPersistenceTests.ClonesUseAuthenticationFalse),
    ("SettingsTransfer preserves current SMTP authentication setting on import", SmtpSettingsPersistenceTests.ImportPreservesCurrentSmtpAuthenticationSettings),
    ("TemplateStore skips corrupt template JSON", TemplateStoreTests.SkipsCorruptTemplateJson),
    ("TemplateStore keeps colliding sanitized names separate", TemplateStoreTests.KeepsCollidingSanitizedNamesSeparate),
    ("TemplateStore renames after saving new template file", TemplateStoreTests.RenamesAfterSavingNewTemplateFile),
    ("TemplateStore loads legacy sanitized file names", TemplateStoreTests.LoadsLegacySanitizedFileNames),
    ("MailPreviewHtmlRenderer removes active HTML from preview", MailPreviewHtmlRendererTests.RemovesActiveHtmlFromPreview),
    ("PreflightCheckService reports row, duplicate, and domain issues", PreflightCheckServiceTests.ReportsExpectedIssues),
    ("PreflightCheckService reports safety heuristic issues", PreflightCheckServiceTests.ReportsSafetyHeuristicIssues),
    ("SendQueueService stop releases paused countdown", SendQueueServiceTests.StopReleasesPausedCountdown),
    ("SendQueueService does not rate limit invalid rows", SendQueueServiceTests.DoesNotRateLimitInvalidRows),
    ("SendQueueService stop cancels active send and completes", SendQueueServiceTests.StopCancelsActiveSendAndCompletes),
    ("SendLogWriter redacts private fields by default", SendHistoryStoreTests.RedactsPrivateFieldsByDefault),
    ("SendHistoryStore deletes logs older than retention cutoff", SendHistoryStoreTests.DeletesLogsOlderThanRetentionCutoff),
    ("SendHistoryStore deletes selected JSONL history items", SendHistoryStoreTests.DeletesSelectedJsonlItems),
    ("SendHistoryStore deletes all log files", SendHistoryStoreTests.DeletesAllLogFiles),
    ("SendFinalSummaryBuilder summarizes selected mails", SendFinalSummaryBuilderTests.SummarizesSelectedMails),
    ("SendDurationEstimator estimates configured waits", SendDurationEstimatorTests.EstimatesConfiguredWaits),
    ("LocalizationService switches English and Japanese", LocalizationServiceTests.SwitchesEnglishAndJapanese),
    ("LocalizationService localizes send error modes", LocalizationServiceTests.LocalizesSendErrorModes),
    ("TemplateRenderer HTML-encodes CSV values in HTML mode", SecurityAndBugFixTests.HtmlEncodesCsvValuesInHtmlMode),
    ("MailPreviewHtmlRenderer whitelist sanitizer blocks style/tight-attr/nested/UNC", SecurityAndBugFixTests.SanitizesBypassPatternsInHtmlPreview),
    ("TemplateRenderer blocks traversal, external, and UNC CSV attachments", SecurityAndBugFixTests.BlocksUnsafeCsvAttachmentPaths),
    ("SettingsTransfer sanitizes UNC paths and rejects duplicate/empty templates", SecurityAndBugFixTests.SettingsTransferSanitizesAndValidatesOnImport),
    ("CsvExportUtil neutralizes spreadsheet formula prefixes", SecurityAndBugFixTests.NeutralizesFormulaPrefixesOnCsvExport),
    ("SmtpSettingsEditorAdapter clears encrypted password when auth is off", SecurityAndBugFixTests.ClearsPasswordWhenAuthenticationDisabled),
    ("SendQueueService completes safely when log writer throws I/O error", SecurityAndBugFixTests.CompletesSafelyOnLoggerFailure),
    ("TemplateWorkflowController duplicate does not overwrite source draft", SecurityAndBugFixTests.DuplicateDoesNotOverwriteSourceDraft),
    ("CsvLoader handles mid-field quotes and preserves trailing spaces in quotes", SecurityAndBugFixTests.CsvParserHandlesMidFieldQuotesAndQuotedTrailingSpaces),
    ("TemplateStore rapid saves do not collide on backup file names", SecurityAndBugFixTests.RapidTemplateSavesCreateDistinctBackups),
    ("SendQueueService enforces rate limit across intervening invalid rows", SecurityAndBugFixTests.RateLimitsAcrossInterveningInvalidRows),
    ("EmailValidator and RecipientResolver handle quoted commas and display names", SecurityAndBugFixTests.HandlesQuotedDisplayNamesAndRejectsMultipleTo),
    ("PreflightCheckService and ReportExporter handle syntax/empty-to/info-only rows", SecurityAndBugFixTests.PreflightHandlesSyntaxEmptyToAndOkReportClass),
    ("TagDetails, CsvSelection, and MailPreviewFilter fixes work as expected", SecurityAndBugFixTests.VerifiesTagAttachmentRateFileQualityAndLocalizedFilter),
    ("SmtpMailSender reuses single connection across batch session", SecurityAndBugFixTests.ReusesSingleSmtpConnectionAcrossBatchSession),
    ("AppUpdateService parses releases, selects platform asset, and enforces URL allowlist", AppUpdateServiceTests.ParsesReleasesSelectsAssetAndEnforcesAllowlist),
    ("AppUpdateService verifies SHA-256 digest and blocks tampered/redirected downloads", AppUpdateServiceTests.VerifiesSha256AndBlocksBadRedirects),
    ("AppUpdateService builds safe Windows self-replace PowerShell launcher", AppUpdateServiceTests.BuildsSafeWindowsSelfReplaceScript),
    ("AppUpdate settings persist and transfer cleanly", AppUpdateServiceTests.UpdateSettingsPersistAndTransfer)
};

var passed = 0;
var failed = 0;

foreach (var (name, test) in tests)
{
    try
    {
        test();
        passed++;
        Console.WriteLine($"PASS {name}");
    }
    catch (Exception ex)
    {
        failed++;
        Console.WriteLine($"FAIL {name}");
        Console.WriteLine($"     {ex.GetType().Name}: {ex.Message}");
    }
}

Console.WriteLine();
Console.WriteLine($"Total: {tests.Length}, Passed: {passed}, Failed: {failed}");

return failed == 0 ? 0 : 1;

internal static class CsvLoaderTests
{
    public static void ReadsShiftJisJapaneseCsv()
    {
        var path = TestFiles.WriteText(
            "shift_jis.csv",
            "\u30e1\u30fc\u30eb\u30a2\u30c9\u30ec\u30b9,\u540d\u524d\r\nuser@example.com,\u5c71\u7530\u592a\u90ce\r\n",
            Encoding.GetEncoding(932));

        var dataSet = new CsvLoader().Load(path, CsvDelimiterMode.Auto);

        Assert.Equal("Shift-JIS (CP932)", dataSet.EncodingName);
        Assert.Equal("\u30e1\u30fc\u30eb\u30a2\u30c9\u30ec\u30b9", dataSet.Headers[0]);
        Assert.Equal("\u540d\u524d", dataSet.Headers[1]);
        Assert.Equal("user@example.com", dataSet.Rows[0].Values["\u30e1\u30fc\u30eb\u30a2\u30c9\u30ec\u30b9"]);
        Assert.Equal("\u5c71\u7530\u592a\u90ce", dataSet.Rows[0].Values["\u540d\u524d"]);
    }

    public static void HandlesQuotedDelimitersAndMultilineFields()
    {
        var path = TestFiles.WriteUtf8(
            "quoted_multiline.csv",
            "Email,Note\r\n\"a@example.com\",\"Hello, \"\"CSV\"\"\r\nLine2\"\r\n");

        var dataSet = new CsvLoader().Load(path, CsvDelimiterMode.Auto);

        Assert.Equal(',', dataSet.Delimiter);
        Assert.Equal(1, dataSet.Rows.Count);
        Assert.Equal("a@example.com", dataSet.Rows[0].Values["Email"]);
        Assert.Equal("Hello, \"CSV\"\r\nLine2", dataSet.Rows[0].Values["Note"]);
    }

    public static void AutoDelimiterIgnoresQuotedDelimiters()
    {
        var path = TestFiles.WriteUtf8(
            "semicolon.csv",
            "\"Last, First\";Email\r\n\"Yamada, Taro\";a@example.com\r\n");

        var dataSet = new CsvLoader().Load(path, CsvDelimiterMode.Auto);

        Assert.Equal(';', dataSet.Delimiter);
        Assert.Equal("Last, First", dataSet.Headers[0]);
        Assert.Equal("Yamada, Taro", dataSet.Rows[0].Values["Last, First"]);
        Assert.Equal("a@example.com", dataSet.Rows[0].Values["Email"]);
    }

    public static void RecoversFromWrongDelimiterWhenHeaderWouldBeOneColumn()
    {
        var path = TestFiles.WriteUtf8(
            "wrong_delimiter.csv",
            "Email,Name,Company\r\na@example.com,Alice,Example Inc.\r\n");

        var dataSet = new CsvLoader().Load(path, CsvDelimiterMode.Pipe);

        Assert.Equal(',', dataSet.Delimiter);
        Assert.SequenceEqual(["Email", "Name", "Company"], dataSet.Headers);
        Assert.Equal("a@example.com", dataSet.Rows[0].Values["Email"]);
    }

    public static void LoadsFolderOfCsvFiles()
    {
        var folder = TestFiles.CreateDirectory("csv_folder");
        File.WriteAllText(Path.Combine(folder, "a.csv"), "Email,Name\r\na@example.com,Alice\r\n", new UTF8Encoding(false));
        File.WriteAllText(Path.Combine(folder, "b.csv"), "Email,Company\r\nb@example.com,Example Inc.\r\n", new UTF8Encoding(false));

        var dataSet = new CsvLoader().LoadFolder(folder, CsvDelimiterMode.Auto);

        Assert.True(dataSet.IsFolderSource);
        Assert.Equal(2, dataSet.SourceFileCount);
        Assert.Equal(2, dataSet.Rows.Count);
        Assert.SequenceEqual(["Email", "Name", "Company"], dataSet.Headers);
        Assert.Equal("Alice", dataSet.Rows[0].Values["Name"]);
        Assert.Equal("", dataSet.Rows[0].Values["Company"]);
        Assert.Equal("", dataSet.Rows[1].Values["Name"]);
        Assert.Equal("Example Inc.", dataSet.Rows[1].Values["Company"]);
        Assert.Equal("a.csv", Path.GetFileName(dataSet.Rows[0].SourceFilePath));
        Assert.Equal("b.csv", Path.GetFileName(dataSet.Rows[1].SourceFilePath));
    }

    public static void ReportsFolderCsvQuality()
    {
        var folder = TestFiles.CreateDirectory("csv_quality_folder");
        File.WriteAllText(Path.Combine(folder, "a.csv"), "Email,Name\r\na@example.com,Alice\r\n", new UTF8Encoding(false));
        File.WriteAllText(Path.Combine(folder, "b.csv"), "Email,Company\r\nb@example.com,Example Inc.\r\nbad@example.com,Company,Extra\r\n", new UTF8Encoding(false));

        var dataSet = new CsvLoader().LoadFolder(folder, CsvDelimiterMode.Auto);

        Assert.Equal(2, dataSet.FileQuality.Count);
        var first = dataSet.FileQuality.First(item => item.FileName == "a.csv");
        var second = dataSet.FileQuality.First(item => item.FileName == "b.csv");
        Assert.Equal(2, first.ColumnCount);
        Assert.SequenceEqual(["Email", "Name"], first.Headers);
        Assert.SequenceEqual(["Name"], second.MissingColumns);
        Assert.SequenceEqual(["Company"], second.ExtraColumns);
        Assert.Equal(1, second.RowFormatIssueCount);
    }

    public static void RejectsDuplicateHeaders()
    {
        var path = TestFiles.WriteUtf8(
            "duplicate_headers.csv",
            "Email,email,Name\r\nfirst@example.com,second@example.com,Alice\r\n");

        var ex = Assert.Throws<InvalidOperationException>(() => new CsvLoader().Load(path, CsvDelimiterMode.Auto));

        Assert.Contains("duplicate column", ex.Message);
        Assert.Contains("Email", ex.Message);
    }

    public static void RejectsEmptyHeaders()
    {
        var path = TestFiles.WriteUtf8(
            "empty_headers.csv",
            "Email,,Name\r\nfirst@example.com,hidden,Alice\r\n");

        var ex = Assert.Throws<InvalidOperationException>(() => new CsvLoader().Load(path, CsvDelimiterMode.Auto));

        Assert.Contains("empty column", ex.Message);
        Assert.Contains("2", ex.Message);
    }

    public static void RejectsUnclosedQuotedFields()
    {
        var path = TestFiles.WriteUtf8(
            "unclosed_quote.csv",
            "Email,Note\r\na@example.com,\"Hello\r\nstill open\r\n");

        var ex = Assert.Throws<InvalidOperationException>(() => new CsvLoader().Load(path, CsvDelimiterMode.Auto));

        Assert.Contains("CSV format error at line 2", ex.Message);
        Assert.Contains("Quoted field was not closed", ex.Message);
    }

    public static void RejectsCharactersAfterClosingQuote()
    {
        var path = TestFiles.WriteUtf8(
            "bad_after_quote.csv",
            "Email,Note\r\na@example.com,\"Hello\"x\r\n");

        var ex = Assert.Throws<InvalidOperationException>(() => new CsvLoader().Load(path, CsvDelimiterMode.Auto));

        Assert.Contains("CSV format error at line 2", ex.Message);
        Assert.Contains("Unexpected character after closing quote", ex.Message);
    }

    public static void WarnsAboutLargeRowCounts()
    {
        var builder = new StringBuilder("Email,Name\r\n");
        for (var i = 0; i < 10000; i++)
        {
            builder.Append("user");
            builder.Append(i);
            builder.Append("@example.com,User ");
            builder.Append(i);
            builder.Append("\r\n");
        }

        var path = TestFiles.WriteUtf8("large_rows.csv", builder.ToString());

        var dataSet = new CsvLoader().Load(path, CsvDelimiterMode.Auto);

        Assert.Equal(10000, dataSet.Rows.Count);
        Assert.True(dataSet.FileQuality[0].Warnings.Any(warning => warning.Contains("Large row count", StringComparison.Ordinal)));
    }

    public static void FiltersFolderRowsBySourceFile()
    {
        var folder = TestFiles.CreateDirectory("csv_filter_folder");
        var firstFile = Path.Combine(folder, "a.csv");
        var secondFile = Path.Combine(folder, "b.csv");
        File.WriteAllText(firstFile, "Email,Name\r\na@example.com,Alice\r\n", new UTF8Encoding(false));
        File.WriteAllText(secondFile, "Email,Name\r\nb@example.com,Bob\r\n", new UTF8Encoding(false));

        var dataSet = new CsvLoader().LoadFolder(folder, CsvDelimiterMode.Auto);
        var selectedRows = dataSet.Rows
            .Where(row => string.Equals(row.SourceFilePath, secondFile, StringComparison.OrdinalIgnoreCase))
            .Select((row, index) => new CsvRowData
            {
                RowNumber = index + 1,
                SourceFilePath = row.SourceFilePath,
                Values = new Dictionary<string, string>(row.Values, StringComparer.OrdinalIgnoreCase)
            })
            .ToList();

        Assert.Equal(1, selectedRows.Count);
        Assert.Equal(1, selectedRows[0].RowNumber);
        Assert.Equal("b@example.com", selectedRows[0].Values["Email"]);
        Assert.Equal("b.csv", Path.GetFileName(selectedRows[0].SourceFilePath));
    }

    public static void PreservesExistingChoicesAndSelectsNewFiles()
    {
        var previousFiles = new[] { "a.csv", "b.csv" };
        var previouslySelectedFiles = new HashSet<string>(["a.csv"], StringComparer.OrdinalIgnoreCase);
        var reloadedFiles = new[] { "a.csv", "b.csv", "c.csv" };

        var selectedAfterReload = reloadedFiles
            .Where(file => !previousFiles.Contains(file, StringComparer.OrdinalIgnoreCase) ||
                           previouslySelectedFiles.Contains(file))
            .ToArray();

        Assert.SequenceEqual(["a.csv", "c.csv"], selectedAfterReload);
    }
}

internal static class TemplateRendererTests
{
    public static void RendersTemplateFeatures()
    {
        var attachmentPath = TestFiles.WriteUtf8("attachment.txt", "attachment");
        var row = new CsvRowData
        {
            RowNumber = 1,
            Values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["Email"] = "to@example.com",
                ["Name"] = "Yamada",
                ["Company"] = "",
                ["Cc"] = "cc@example.com; fixed@example.com",
                ["Bcc"] = "bcc@example.com",
                ["Attachment"] = attachmentPath
            }
        };
        var template = new MailTemplate
        {
            Subject = "Hello [[Name]]",
            Body = "[[if:Company]]Company: [[Company]][[else]]No company[[endif]]",
            CcAddresses = "fixed@example.com",
            CcColumnName = "Cc",
            BccColumnName = "Bcc",
            AttachmentColumnName = "Attachment",
            CommonAttachmentPaths = [attachmentPath]
        };

        var mail = new TemplateRenderer().Render(row, template, "Email");

        Assert.True(mail.IsValid, string.Join(Environment.NewLine, mail.ValidationErrors));
        Assert.Equal("to@example.com", mail.ToAddress);
        Assert.Equal("Hello Yamada", mail.Subject);
        Assert.Equal("No company", mail.Body);
        Assert.SequenceEqual(["fixed@example.com", "cc@example.com"], mail.CcAddresses);
        Assert.SequenceEqual(["bcc@example.com"], mail.BccAddresses);
        Assert.SequenceEqual([attachmentPath], mail.AttachmentPaths);
    }

    public static void CarriesSourceCsvFilePath()
    {
        var sourceFilePath = Path.Combine(TestFiles.Root, "source.csv");
        var row = new CsvRowData
        {
            RowNumber = 1,
            SourceFilePath = sourceFilePath,
            Values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["Email"] = "to@example.com"
            }
        };
        var template = new MailTemplate
        {
            Subject = "Subject",
            Body = "Body"
        };

        var mail = new TemplateRenderer().Render(row, template, "Email");

        Assert.Equal(sourceFilePath, mail.SourceFilePath);
    }

    public static void ResolvesRelativeAttachmentPathsFromCsvFolder()
    {
        var folder = TestFiles.CreateDirectory("relative_attachment");
        var csvPath = Path.Combine(folder, "recipients.csv");
        var attachmentPath = Path.Combine(folder, "files", "a.txt");
        Directory.CreateDirectory(Path.GetDirectoryName(attachmentPath)!);
        File.WriteAllText(attachmentPath, "attachment", Encoding.UTF8);
        var row = new CsvRowData
        {
            RowNumber = 1,
            SourceFilePath = csvPath,
            Values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["Email"] = "to@example.com",
                ["Attachment"] = "files\\a.txt"
            }
        };
        var template = new MailTemplate
        {
            Subject = "Subject",
            Body = "Body",
            AttachmentColumnName = "Attachment"
        };

        var mail = new TemplateRenderer().Render(row, template, "Email");

        Assert.True(mail.IsValid, string.Join(Environment.NewLine, mail.ValidationErrors));
        Assert.SequenceEqual([attachmentPath], mail.AttachmentPaths);
    }

    public static void LoadsJapaneseSampleTemplateJson()
    {
        var json = File.ReadAllText(Path.Combine("samples", "sample_template_business_notice.ja.json"), Encoding.UTF8);
        var template = System.Text.Json.JsonSerializer.Deserialize<MailTemplate>(json);

        Assert.True(template is not null);
        Assert.Contains("[[if:言語=JA]]", template!.Subject);
        Assert.Equal("添付ファイル", template.AttachmentColumnName);
        Assert.SequenceEqual(["氏名", "プラン", "有効期限", "言語"], template.RequiredTags);
    }

    public static void RendersBundledSampleFiles()
    {
        AssertSampleRenders(
            Path.Combine("samples", "sample_recipients_utf8.csv"),
            Path.Combine("samples", "sample_template_business_notice.json"),
            "Email");
        AssertSampleRenders(
            Path.Combine("samples", "sample_recipients_utf8.ja.csv"),
            Path.Combine("samples", "sample_template_business_notice.ja.json"),
            "メール");
    }

    private static void AssertSampleRenders(string csvPath, string templatePath, string emailColumnName)
    {
        var dataSet = new CsvLoader().Load(csvPath, CsvDelimiterMode.Auto);
        var json = File.ReadAllText(templatePath, Encoding.UTF8);
        var template = System.Text.Json.JsonSerializer.Deserialize<MailTemplate>(json);

        Assert.True(template is not null);
        var mails = new GeneratedMailBuilder(new TemplateRenderer()).Build(dataSet, template!, emailColumnName);

        Assert.Equal(dataSet.Rows.Count, mails.Count);
        foreach (var mail in mails)
        {
            Assert.True(mail.IsValid, string.Join(Environment.NewLine, mail.ValidationErrors));
            foreach (var attachmentPath in mail.AttachmentPaths)
            {
                Assert.True(File.Exists(attachmentPath), $"Expected attachment file to exist: {attachmentPath}");
            }
        }
    }

    public static void GeneratedMailBuilderRendersAllRows()
    {
        var dataSet = new CsvDataSet
        {
            Headers = ["Email", "Name"],
            Rows =
            [
                new CsvRowData
                {
                    RowNumber = 1,
                    Values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                    {
                        ["Email"] = "first@example.com",
                        ["Name"] = "First"
                    }
                },
                new CsvRowData
                {
                    RowNumber = 2,
                    Values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                    {
                        ["Email"] = "second@example.com",
                        ["Name"] = "Second"
                    }
                }
            ]
        };
        var template = new MailTemplate
        {
            Subject = "Hello [[Name]]",
            Body = "Body"
        };

        var mails = new GeneratedMailBuilder(new TemplateRenderer()).Build(dataSet, template, "Email");

        Assert.Equal(2, mails.Count);
        Assert.Equal("Hello First", mails[0].Subject);
        Assert.Equal("Hello Second", mails[1].Subject);
    }

    public static void ReportsValidationErrors()
    {
        var row = new CsvRowData
        {
            RowNumber = 2,
            Values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["Email"] = "not-an-email",
                ["Name"] = "",
                ["Cc"] = "invalid-cc",
                ["Attachment"] = Path.Combine(TestFiles.Root, "missing.txt")
            }
        };
        var template = new MailTemplate
        {
            Subject = "[[Name]]",
            Body = "Unknown [[Missing]]",
            CcColumnName = "Cc",
            AttachmentColumnName = "Attachment",
            RequiredTags = ["Name"]
        };

        var mail = new TemplateRenderer().Render(row, template, "Email");

        Assert.False(mail.IsValid);
        Assert.Contains("Invalid email address.", mail.ValidationErrors);
        Assert.Contains("Subject is empty.", mail.ValidationErrors);
        Assert.Contains("Invalid CC address(es): invalid-cc", mail.ValidationErrors);
        Assert.Contains("Unknown CSV tags: Missing", mail.ValidationErrors);
        Assert.Contains("Required tag values are empty: Name", mail.ValidationErrors);
        Assert.True(mail.ValidationErrors.Any(error => error.StartsWith("Attachment files not found:", StringComparison.Ordinal)));
    }

    public static void ReportsOnlyRequiredEmptyTags()
    {
        var row = new CsvRowData
        {
            RowNumber = 3,
            Values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["Email"] = "to@example.com",
                ["RequiredName"] = "",
                ["OptionalCompany"] = ""
            }
        };
        var template = new MailTemplate
        {
            Subject = "Hello",
            Body = "Name:[[RequiredName]] Company:[[OptionalCompany]]",
            RequiredTags = ["RequiredName"]
        };

        var mail = new TemplateRenderer().Render(row, template, "Email");

        Assert.Contains("Required tag values are empty: RequiredName", mail.ValidationErrors);
        Assert.False(mail.ValidationErrors.Any(error => error.Contains("OptionalCompany", StringComparison.OrdinalIgnoreCase)));
    }

    public static void ReportsConditionalSyntaxErrors()
    {
        var row = new CsvRowData
        {
            RowNumber = 1,
            Values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["Email"] = "to@example.com",
                ["Coupon"] = "YES"
            }
        };
        var missingEndIfTemplate = new MailTemplate
        {
            Subject = "Subject",
            Body = "[[if:Coupon]]Coupon text"
        };
        var extraEndIfTemplate = new MailTemplate
        {
            Subject = "Subject",
            Body = "Coupon text[[endif]]"
        };

        var missingEndIf = new TemplateRenderer().Render(row, missingEndIfTemplate, "Email");
        var extraEndIf = new TemplateRenderer().Render(row, extraEndIfTemplate, "Email");

        Assert.False(missingEndIf.IsValid);
        Assert.Contains("[[if:Coupon]] is missing matching [[endif]]", string.Join(Environment.NewLine, missingEndIf.ValidationErrors));
        Assert.False(extraEndIf.IsValid);
        Assert.Contains("[[endif]] appears without a matching [[if:...]]", string.Join(Environment.NewLine, extraEndIf.ValidationErrors));
    }

    public static void RendersComparisonConditionals()
    {
        var japaneseRow = new CsvRowData
        {
            RowNumber = 1,
            Values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["Email"] = "taro@example.com",
                ["Name"] = "太郎",
                ["Language"] = "JA"
            }
        };
        var englishRow = new CsvRowData
        {
            RowNumber = 2,
            Values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["Email"] = "john@example.com",
                ["Name"] = "John",
                ["Language"] = "EN"
            }
        };
        var template = new MailTemplate
        {
            Subject = "[[if:Language=JA]]ご案内[[else]]Notice[[endif]]",
            Body = "[[if:Language=JA]][[Name]] 様[[else]]Dear [[Name]][[endif]]\r\n[[if:Language!=JA]]English body[[else]]日本語本文[[endif]]"
        };
        var renderer = new TemplateRenderer();

        var japaneseMail = renderer.Render(japaneseRow, template, "Email");
        var englishMail = renderer.Render(englishRow, template, "Email");
        var tags = renderer.ExtractTags(template.Subject + template.Body).ToArray();

        Assert.True(japaneseMail.IsValid, string.Join(Environment.NewLine, japaneseMail.ValidationErrors));
        Assert.True(englishMail.IsValid, string.Join(Environment.NewLine, englishMail.ValidationErrors));
        Assert.Equal("ご案内", japaneseMail.Subject);
        Assert.Contains("太郎 様", japaneseMail.Body);
        Assert.Contains("日本語本文", japaneseMail.Body);
        Assert.Equal("Notice", englishMail.Subject);
        Assert.Contains("Dear John", englishMail.Body);
        Assert.Contains("English body", englishMail.Body);
        Assert.Contains("Language", tags);
    }

    public static void RendersNestedConditionals()
    {
        var row = new CsvRowData
        {
            RowNumber = 4,
            Values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["Email"] = "to@example.com",
                ["Company"] = "Example Inc.",
                ["Department"] = "",
                ["Name"] = "Alice"
            }
        };
        var template = new MailTemplate
        {
            Subject = "Nested",
            Body = "[[if:Company]]Company [[if:Department]][[Department]][[else]][[Name]][[endif]][[else]][[MissingInUnselectedBranch]][[endif]]"
        };

        var mail = new TemplateRenderer().Render(row, template, "Email");

        Assert.True(mail.IsValid, string.Join(Environment.NewLine, mail.ValidationErrors));
        Assert.Equal("Company Alice", mail.Body);
        Assert.False(mail.ValidationErrors.Any(error => error.Contains("MissingInUnselectedBranch", StringComparison.OrdinalIgnoreCase)));
    }
}

internal static class CsvSelectionServiceTests
{
    public static void KeepsSelectedSourceFiles()
    {
        var dataSet = new CsvDataSet
        {
            FilePath = @"C:\Csv",
            IsFolderSource = true,
            SourceFileCount = 2,
            Delimiter = ',',
            EncodingName = "UTF-8",
            Headers = ["Email"],
            Rows =
            [
                CreateRow(1, @"C:\Csv\a.csv", "a@example.com"),
                CreateRow(2, @"C:\Csv\b.csv", "b@example.com")
            ]
        };

        var selected = new HashSet<string>([@"C:\Csv\b.csv"], StringComparer.OrdinalIgnoreCase);
        var result = new CsvSelectionService().ApplySourceFileSelection(dataSet, selected);

        Assert.Equal(1, result.SourceFileCount);
        Assert.Equal(1, result.Rows.Count);
        Assert.Equal(1, result.Rows[0].RowNumber);
        Assert.Equal("b@example.com", result.Rows[0].Values["Email"]);
    }

    private static CsvRowData CreateRow(int rowNumber, string sourceFilePath, string email)
    {
        return new CsvRowData
        {
            RowNumber = rowNumber,
            SourceFilePath = sourceFilePath,
            Values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["Email"] = email
            }
        };
    }
}

internal static class CsvWorkflowControllerTests
{
    public static void ClearsStaleCsvAfterManualLoadFailure()
    {
        using var owner = new Form();
        using var delimiterComboBox = new ComboBox();
        using var emailColumnComboBox = new ComboBox();
        using var watchFolderCheckBox = new CheckBox();
        using var csvFilesCheckList = new CheckedListBox();
        using var detectedDelimiterLabel = new Label();
        using var rowCountLabel = new Label();
        using var columnCountLabel = new Label();
        var settings = new AppSettings { UiMode = UiMode.Advanced };
        var templateColumns = Array.Empty<string>();
        var tagsUpdated = false;
        var profileMatched = false;
        delimiterComboBox.DataSource = Enum.GetValues<CsvDelimiterMode>();
        delimiterComboBox.SelectedItem = CsvDelimiterMode.Auto;
        var validCsvPath = TestFiles.WriteUtf8(
            "workflow_valid.csv",
            "Email,Name\r\nvalid@example.com,Alice\r\n");
        var missingCsvPath = Path.Combine(TestFiles.Root, "workflow_missing.csv");
        var controller = new CsvWorkflowController(
            owner,
            delimiterComboBox,
            emailColumnComboBox,
            watchFolderCheckBox,
            csvFilesCheckList,
            detectedDelimiterLabel,
            rowCountLabel,
            columnCountLabel,
            () => settings,
            columns => templateColumns = columns.ToArray(),
            () => tagsUpdated = true,
            () => profileMatched = true);

        var loaded = controller.TryLoad(validCsvPath);

        Assert.True(loaded);
        Assert.True(controller.CurrentCsv is not null);
        Assert.Equal(1, controller.CurrentCsv!.Rows.Count);
        Assert.True(templateColumns.Contains("Email"));
        Assert.True(tagsUpdated);
        Assert.True(profileMatched);

        var failed = controller.TryLoad(missingCsvPath);

        Assert.False(failed);
        Assert.True(controller.LoadedCsv is null);
        Assert.True(controller.CurrentCsv is null);
        Assert.Equal("", detectedDelimiterLabel.Text);
        Assert.Equal("", rowCountLabel.Text);
        Assert.Equal("", columnCountLabel.Text);
        Assert.True(emailColumnComboBox.DataSource is null);

        loaded = controller.TryLoad(validCsvPath);
        failed = controller.TryLoad(missingCsvPath, clearOnFailure: false);

        Assert.True(loaded);
        Assert.False(failed);
        Assert.True(controller.CurrentCsv is not null);
        Assert.Equal(1, controller.CurrentCsv!.Rows.Count);
    }
}

internal static class SendFinalSummaryBuilderTests
{
    public static void SummarizesSelectedMails()
    {
        var mails = new List<GeneratedMail>
        {
            new()
            {
                RowNumber = 1,
                ToAddress = "first@example.com",
                Subject = "Same",
                Body = "Body",
                IsValid = true
            },
            new()
            {
                RowNumber = 2,
                ToAddress = "first@example.com",
                Subject = "Same",
                Body = "Body",
                IsValid = true,
                AttachmentPaths = [TestFiles.WriteUtf8("summary_attachment.txt", "attachment")]
            },
            new()
            {
                RowNumber = 3,
                ToAddress = "third@example.jp",
                Subject = "Other",
                Body = "Body",
                IsValid = true
            }
        };

        var summary = new SendFinalSummaryBuilder().Build(mails);

        Assert.Equal(3, summary.TotalSendCount);
        Assert.Equal(2, summary.AttachmentlessCount);
        Assert.True(summary.DuplicateCount >= 1);
        Assert.Equal(0, summary.ErrorCount);
        Assert.Equal("example.com", summary.TopDomains[0].Domain);
        Assert.Equal(2, summary.TopDomains[0].Count);
    }
}

internal static class MailPreviewHtmlRendererTests
{
    public static void RemovesActiveHtmlFromPreview()
    {
        var mail = new GeneratedMail
        {
            BodyFormat = MailBodyFormat.Html,
            Body = """
<div onclick="alert(1)" style="color:red">Hello</div>
<a href="java
script:alert(1)">bad link</a>
<img src="data:text/html;base64,PHNjcmlwdD4=" onerror="alert(1)">
<img src="https://example.com/tracker.png">
<img srcset="https://example.com/a.png 1x, https://example.com/b.png 2x">
<a href="java%73cript:alert(1)">encoded link</a>
<p style="background-image:url(https://example.com/pixel.png)">external style</p>
<p style="background-image:url(data:image/svg+xml;base64,AAA)">data style</p>
<svg><a xlink:href="javascript:alert(1)">svg link</a></svg>
<iframe src="https://example.com"></iframe>
<script>alert(1)</script>
<p style="width: expression(alert(1))">dangerous style</p>
"""
        };

        var html = new MailPreviewHtmlRenderer().Render(mail);

        Assert.Contains("Hello", html);
        Assert.Contains("bad link", html);
        Assert.DoesNotContain("<script", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("<iframe", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("<svg", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("onclick", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("onerror", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("srcset", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("javascript:", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("java%73cript", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("data:text/html", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("data:image", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("https://example.com", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("expression(", html, StringComparison.OrdinalIgnoreCase);
    }
}

internal static class TemplateDraftServiceTests
{
    public static void MigratesLegacyDraftFields()
    {
        var settings = new AppSettings
        {
            DraftTemplateName = "Notice",
            DraftTemplateSubject = "Subject",
            DraftTemplateBody = "Body"
        };
        var service = new TemplateDraftService();

        var migrated = service.MigrateLegacyDraftIfNeeded(settings);
        var draft = service.GetDraft(settings, service.GetDraftSlotKey("Notice"));

        Assert.True(migrated);
        Assert.Equal("NOTICE", settings.LastDraftSlotKey);
        Assert.True(draft is not null);
        Assert.Equal("Subject", draft!.Subject);

        service.ClearDraft(settings, service.GetDraftSlotKey("Notice"));

        Assert.Equal("", settings.LastDraftSlotKey);
        Assert.Equal("", settings.DraftTemplateName);
    }
}

internal static class SettingsStoreTests
{
    public static void ReturnsDefaultsForCorruptJson()
    {
        var appDataDirectory = TestFiles.CreateDirectory("corrupt_settings");
        File.WriteAllText(Path.Combine(appDataDirectory, "settings.json"), "{ not valid json", Encoding.UTF8);

        var settings = new SettingsStore(appDataDirectory).Load();

        Assert.Equal("en", settings.Language);
        Assert.Equal(UiMode.Advanced, settings.UiMode);
    }
}

internal static class SmtpSettingsPersistenceTests
{
    public static void PersistsUseAuthenticationFalse()
    {
        var appDataDirectory = TestFiles.CreateDirectory("smtp_auth_settings");
        var store = new SettingsStore(appDataDirectory);
        var settings = new AppSettings
        {
            Smtp = CreateSmtpSettings(useAuthentication: false),
            SmtpProfiles =
            [
                new SmtpProfile
                {
                    Name = "No Auth",
                    Settings = CreateSmtpSettings(useAuthentication: false)
                }
            ],
            SelectedSmtpProfileName = "No Auth"
        };

        store.Save(settings);
        var loaded = store.Load();

        Assert.False(loaded.Smtp.UseAuthentication);
        Assert.Equal(1, loaded.SmtpProfiles.Count);
        Assert.False(loaded.SmtpProfiles[0].Settings.UseAuthentication);
    }

    public static void ClonesUseAuthenticationFalse()
    {
        var settings = CreateSmtpSettings(useAuthentication: false);
        var clonedSettings = SmtpProfileSettingsService.Clone(settings);
        var editor = new SmtpProfileEditorService(
        [
            new SmtpProfile
            {
                Name = "No Auth",
                Settings = settings
            }
        ]);
        var clonedProfiles = editor.CloneProfiles();

        Assert.False(clonedSettings.UseAuthentication);
        Assert.Equal(1, clonedProfiles.Count);
        Assert.False(clonedProfiles[0].Settings.UseAuthentication);
    }

    public static void ImportPreservesCurrentSmtpAuthenticationSettings()
    {
        var transferPath = Path.Combine(TestFiles.CreateDirectory("smtp_auth_transfer"), "settings-transfer.json");
        var service = new SettingsTransferService();
        var exportedSettings = new AppSettings
        {
            Smtp = CreateSmtpSettings(useAuthentication: true),
            SmtpProfiles =
            [
                new SmtpProfile
                {
                    Name = "Exported",
                    Settings = CreateSmtpSettings(useAuthentication: true)
                }
            ],
            SelectedSmtpProfileName = "Exported"
        };
        var currentSmtp = CreateSmtpSettings(useAuthentication: false);
        var currentProfiles = new[]
        {
            new SmtpProfile
            {
                Name = "Current No Auth",
                Settings = CreateSmtpSettings(useAuthentication: false)
            }
        };

        service.Export(transferPath, exportedSettings, []);
        var result = service.Import(transferPath, currentSmtp, currentProfiles, "Current No Auth");

        Assert.False(result.Settings.Smtp.UseAuthentication);
        Assert.Equal("Current No Auth", result.Settings.SelectedSmtpProfileName);
        Assert.Equal(1, result.Settings.SmtpProfiles.Count);
        Assert.False(result.Settings.SmtpProfiles[0].Settings.UseAuthentication);
    }

    private static SmtpSettings CreateSmtpSettings(bool useAuthentication)
    {
        return new SmtpSettings
        {
            Host = "smtp.example.com",
            Port = 25,
            EncryptionMode = SmtpEncryptionMode.None,
            UseAuthentication = useAuthentication,
            UserName = useAuthentication ? "user" : string.Empty,
            PasswordEncrypted = useAuthentication ? "encrypted" : string.Empty,
            FromAddress = "from@example.com",
            FromName = "Sender",
            TestToAddress = "test@example.com"
        };
    }
}

internal static class TemplateStoreTests
{
    public static void SkipsCorruptTemplateJson()
    {
        var templatesDirectory = TestFiles.CreateDirectory("corrupt_templates");
        var backupsDirectory = TestFiles.CreateDirectory("corrupt_template_backups");
        File.WriteAllText(Path.Combine(templatesDirectory, "bad.json"), "{ not valid json", Encoding.UTF8);
        File.WriteAllText(
            Path.Combine(templatesDirectory, "good.json"),
            System.Text.Json.JsonSerializer.Serialize(new MailTemplate
            {
                Name = "Good",
                Subject = "Subject",
                Body = "Body"
            }),
            Encoding.UTF8);

        var templates = new TemplateStore(templatesDirectory, backupsDirectory).LoadAll();

        Assert.Equal(1, templates.Count);
        Assert.Equal("Good", templates[0].Name);
    }

    public static void KeepsCollidingSanitizedNamesSeparate()
    {
        var templatesDirectory = TestFiles.CreateDirectory("colliding_templates");
        var backupsDirectory = TestFiles.CreateDirectory("colliding_template_backups");
        var store = new TemplateStore(templatesDirectory, backupsDirectory);

        store.Save(new MailTemplate { Name = "A/B", Subject = "First", Body = "Body" });
        store.Save(new MailTemplate { Name = "A:B", Subject = "Second", Body = "Body" });

        var files = Directory.GetFiles(templatesDirectory, "*.json");
        var first = store.Load("A/B");
        var second = store.Load("A:B");

        Assert.Equal(2, files.Length);
        Assert.True(first is not null);
        Assert.True(second is not null);
        Assert.Equal("First", first!.Subject);
        Assert.Equal("Second", second!.Subject);
    }

    public static void RenamesAfterSavingNewTemplateFile()
    {
        var templatesDirectory = TestFiles.CreateDirectory("rename_templates");
        var backupsDirectory = TestFiles.CreateDirectory("rename_template_backups");
        var store = new TemplateStore(templatesDirectory, backupsDirectory);

        store.Save(new MailTemplate { Name = "Old Name", Subject = "Old", Body = "Body" });
        store.Save(new MailTemplate { Name = "New Name", Subject = "New", Body = "Body" }, "Old Name");

        var oldTemplate = store.Load("Old Name");
        var newTemplate = store.Load("New Name");
        var files = Directory.GetFiles(templatesDirectory, "*.json");

        Assert.True(oldTemplate is null);
        Assert.True(newTemplate is not null);
        Assert.Equal("New", newTemplate!.Subject);
        Assert.Equal(1, files.Length);
    }

    public static void LoadsLegacySanitizedFileNames()
    {
        var templatesDirectory = TestFiles.CreateDirectory("legacy_templates");
        var backupsDirectory = TestFiles.CreateDirectory("legacy_template_backups");
        File.WriteAllText(
            Path.Combine(templatesDirectory, "Legacy_Name.json"),
            System.Text.Json.JsonSerializer.Serialize(new MailTemplate
            {
                Name = "Legacy:Name",
                Subject = "Legacy",
                Body = "Body"
            }),
            Encoding.UTF8);

        var template = new TemplateStore(templatesDirectory, backupsDirectory).Load("Legacy:Name");

        Assert.True(template is not null);
        Assert.Equal("Legacy", template!.Subject);
    }
}

internal static class LocalizationServiceTests
{
    public static void SwitchesEnglishAndJapanese()
    {
        LocalizationService.SetLanguage("ja");
        Assert.Equal("ja", LocalizationService.LanguageCode);
        Assert.Equal("設定", LocalizationService.T("Settings"));
        Assert.Equal("送信開始", LocalizationService.T("Start Send"));

        LocalizationService.SetLanguage("en");
        Assert.Equal("en", LocalizationService.LanguageCode);
        Assert.Equal("Settings", LocalizationService.T("Settings"));
        Assert.Equal("Start Send", LocalizationService.T("Start Send"));
    }

    public static void LocalizesSendErrorModes()
    {
        LocalizationService.SetLanguage("en");
        Assert.Equal("Stop", LocalizationService.SendErrorModeText(SendErrorMode.Stop));
        Assert.Equal("Skip and Continue", LocalizationService.SendErrorModeText(SendErrorMode.SkipAndContinue));
        Assert.Equal("Ask", LocalizationService.SendErrorModeText(SendErrorMode.Ask));

        LocalizationService.SetLanguage("ja");
        Assert.Equal("停止", LocalizationService.SendErrorModeText(SendErrorMode.Stop));
        Assert.Equal("スキップして続行", LocalizationService.SendErrorModeText(SendErrorMode.SkipAndContinue));
        Assert.Equal("確認する", LocalizationService.SendErrorModeText(SendErrorMode.Ask));
    }
}

internal static class SendDurationEstimatorTests
{
    public static void EstimatesConfiguredWaits()
    {
        var mails = new[]
        {
            CreateMail("a@example.com"),
            CreateMail("b@example.com"),
            CreateMail("c@example.org")
        };

        Assert.Equal(10, SendDurationEstimator.EstimateWaitSeconds(mails, 5, new SendRateOptions()));

        var perMinuteLimited = new SendRateOptions { MaxPerMinute = 2 };
        Assert.Equal(60, SendDurationEstimator.EstimateWaitSeconds(mails, 0, perMinuteLimited));

        var sameDomainMails = new[]
        {
            CreateMail("a@example.com"),
            CreateMail("b@example.com"),
            CreateMail("c@example.org")
        };
        var sameDomainLimited = new SendRateOptions { SameDomainWaitSeconds = 30 };
        Assert.Equal(30, SendDurationEstimator.EstimateWaitSeconds(sameDomainMails, 0, sameDomainLimited));
        Assert.Equal(39, SendDurationEstimator.EstimateTotalSeconds(sameDomainMails, 0, sameDomainLimited));
        Assert.Equal(93, SendDurationEstimator.EstimateTotalSeconds(
            [
                CreateMail("1@a.example"),
                CreateMail("1@b.example"),
                CreateMail("2@b.example"),
                CreateMail("3@b.example"),
                CreateMail("2@a.example"),
                CreateMail("3@a.example"),
                CreateMail("4@b.example")
            ],
            4,
            new SendRateOptions { MaxPerMinute = 15, SameDomainWaitSeconds = 20 }));
        Assert.Equal("01:05", SendDurationEstimator.FormatDuration(65));
    }

    private static GeneratedMail CreateMail(string toAddress)
    {
        return new GeneratedMail
        {
            ToAddress = toAddress,
            Subject = "Subject",
            Body = "Body",
            IsValid = true
        };
    }
}

internal static class PreflightCheckServiceTests
{
    public static void ReportsExpectedIssues()
    {
        var mails = new List<GeneratedMail>
        {
            CreateMail(1, "bad-address", "", "", []),
            CreateMail(2, "dup@example.com", "Subject", "Body", []),
            CreateMail(3, "dup@example.com", "Subject", "Body", []),
            CreateMail(4, "a@example.org", "A", "Body", []),
            CreateMail(5, "b@example.org", "B", "Body", []),
            CreateMail(6, "c@example.org", "C", "Body", []),
            CreateMail(7, "d@example.org", "D", "Body", []),
            CreateMail(8, "e@example.org", "E", "Body", []),
            CreateMail(9, "cross@example.com", "First", "Body A", [], @"C:\Csv\a.csv"),
            CreateMail(10, "cross@example.com", "Second", "Body B", [], @"C:\Csv\b.csv")
        };
        mails[1].ValidationErrors.Add("Unknown CSV tags: Missing");

        var result = new PreflightCheckService().Analyze(mails);
        var categories = result.Issues.Select(issue => issue.Category).ToArray();
        var invalidEmailIssue = result.Issues.First(issue => issue.Category == "Invalid Email");
        var emptySubjectIssue = result.Issues.First(issue => issue.Category == "Empty Subject");
        var duplicateAcrossCsvIssue = result.Issues.First(issue => issue.Category == "Duplicate Email Across CSV");

        Assert.Equal(10, result.TotalMailCount);
        Assert.Contains("Invalid Email", categories);
        Assert.Contains("Empty Subject", categories);
        Assert.Contains("Empty Body", categories);
        Assert.Contains("Unknown Tags", categories);
        Assert.Contains("Duplicate Mail", categories);
        Assert.Contains("Duplicate Email Across CSV", categories);
        Assert.Contains("Same Domain Concentration", categories);
        Assert.Equal("Email Column", invalidEmailIssue.CauseColumn);
        Assert.True(invalidEmailIssue.FixSuggestion.Contains("user@example.com", StringComparison.OrdinalIgnoreCase));
        Assert.Equal("Subject", emptySubjectIssue.CauseColumn);
        Assert.Equal("Email Column", duplicateAcrossCsvIssue.CauseColumn);
    }

    public static void ReportsSafetyHeuristicIssues()
    {
        var mails = new List<GeneratedMail>
        {
            CreateMail(1, "first@example.com", "Same", "Hello [[Name]]", []),
            CreateMail(2, "second@example.com", "Same", "Hello [[Name]]", [])
        };
        mails[0].BccAddresses = Enumerable.Range(1, 10)
            .Select(index => $"hidden{index}@example.com")
            .ToList();

        var result = new PreflightCheckService().Analyze(mails);
        var categories = result.Issues.Select(issue => issue.Category).ToArray();

        Assert.Contains("Unresolved Tags", categories);
        Assert.Contains("Large BCC", categories);
        Assert.Contains("Same Content For All", categories);
    }

    private static GeneratedMail CreateMail(
        int rowNumber,
        string toAddress,
        string subject,
        string body,
        List<string> attachments,
        string sourceFilePath = "")
    {
        return new GeneratedMail
        {
            RowNumber = rowNumber,
            SourceFilePath = sourceFilePath,
            ToAddress = toAddress,
            Subject = subject,
            Body = body,
            AttachmentPaths = attachments,
            IsValid = true
        };
    }
}

internal static class SendQueueServiceTests
{
    public static void StopReleasesPausedCountdown()
    {
        var service = new SendQueueService(new SuccessfulTestSmtpMailSender(), new TestSendLogWriter());
        var completed = new TaskCompletionSource<SendCompletedEventArgs>(TaskCreationOptions.RunContinuationsAsynchronously);
        var pauseRequested = false;
        var mails = new[]
        {
            CreateValidMail(1),
            CreateValidMail(2)
        };

        service.ProgressChanged += (_, args) =>
        {
            if (args.CountdownSeconds <= 0 || pauseRequested)
            {
                return;
            }

            pauseRequested = true;
            service.Pause();
            _ = Task.Run(async () =>
            {
                await Task.Delay(100);
                service.Stop();
            });
        };
        service.Completed += (_, args) => completed.TrySetResult(args);

        var runTask = service.StartAsync(
            mails,
            new SmtpSettings(),
            new SendCampaignInfo(),
            intervalSeconds: 30,
            new SendRateOptions(),
            SendErrorMode.SkipAndContinue,
            CancellationToken.None);
        var finishedTask = Task.WhenAny(runTask, Task.Delay(TimeSpan.FromSeconds(3))).GetAwaiter().GetResult();

        Assert.Equal(runTask, finishedTask);
        runTask.GetAwaiter().GetResult();
        var completedArgs = completed.Task.GetAwaiter().GetResult();
        Assert.True(pauseRequested);
        Assert.True(completedArgs.WasStopped);
        Assert.Equal(1, completedArgs.SuccessCount);
        Assert.Equal(0, completedArgs.FailedCount);
    }

    public static void StopCancelsActiveSendAndCompletes()
    {
        var smtpSender = new CancellableTestSmtpMailSender();
        var service = new SendQueueService(smtpSender, new TestSendLogWriter());
        using var cts = new CancellationTokenSource();
        var completed = new TaskCompletionSource<SendCompletedEventArgs>(TaskCreationOptions.RunContinuationsAsynchronously);
        var stopRequested = false;
        var mails = new[]
        {
            new GeneratedMail
            {
                RowNumber = 1,
                ToAddress = "to@example.com",
                Subject = "Subject",
                Body = "Body",
                IsValid = true
            }
        };

        service.ProgressChanged += (_, args) =>
        {
            if (args.Status != MailSendStatus.Sending || stopRequested)
            {
                return;
            }

            stopRequested = true;
            service.Stop();
            cts.Cancel();
        };
        service.Completed += (_, args) => completed.TrySetResult(args);

        var runTask = service.StartAsync(
            mails,
            new SmtpSettings(),
            new SendCampaignInfo(),
            intervalSeconds: 0,
            new SendRateOptions(),
            SendErrorMode.SkipAndContinue,
            cts.Token);
        var finishedTask = Task.WhenAny(runTask, Task.Delay(TimeSpan.FromSeconds(3))).GetAwaiter().GetResult();

        Assert.Equal(runTask, finishedTask);
        runTask.GetAwaiter().GetResult();
        var completedArgs = completed.Task.GetAwaiter().GetResult();
        Assert.True(stopRequested);
        Assert.True(completedArgs.WasStopped);
        Assert.Equal(0, completedArgs.SuccessCount);
        Assert.Equal(1, completedArgs.FailedCount);
    }

    public static void DoesNotRateLimitInvalidRows()
    {
        var service = new SendQueueService(new SuccessfulTestSmtpMailSender(), new TestSendLogWriter());
        var completed = new TaskCompletionSource<SendCompletedEventArgs>(TaskCreationOptions.RunContinuationsAsynchronously);
        var sawCountdown = false;
        var mails = new[]
        {
            CreateInvalidMail(1),
            CreateInvalidMail(2)
        };

        service.ProgressChanged += (_, args) =>
        {
            if (args.CountdownSeconds > 0)
            {
                sawCountdown = true;
            }
        };
        service.Completed += (_, args) => completed.TrySetResult(args);

        var runTask = service.StartAsync(
            mails,
            new SmtpSettings(),
            new SendCampaignInfo(),
            intervalSeconds: 30,
            new SendRateOptions(),
            SendErrorMode.SkipAndContinue,
            CancellationToken.None);
        var finishedTask = Task.WhenAny(runTask, Task.Delay(TimeSpan.FromSeconds(3))).GetAwaiter().GetResult();

        Assert.Equal(runTask, finishedTask);
        runTask.GetAwaiter().GetResult();
        var completedArgs = completed.Task.GetAwaiter().GetResult();
        Assert.False(sawCountdown);
        Assert.Equal(0, completedArgs.SuccessCount);
        Assert.Equal(2, completedArgs.FailedCount);
    }

    private static GeneratedMail CreateInvalidMail(int rowNumber)
    {
        return new GeneratedMail
        {
            RowNumber = rowNumber,
            ToAddress = "invalid",
            Subject = "Subject",
            Body = "Body",
            IsValid = false,
            ErrorMessage = "Invalid test mail."
        };
    }

    private static GeneratedMail CreateValidMail(int rowNumber)
    {
        return new GeneratedMail
        {
            RowNumber = rowNumber,
            ToAddress = $"user{rowNumber}@example.com",
            Subject = "Subject",
            Body = "Body",
            IsValid = true
        };
    }

    private sealed class TestSendLogWriter : SendLogWriter
    {
        public override string CreateLogFilePath()
        {
            return Path.Combine(TestFiles.CreateDirectory("send_queue_logs"), "send_log.jsonl");
        }

        public override void WriteHeader(string filePath)
        {
            File.WriteAllText(filePath, string.Empty, Encoding.UTF8);
        }

        public override void Append(string filePath, SendLogEntry entry, GeneratedMail mail)
        {
            File.AppendAllText(filePath, $"{entry.RowNumber},{entry.Status}{Environment.NewLine}", Encoding.UTF8);
        }
    }

    private sealed class CancellableTestSmtpMailSender : SmtpMailSender
    {
        public override async Task SendAsync(SmtpSettings settings, GeneratedMail mail, CancellationToken cancellationToken)
        {
            await Task.Delay(TimeSpan.FromSeconds(10), cancellationToken);
        }
    }

    private sealed class SuccessfulTestSmtpMailSender : SmtpMailSender
    {
        public override Task SendAsync(SmtpSettings settings, GeneratedMail mail, CancellationToken cancellationToken)
        {
            return Task.CompletedTask;
        }
    }
}

internal static class SendHistoryStoreTests
{
    public static void RedactsPrivateFieldsByDefault()
    {
        var logsDirectory = TestFiles.CreateDirectory("send_log_redaction");
        var logPath = Path.Combine(logsDirectory, "send_log_20260101_120000000_test.jsonl");
        var writer = new SendLogWriter();
        var mail = new GeneratedMail
        {
            RowNumber = 1,
            ToAddress = "to@example.com",
            BccAddresses = ["hidden@example.com"],
            Subject = "Subject",
            Body = "Secret body",
            AttachmentPaths = [Path.Combine(logsDirectory, "secret.pdf")],
            BodyFormat = MailBodyFormat.Text
        };

        writer.WriteHeader(logPath);
        writer.Append(logPath, new SendLogEntry
        {
            Timestamp = new DateTime(2026, 1, 1, 12, 0, 0),
            RowNumber = mail.RowNumber,
            ToAddress = mail.ToAddress,
            Subject = mail.Subject,
            Status = MailSendStatus.Success
        }, mail);

        var item = new SendHistoryStore(logsDirectory).LoadAll().Single();

        Assert.Equal("", item.Body);
        Assert.True(item.BodyRedacted);
        Assert.SequenceEqual([], item.BccAddresses);
        Assert.SequenceEqual(["secret.pdf"], item.AttachmentPaths);
        Assert.True(item.AttachmentPathsRedacted);
        Assert.False(item.CanResend);
    }

    public static void DeletesLogsOlderThanRetentionCutoff()
    {
        var logsDirectory = TestFiles.CreateDirectory("send_history_retention");
        var oldLogPath = Path.Combine(logsDirectory, "send_log_20260101_120000000_old.jsonl");
        var newLogPath = Path.Combine(logsDirectory, "send_log_20260201_120000000_new.jsonl");
        var otherPath = Path.Combine(logsDirectory, "notes.txt");
        File.WriteAllText(oldLogPath, "", Encoding.UTF8);
        File.WriteAllText(newLogPath, "", Encoding.UTF8);
        File.WriteAllText(otherPath, "keep", Encoding.UTF8);
        File.SetLastWriteTime(oldLogPath, new DateTime(2026, 1, 1));
        File.SetLastWriteTime(newLogPath, new DateTime(2026, 2, 1));

        var deletedCount = new SendHistoryStore(logsDirectory).DeleteOlderThan(new DateTime(2026, 1, 15));

        Assert.Equal(1, deletedCount);
        Assert.False(File.Exists(oldLogPath));
        Assert.True(File.Exists(newLogPath));
        Assert.True(File.Exists(otherPath));
    }

    public static void DeletesSelectedJsonlItems()
    {
        var logsDirectory = TestFiles.CreateDirectory("send_history_selected_delete");
        var logPath = Path.Combine(logsDirectory, "send_log_20260101_120000000_test.jsonl");
        File.WriteAllLines(
            logPath,
            [
                CreateJsonRecord(new DateTime(2026, 1, 1, 12, 0, 0), 1, "first@example.com", "First"),
                CreateJsonRecord(new DateTime(2026, 1, 1, 12, 1, 0), 2, "second@example.com", "Second")
            ],
            new UTF8Encoding(false));

        var store = new SendHistoryStore(logsDirectory);
        var items = store.LoadAll();
        var deletedCount = store.DeleteItems([items.First(item => item.RowNumber == 1)]);
        var remaining = store.LoadAll();

        Assert.Equal(1, deletedCount);
        Assert.Equal(1, remaining.Count);
        Assert.Equal(2, remaining[0].RowNumber);
        Assert.Equal("second@example.com", remaining[0].ToAddress);
    }

    public static void DeletesAllLogFiles()
    {
        var logsDirectory = TestFiles.CreateDirectory("send_history_all_delete");
        var jsonLogPath = Path.Combine(logsDirectory, "send_log_20260101_120000000_test.jsonl");
        var csvLogPath = Path.Combine(logsDirectory, "send_log_20260101_120000000_test.csv");
        var otherPath = Path.Combine(logsDirectory, "notes.txt");
        File.WriteAllText(jsonLogPath, "", Encoding.UTF8);
        File.WriteAllText(csvLogPath, "", Encoding.UTF8);
        File.WriteAllText(otherPath, "keep", Encoding.UTF8);

        var deletedCount = new SendHistoryStore(logsDirectory).DeleteAll();

        Assert.Equal(2, deletedCount);
        Assert.False(File.Exists(jsonLogPath));
        Assert.False(File.Exists(csvLogPath));
        Assert.True(File.Exists(otherPath));
    }

    private static string CreateJsonRecord(DateTime timestamp, int rowNumber, string toAddress, string subject)
    {
        return $$"""{"Timestamp":"{{timestamp:O}}","RowNumber":{{rowNumber}},"ToAddress":"{{toAddress}}","CcAddresses":[],"BccAddresses":[],"Subject":"{{subject}}","CampaignInfo":{},"BodyFormat":"Text","Body":"Body","AttachmentPaths":[],"Status":"Success","ErrorMessage":""}""";
    }
}

internal static class SecurityAndBugFixTests
{
    public static void HtmlEncodesCsvValuesInHtmlMode()
    {
        var row = new CsvRowData
        {
            RowNumber = 1,
            Values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["Email"] = "to@example.com",
                ["Company"] = "A & B <Corp>",
                ["Note"] = "<b>injected</b>"
            }
        };
        var htmlTemplate = new MailTemplate
        {
            Subject = "Notice for [[Company]]",
            Body = "<p>[[Company]] / [[Note]]</p>",
            BodyFormat = MailBodyFormat.Html
        };
        var textTemplate = new MailTemplate
        {
            Subject = "Notice for [[Company]]",
            Body = "[[Company]] / [[Note]]",
            BodyFormat = MailBodyFormat.Text
        };

        var htmlMail = new TemplateRenderer().Render(row, htmlTemplate, "Email");
        var textMail = new TemplateRenderer().Render(row, textTemplate, "Email");

        Assert.Equal("Notice for A & B <Corp>", htmlMail.Subject);
        Assert.Equal("<p>A &amp; B &lt;Corp&gt; / &lt;b&gt;injected&lt;/b&gt;</p>", htmlMail.Body);
        Assert.Equal("A & B <Corp> / <b>injected</b>", textMail.Body);
    }

    public static void SanitizesBypassPatternsInHtmlPreview()
    {
        var mail = new GeneratedMail
        {
            BodyFormat = MailBodyFormat.Html,
            Body = """
<style>@import url("https://example.com/ext.css"); body { background: url("https://example.com/bg.png"); }</style>
<div id="box"onclick="run()" style="color: green; background-image: url(\\server.example\share\leak.png)">Safe Text</div>
<img/onload="run()"/src="\\server.example\share\pic.png" alt="Logo">
<scr<script>bad()</script>ipt>worse()</script>
<body background="https://example.com/bg.jpg">
<form action="https://example.com/post"><a href="mailto:help@example.com">Contact</a><a href="\\server.example\share\doc">UNC</a></form>
</body>
"""
        };

        var rendered = new MailPreviewHtmlRenderer().Render(mail);

        Assert.Contains("Safe Text", rendered);
        Assert.Contains("Contact", rendered);
        Assert.Contains("mailto:help@example.com", rendered);
        Assert.Contains("color: green", rendered);
        Assert.DoesNotContain("<style", rendered, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("<script", rendered, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("<form", rendered, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("onclick", rendered, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("onload", rendered, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("action=", rendered, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("background=", rendered, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("example.com/ext.css", rendered, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("server.example", rendered, StringComparison.OrdinalIgnoreCase);
    }

    public static void BlocksUnsafeCsvAttachmentPaths()
    {
        var baseDir = TestFiles.CreateDirectory("unsafe_attach_root");
        var csvDir = Path.Combine(baseDir, "csv");
        Directory.CreateDirectory(csvDir);
        var outsideFile = Path.Combine(baseDir, "secret.txt");
        var insideFile = Path.Combine(csvDir, "allowed.txt");
        var commonFile = Path.Combine(baseDir, "common.txt");
        File.WriteAllText(outsideFile, "secret", Encoding.UTF8);
        File.WriteAllText(insideFile, "allowed", Encoding.UTF8);
        File.WriteAllText(commonFile, "common", Encoding.UTF8);

        var csvPath = Path.Combine(csvDir, "list.csv");
        var traversalRow = new CsvRowData
        {
            RowNumber = 1,
            SourceFilePath = csvPath,
            Values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["Email"] = "to@example.com",
                ["Attachment"] = "..\\secret.txt"
            }
        };
        var externalAbsRow = new CsvRowData
        {
            RowNumber = 2,
            SourceFilePath = csvPath,
            Values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["Email"] = "to@example.com",
                ["Attachment"] = outsideFile
            }
        };
        var uncRow = new CsvRowData
        {
            RowNumber = 3,
            SourceFilePath = csvPath,
            Values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["Email"] = "to@example.com",
                ["Attachment"] = @"\\server.example\share\file.txt"
            }
        };
        var safeRow = new CsvRowData
        {
            RowNumber = 4,
            SourceFilePath = csvPath,
            Values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["Email"] = "to@example.com",
                ["Attachment"] = "allowed.txt"
            }
        };

        var template = new MailTemplate
        {
            Subject = "Subj",
            Body = "Body",
            AttachmentColumnName = "Attachment",
            CommonAttachmentPaths = [commonFile]
        };

        var renderer = new TemplateRenderer();
        var m1 = renderer.Render(traversalRow, template, "Email");
        var m2 = renderer.Render(externalAbsRow, template, "Email");
        var m3 = renderer.Render(uncRow, template, "Email");
        var m4 = renderer.Render(safeRow, template, "Email");

        Assert.False(m1.IsValid);
        Assert.True(m1.ValidationErrors.Any(e => e.StartsWith("Blocked unsafe attachment path(s):", StringComparison.Ordinal)));
        Assert.False(m2.IsValid);
        Assert.False(m3.IsValid);
        Assert.True(m4.IsValid, string.Join(" | ", m4.ValidationErrors));
        Assert.Equal(2, m4.AttachmentPaths.Count);
    }

    public static void SettingsTransferSanitizesAndValidatesOnImport()
    {
        var dir = TestFiles.CreateDirectory("transfer_security");
        var bundlePath = Path.Combine(dir, "bundle.json");
        var localAttach = Path.Combine(dir, "doc.pdf");
        var service = new SettingsTransferService();
        var settings = new AppSettings
        {
            LastCsvPath = @"\\remote.example\share\contacts.csv",
            CsvLoadProfiles =
            [
                new CsvLoadProfile
                {
                    Name = "UNC Profile",
                    CsvPath = @"\\remote.example\share\folder",
                    WatchFolder = true
                }
            ]
        };
        var templates = new List<MailTemplate>
        {
            new()
            {
                Name = "Welcome",
                Subject = "Hi",
                Body = "Body",
                CommonAttachmentPaths = [@"\\remote.example\share\bad.pdf", localAttach]
            }
        };

        service.Export(bundlePath, settings, templates);
        var importedKeep = service.Import(bundlePath, new SmtpSettings(), [], string.Empty, clearCommonAttachments: false);
        var importedClear = service.Import(bundlePath, new SmtpSettings(), [], string.Empty, clearCommonAttachments: true);

        Assert.Equal(string.Empty, importedKeep.Settings.LastCsvPath);
        Assert.Equal(string.Empty, importedKeep.Settings.CsvLoadProfiles[0].CsvPath);
        Assert.False(importedKeep.Settings.CsvLoadProfiles[0].WatchFolder);
        Assert.SequenceEqual([localAttach], importedKeep.Templates[0].CommonAttachmentPaths);
        Assert.Equal(0, importedClear.Templates[0].CommonAttachmentPaths.Count);

        var dupPath = Path.Combine(dir, "dup.json");
        File.WriteAllText(dupPath, """{"Version":1,"Templates":[{"Name":"Dup","Subject":"A","Body":"B"},{"Name":"dup","Subject":"C","Body":"D"}]}""", Encoding.UTF8);
        Assert.Throws<InvalidOperationException>(() => service.Import(dupPath, new SmtpSettings(), [], string.Empty));
    }

    public static void NeutralizesFormulaPrefixesOnCsvExport()
    {
        Assert.Equal("\"'=SUM(1,2)\"", CsvMailSender.Utils.CsvExportUtil.EscapeCell("=SUM(1,2)"));
        Assert.Equal("\"'+cmd\"", CsvMailSender.Utils.CsvExportUtil.EscapeCell("+cmd"));
        Assert.Equal("\"'-1+2\"", CsvMailSender.Utils.CsvExportUtil.EscapeCell("-1+2"));
        Assert.Equal("\"'@user\"", CsvMailSender.Utils.CsvExportUtil.EscapeCell("@user"));
        Assert.Equal("\"Normal \"\"text\"\"\"", CsvMailSender.Utils.CsvExportUtil.EscapeCell("Normal \"text\""));
    }

    public static void ClearsPasswordWhenAuthenticationDisabled()
    {
        using var txtHost = new CsvMailSender.Controls.FixedHeightComboBox();
        using var hostBox = new TextBox { Text = "smtp.example.com" };
        using var portNum = new CsvMailSender.Controls.FixedHeightNumericUpDown { Minimum = 1, Maximum = 65535, Value = 25 };
        using var encCombo = new CsvMailSender.Controls.FixedHeightComboBox();
        using var chkCert = new CheckBox();
        using var chkAuth = new CheckBox { Checked = false };
        using var txtUser = new TextBox { Text = "user" };
        using var txtPass = new TextBox { Text = "secret-password" };
        using var txtFrom = new TextBox { Text = "from@example.com" };
        using var txtFromName = new TextBox { Text = "Sender" };
        using var txtTestTo = new TextBox();
        using var lblNotice = new Label();

        var adapter = new SmtpSettingsEditorAdapter(
            hostBox, portNum, encCombo, chkCert, chkAuth, txtUser, txtPass, txtFrom, txtFromName, txtTestTo, lblNotice);

        var built = adapter.BuildSettings();
        Assert.False(built.UseAuthentication);
        Assert.Equal(string.Empty, built.PasswordEncrypted);
    }

    public static void CompletesSafelyOnLoggerFailure()
    {
        using var service = new SendQueueService(new ThrowingLogWriterSmtpStub(), new ThrowingSendLogWriter());
        var completedTcs = new TaskCompletionSource<SendCompletedEventArgs>(TaskCreationOptions.RunContinuationsAsynchronously);
        service.Completed += (_, args) => completedTcs.TrySetResult(args);

        var task = service.StartAsync(
            [new GeneratedMail { RowNumber = 1, ToAddress = "a@example.com", Subject = "S", Body = "B", IsValid = true }],
            new SmtpSettings(),
            new SendCampaignInfo(),
            intervalSeconds: 0,
            new SendRateOptions(),
            SendErrorMode.Stop,
            CancellationToken.None);

        task.GetAwaiter().GetResult();
        var result = completedTcs.Task.GetAwaiter().GetResult();
        Assert.True(result.WasStopped);
        Assert.Contains("Disk full", result.FatalErrorMessage);
    }

    public static void DuplicateDoesNotOverwriteSourceDraft()
    {
        var dir = TestFiles.CreateDirectory("dup_draft_test");
        var store = new TemplateStore(Path.Combine(dir, "t"), Path.Combine(dir, "b"));
        var settingsStore = new SettingsStore(dir);
        var draftService = new TemplateDraftService();
        var settings = new AppSettings();
        var original = new MailTemplate
        {
            Name = "Original",
            Subject = "Orig Subject",
            Body = "Orig Body",
            BodyFormat = MailBodyFormat.Html,
            RequiredTags = ["Name"]
        };
        store.Save(original);

        using var owner = new Form();
        var bindingContext = new BindingContext();
        using var cmbTemplate = new CsvMailSender.Controls.FixedHeightComboBox { BindingContext = bindingContext };
        using var txtName = new TextBox();
        using var txtSubj = new TextBox();
        using var txtCc = new TextBox();
        using var txtBcc = new TextBox();
        using var txtReq = new TextBox();
        using var txtBody = new TextBox();
        using var cmbFmt = new CsvMailSender.Controls.FixedHeightComboBox { BindingContext = bindingContext };
        cmbFmt.DataSource = Enum.GetValues<MailBodyFormat>();
        using var cmbCc = new CsvMailSender.Controls.FixedHeightComboBox { BindingContext = bindingContext };
        using var cmbBcc = new CsvMailSender.Controls.FixedHeightComboBox { BindingContext = bindingContext };
        using var cmbAtt = new CsvMailSender.Controls.FixedHeightComboBox { BindingContext = bindingContext };
        using var lstCommon = new ListBox();

        var editor = new TemplateEditorAdapter(txtName, txtSubj, txtCc, txtBcc, txtReq, txtBody, cmbFmt, cmbCc, cmbBcc, cmbAtt, lstCommon);
        var isDirty = false;
        TemplateWorkflowController? workflow = null;
        workflow = new TemplateWorkflowController(
            owner,
            store,
            draftService,
            settingsStore,
            () => settings,
            cmbTemplate,
            editor,
            () => [],
            editor.BuildTemplate,
            () => txtName.Text,
            key => draftService.ClearDraft(settings, key),
            () => settingsStore.Save(settings),
            () => { if (!workflow!.IsLoadingTemplate) isDirty = true; },
            () => isDirty = false);

        cmbTemplate.SelectedIndexChanged += (_, _) =>
        {
            if (isDirty && !workflow.IsLoadingTemplate)
            {
                draftService.SaveDraft(settings, workflow.ActiveDraftSlotKey, editor.BuildDraft(), txtName.Text, txtSubj.Text, txtBody.Text);
                isDirty = false;
            }

            workflow.LoadSelectedTemplateIntoEditor();
        };

        workflow.RefreshTemplates();
        workflow.LoadSelectedTemplateIntoEditor();
        Assert.Equal("ORIGINAL", workflow.ActiveDraftSlotKey);

        var dup = new MailTemplate
        {
            Name = "Original - Copy",
            Subject = "Orig Subject",
            Body = "Orig Body",
            BodyFormat = MailBodyFormat.Html,
            RequiredTags = ["Name"]
        };
        workflow.LoadDuplicatedTemplateIntoEditor(dup);

        Assert.Equal(TemplateDraftService.NewTemplateDraftSlotKey, workflow.ActiveDraftSlotKey);
        Assert.True(draftService.GetDraft(settings, "ORIGINAL") is null);
        Assert.Equal("Original - Copy", txtName.Text);
        Assert.Equal("Name", txtReq.Text);
    }

    public static void CsvParserHandlesMidFieldQuotesAndQuotedTrailingSpaces()
    {
        var path = TestFiles.WriteUtf8(
            "mid_quotes_and_spaces.csv",
            "Item,Code,Email\r\n15\" Monitor,\"ABC \",u1@example.com\r\n27\" Display,\"DEF  \",u2@example.com\r\n");

        var dataSet = new CsvLoader().Load(path, CsvDelimiterMode.Comma);

        Assert.Equal(2, dataSet.Rows.Count);
        Assert.Equal("15\" Monitor", dataSet.Rows[0].Values["Item"]);
        Assert.Equal("ABC ", dataSet.Rows[0].Values["Code"]);
        Assert.Equal("27\" Display", dataSet.Rows[1].Values["Item"]);
        Assert.Equal("DEF  ", dataSet.Rows[1].Values["Code"]);
    }

    public static void RapidTemplateSavesCreateDistinctBackups()
    {
        var templatesDir = TestFiles.CreateDirectory("rapid_templates");
        var backupsDir = TestFiles.CreateDirectory("rapid_backups");
        var store = new TemplateStore(templatesDir, backupsDir);

        for (var i = 1; i <= 5; i++)
        {
            store.Save(new MailTemplate { Name = "Rapid", Subject = $"V{i}", Body = "Body" });
        }

        var backups = store.LoadBackups("Rapid");
        Assert.Equal(4, backups.Count);
    }

    public static void RateLimitsAcrossInterveningInvalidRows()
    {
        using var service = new SendQueueService(new ThrowingLogWriterSmtpStub(), new NoOpSendLogWriter());
        var countdowns = new List<int>();
        service.ProgressChanged += (_, args) =>
        {
            if (args.CountdownSeconds > 0)
            {
                countdowns.Add(args.CountdownSeconds);
            }
        };

        var mails = new[]
        {
            new GeneratedMail { RowNumber = 1, ToAddress = "a@example.com", Subject = "S", Body = "B", IsValid = true },
            new GeneratedMail { RowNumber = 2, ToAddress = "", Subject = "S", Body = "B", IsValid = false, ErrorMessage = "Invalid" },
            new GeneratedMail { RowNumber = 3, ToAddress = "b@example.com", Subject = "S", Body = "B", IsValid = true }
        };

        service.StartAsync(
            mails,
            new SmtpSettings(),
            new SendCampaignInfo(),
            intervalSeconds: 0,
            new SendRateOptions { SameDomainWaitSeconds = 1 },
            SendErrorMode.SkipAndContinue,
            CancellationToken.None).GetAwaiter().GetResult();

        Assert.True(countdowns.Count >= 1);
    }

    public static void HandlesQuotedDisplayNamesAndRejectsMultipleTo()
    {
        Assert.True(CsvMailSender.Utils.EmailValidator.IsValid("\"Yamada, Taro\" <taro@example.com>"));
        Assert.False(CsvMailSender.Utils.EmailValidator.IsValid("a@example.com, b@example.com"));

        var row = new CsvRowData
        {
            RowNumber = 1,
            Values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["Email"] = "to@example.com",
                ["Cc"] = "\"Yamada, Taro\" <taro@example.com>; second@example.com"
            }
        };
        var template = new MailTemplate
        {
            Subject = "Subj",
            Body = "Body",
            CcColumnName = "Cc"
        };

        var mail = new TemplateRenderer().Render(row, template, "Email");
        Assert.True(mail.IsValid, string.Join(" | ", mail.ValidationErrors));
        Assert.Equal(2, mail.CcAddresses.Count);
    }

    public static void PreflightHandlesSyntaxEmptyToAndOkReportClass()
    {
        var dir = TestFiles.CreateDirectory("preflight_fixes");
        var htmlReportPath = Path.Combine(dir, "report.html");
        var emptyToMail = new GeneratedMail
        {
            RowNumber = 1,
            ToAddress = "",
            Subject = "Subj",
            Body = "Body",
            IsValid = false,
            ValidationErrors = ["Invalid email address.", "Template syntax error: [[if:A]] is missing matching [[endif]]."]
        };
        var cleanAttachmentlessMail = new GeneratedMail
        {
            RowNumber = 2,
            ToAddress = "ok@example.com",
            Subject = "Unique Subj",
            Body = "Unique Body",
            IsValid = true
        };

        var preflight = new PreflightCheckService(new SendHistoryStore(dir)).Analyze([emptyToMail, cleanAttachmentlessMail]);
        var row1Categories = preflight.Issues.Where(i => i.RowLabel == "Row 1").Select(i => i.Category).ToArray();

        Assert.Contains("Empty To", row1Categories);
        Assert.False(row1Categories.Contains("Invalid Email"));
        Assert.Contains("Template Syntax Error", row1Categories);

        new PreflightReportExporter().ExportHtml(htmlReportPath, [emptyToMail, cleanAttachmentlessMail], preflight);
        var html = File.ReadAllText(htmlReportPath, Encoding.UTF8);
        Assert.Contains("<tr class=\"ok-row\">", html);
    }

    public static void VerifiesTagAttachmentRateFileQualityAndLocalizedFilter()
    {
        var folder = TestFiles.CreateDirectory("tag_and_selection");
        var csvPath = Path.Combine(folder, "a.csv");
        var attachPath = Path.Combine(folder, "doc.txt");
        File.WriteAllText(attachPath, "ok", Encoding.UTF8);
        File.WriteAllText(csvPath, "Email,Attachment\r\na@example.com,doc.txt\r\n", Encoding.UTF8);

        var loaded = new CsvLoader().LoadFolder(folder, CsvDelimiterMode.Auto);
        var selected = new CsvSelectionService().ApplySourceFileSelection(
            loaded,
            new HashSet<string>([csvPath], StringComparer.OrdinalIgnoreCase));

        Assert.Equal(1, selected.FileQuality.Count);

        var details = new TagDetailsBuilder(new TemplateRenderer()).Build(
            selected,
            "",
            new TagUsageSource("S", "B", "", "", "", "", "Attachment"));
        var attDetail = details.First(d => d.Header == "Attachment");
        Assert.Equal("100%", attDetail.AttachmentExistsRate);

        var invalidMail = new GeneratedMail
        {
            RowNumber = 1,
            ToAddress = "bad",
            IsValid = false,
            ValidationErrors = ["Invalid email address."]
        };
        LocalizationService.SetLanguage("ja");
        try
        {
            var filterService = new MailPreviewFilterService();
            var statusField = new MailPreviewFilterField(MailPreviewFilterKeys.Status, "Status");
            Assert.True(filterService.Matches(invalidMail, statusField, "Contains", "メールアドレスが不正"));
        }
        finally
        {
            LocalizationService.SetLanguage("en");
        }
    }

    public static void ReusesSingleSmtpConnectionAcrossBatchSession()
    {
        using var listener = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, 0);
        listener.Start();
        var port = ((System.Net.IPEndPoint)listener.LocalEndpoint).Port;
        var acceptedConnections = 0;
        var receivedMessages = 0;

        var serverTask = Task.Run(async () =>
        {
            using var client = await listener.AcceptTcpClientAsync();
            Interlocked.Increment(ref acceptedConnections);
            using var stream = client.GetStream();
            using var reader = new StreamReader(stream, Encoding.ASCII);
            using var writer = new StreamWriter(stream, Encoding.ASCII) { AutoFlush = true, NewLine = "\r\n" };

            await writer.WriteLineAsync("220 localhost ESMTP");
            var inData = false;
            while (await reader.ReadLineAsync() is { } line)
            {
                if (inData)
                {
                    if (line == ".")
                    {
                        inData = false;
                        Interlocked.Increment(ref receivedMessages);
                        await writer.WriteLineAsync("250 2.0.0 Queued");
                    }

                    continue;
                }

                if (line.StartsWith("EHLO", StringComparison.OrdinalIgnoreCase) ||
                    line.StartsWith("HELO", StringComparison.OrdinalIgnoreCase))
                {
                    await writer.WriteLineAsync("250 localhost");
                }
                else if (line.StartsWith("MAIL FROM:", StringComparison.OrdinalIgnoreCase) ||
                         line.StartsWith("RCPT TO:", StringComparison.OrdinalIgnoreCase) ||
                         line.StartsWith("RSET", StringComparison.OrdinalIgnoreCase))
                {
                    await writer.WriteLineAsync("250 OK");
                }
                else if (line.StartsWith("DATA", StringComparison.OrdinalIgnoreCase))
                {
                    inData = true;
                    await writer.WriteLineAsync("354 End data with <CR><LF>.<CR><LF>");
                }
                else if (line.StartsWith("QUIT", StringComparison.OrdinalIgnoreCase))
                {
                    await writer.WriteLineAsync("221 Bye");
                    break;
                }
                else
                {
                    await writer.WriteLineAsync("250 OK");
                }
            }
        });

        var sender = new SmtpMailSender();
        var settings = new SmtpSettings
        {
            Host = "127.0.0.1",
            Port = port,
            EncryptionMode = SmtpEncryptionMode.None,
            UseAuthentication = false,
            FromAddress = "Old Name <from@example.com>",
            FromName = "Overridden Sender"
        };

        Task.Run(async () =>
        {
            await using var _ = sender.BeginBatchSession();
            for (var i = 1; i <= 3; i++)
            {
                await sender.SendAsync(
                    settings,
                    new GeneratedMail
                    {
                        RowNumber = i,
                        ToAddress = $"u{i}@example.com",
                        Subject = $"Test {i}",
                        Body = "Hello",
                        IsValid = true
                    },
                    CancellationToken.None);
            }
        }).GetAwaiter().GetResult();

        serverTask.Wait(TimeSpan.FromSeconds(5));
        Assert.Equal(1, acceptedConnections);
        Assert.Equal(3, receivedMessages);
    }

    private sealed class ThrowingSendLogWriter : SendLogWriter
    {
        public override string CreateLogFilePath() => throw new IOException("Disk full");
    }

    private sealed class NoOpSendLogWriter : SendLogWriter
    {
        public override string CreateLogFilePath() => "noop.jsonl";
        public override void WriteHeader(string filePath) { }
        public override void Append(string filePath, SendLogEntry entry, GeneratedMail mail) { }
    }

    private sealed class ThrowingLogWriterSmtpStub : SmtpMailSender
    {
        public override Task SendAsync(SmtpSettings settings, GeneratedMail mail, CancellationToken cancellationToken) => Task.CompletedTask;
    }
}

internal static class AppUpdateServiceTests
{
    public static void ParsesReleasesSelectsAssetAndEnforcesAllowlist()
    {
        Assert.True(AppUpdateService.IsNewerVersion("1.0.4", "v1.0.5"));
        Assert.False(AppUpdateService.IsNewerVersion("1.0.4", "v1.0.4"));
        Assert.False(AppUpdateService.IsNewerVersion("1.0.5", "v1.0.4"));
        Assert.True(AppUpdateService.IsVersionSkipped("v1.0.5", "1.0.5"));
        Assert.False(AppUpdateService.IsVersionSkipped("v1.0.6", "1.0.5"));
        Assert.True(AppUpdateService.ShouldTriggerPeriodicCheck(true, 6, 0, 1000));
        Assert.False(AppUpdateService.ShouldTriggerPeriodicCheck(false, 6, 0, 1000));
        Assert.False(AppUpdateService.ShouldTriggerPeriodicCheck(true, 0, 1000, 999999999));

        Assert.True(AppUpdateService.IsAllowedDownloadUrl("https://github.com/StayHomeLabNet/CsvMail-Sender/releases/download/v1.0.4/CsvMailSender.exe"));
        Assert.True(AppUpdateService.IsAllowedDownloadUrl("https://objects.githubusercontent.com/github-production-release-asset-2e65be/abc"));
        Assert.False(AppUpdateService.IsAllowedDownloadUrl("http://github.com/StayHomeLabNet/CsvMail-Sender/releases/download/v1.0.4/CsvMailSender.exe"));
        Assert.False(AppUpdateService.IsAllowedDownloadUrl("https://github.com/OtherUser/OtherRepo/releases/download/v1.0.4/CsvMailSender.exe"));
        Assert.False(AppUpdateService.IsAllowedDownloadUrl("https://evil.example/CsvMailSender.exe"));
        Assert.Equal("CsvMailSender.exe", AppUpdateService.SanitizeDownloadFileName("https://github.com/StayHomeLabNet/CsvMail-Sender/releases/download/v1.0.4/CsvMailSender.exe?raw=1"));

        var json = """
[
  {
    "tag_name": "v1.0.6-beta.1",
    "prerelease": true,
    "draft": false,
    "html_url": "https://github.com/StayHomeLabNet/CsvMail-Sender/releases/tag/v1.0.6-beta.1",
    "assets": []
  },
  {
    "tag_name": "v1.0.5",
    "name": "v1.0.5",
    "prerelease": false,
    "draft": false,
    "html_url": "https://github.com/StayHomeLabNet/CsvMail-Sender/releases/tag/v1.0.5",
    "body": "Update notes",
    "assets": [
      {
        "name": "CsvMailSender.exe",
        "browser_download_url": "https://github.com/StayHomeLabNet/CsvMail-Sender/releases/download/v1.0.5/CsvMailSender.exe",
        "size": 100,
        "digest": "sha256:aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa"
      },
      {
        "name": "CsvMailSenderARM64.exe",
        "browser_download_url": "https://github.com/StayHomeLabNet/CsvMail-Sender/releases/download/v1.0.5/CsvMailSenderARM64.exe",
        "size": 200,
        "digest": "sha256:bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb"
      }
    ]
  }
]
""";

        var x64Info = AppUpdateService.ParseReleasesJson(json, "1.0.4", System.Runtime.InteropServices.Architecture.X64);
        var armInfo = AppUpdateService.ParseReleasesJson(json, "1.0.4", System.Runtime.InteropServices.Architecture.Arm64);

        Assert.True(x64Info.HasUpdate);
        Assert.Equal("1.0.5", x64Info.LatestVersion);
        Assert.Equal("CsvMailSender.exe", x64Info.PrimaryAsset!.Name);
        Assert.Equal("CsvMailSenderARM64.exe", armInfo.PrimaryAsset!.Name);
    }

    public static void VerifiesSha256AndBlocksBadRedirects()
    {
        var updatesDir = TestFiles.CreateDirectory("app_updates_test");
        var payload = Encoding.UTF8.GetBytes("mock-exe-binary-content");
        var validHash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(payload)).ToLowerInvariant();
        var badHash = new string('0', 64);

        var service = new AppUpdateService(updatesDir, () => new StubHttpHandler(url =>
        {
            if (url.Contains("redirect-evil", StringComparison.Ordinal))
            {
                var redirect = new HttpResponseMessage(System.Net.HttpStatusCode.Found);
                redirect.Headers.Location = new Uri("https://evil.example/payload.exe");
                return redirect;
            }

            return new HttpResponseMessage(System.Net.HttpStatusCode.OK)
            {
                Content = new ByteArrayContent(payload)
            };
        }));

        var validAsset = new AppUpdateAsset(
            "CsvMailSender.exe",
            "https://github.com/StayHomeLabNet/CsvMail-Sender/releases/download/v1.0.5/CsvMailSender.exe",
            payload.Length,
            $"sha256:{validHash}");
        var result = service.DownloadUpdateAsync(validAsset).GetAwaiter().GetResult();

        Assert.True(result.Verified);
        Assert.Equal(validHash, result.Sha256);
        Assert.True(File.Exists(result.FilePath));

        var tamperedAsset = new AppUpdateAsset(
            "CsvMailSender.exe",
            "https://github.com/StayHomeLabNet/CsvMail-Sender/releases/download/v1.0.5/CsvMailSender.exe",
            payload.Length,
            $"sha256:{badHash}");
        Assert.Throws<InvalidOperationException>(() => service.DownloadUpdateAsync(tamperedAsset).GetAwaiter().GetResult());

        var badRedirectAsset = new AppUpdateAsset(
            "CsvMailSender.exe",
            "https://github.com/StayHomeLabNet/CsvMail-Sender/releases/download/v1.0.5/redirect-evil.exe",
            payload.Length,
            null);
        Assert.Throws<InvalidOperationException>(() => service.DownloadUpdateAsync(badRedirectAsset).GetAwaiter().GetResult());

        Assert.Throws<InvalidOperationException>(() => service.ValidateDownloadedUpdatePath(Path.Combine(TestFiles.Root, "outside.exe")));
    }

    public static void BuildsSafeWindowsSelfReplaceScript()
    {
        var scriptWithRestart = AppUpdateService.BuildWindowsSelfReplacePowerShellScript(
            12345,
            @"C:\Users\O'Brien\AppData\Roaming\CsvMailSender\updates\CsvMailSender.exe",
            @"C:\Tools\CsvMailSender.exe",
            relaunch: true);

        Assert.Contains("$pidToWait = 12345", scriptWithRestart);
        Assert.Contains("O''Brien", scriptWithRestart);
        Assert.Contains("Start-Process -FilePath 'C:\\Tools\\CsvMailSender.exe'", scriptWithRestart);

        var scriptNoRestart = AppUpdateService.BuildWindowsSelfReplacePowerShellScript(
            12345,
            @"C:\updates\CsvMailSender.exe",
            @"C:\Tools\CsvMailSender.exe",
            relaunch: false);

        Assert.DoesNotContain("Start-Process", scriptNoRestart, StringComparison.Ordinal);
    }

    public static void UpdateSettingsPersistAndTransfer()
    {
        var dir = TestFiles.CreateDirectory("update_settings_persist");
        var store = new SettingsStore(dir);
        var settings = new AppSettings
        {
            CheckUpdatesOnStartup = false,
            AutoUpdateEnabled = true,
            UpdateCheckIntervalHours = 12,
            SkippedUpdateVersion = "1.0.5",
            LastUpdateCheckUtcMs = 1700000000000
        };

        store.Save(settings);
        var loaded = store.Load();
        Assert.False(loaded.CheckUpdatesOnStartup);
        Assert.True(loaded.AutoUpdateEnabled);
        Assert.Equal(12, loaded.UpdateCheckIntervalHours);
        Assert.Equal("1.0.5", loaded.SkippedUpdateVersion);
        Assert.Equal(1700000000000, loaded.LastUpdateCheckUtcMs);

        var bundlePath = Path.Combine(dir, "bundle.json");
        var transfer = new SettingsTransferService();
        transfer.Export(bundlePath, loaded, []);
        var imported = transfer.Import(bundlePath, new SmtpSettings(), [], string.Empty);

        Assert.False(imported.Settings.CheckUpdatesOnStartup);
        Assert.True(imported.Settings.AutoUpdateEnabled);
        Assert.Equal(12, imported.Settings.UpdateCheckIntervalHours);
        Assert.Equal("1.0.5", imported.Settings.SkippedUpdateVersion);
    }

    private sealed class StubHttpHandler : HttpMessageHandler
    {
        private readonly Func<string, HttpResponseMessage> _responder;

        public StubHttpHandler(Func<string, HttpResponseMessage> responder)
        {
            _responder = responder;
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            return Task.FromResult(_responder(request.RequestUri?.ToString() ?? string.Empty));
        }
    }
}
