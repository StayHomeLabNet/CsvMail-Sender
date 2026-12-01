namespace CsvMailSender.Services;

using CsvMailSender.Models;

public enum AppLanguage
{
    English,
    Japanese
}

public static class LocalizationService
{
    private static readonly Dictionary<string, string> JapaneseTexts = new(StringComparer.Ordinal)
    {
        ["File"] = "\u30d5\u30a1\u30a4\u30eb",
        ["Export Settings..."] = "\u8a2d\u5b9a\u3092\u30a8\u30af\u30b9\u30dd\u30fc\u30c8...",
        ["Import Settings..."] = "\u8a2d\u5b9a\u3092\u30a4\u30f3\u30dd\u30fc\u30c8...",
        ["Open Settings File Location"] = "\u8a2d\u5b9a\u30d5\u30a1\u30a4\u30eb\u306e\u5834\u6240\u3092\u958b\u304f",
        ["Exit"] = "\u7d42\u4e86",
        ["View"] = "\u8868\u793a",
        ["Hide Left Panel"] = "\u5de6\u30d1\u30cd\u30eb\u3092\u96a0\u3059",
        ["Show Left Panel"] = "\u5de6\u30d1\u30cd\u30eb\u3092\u8868\u793a",
        ["UI Mode"] = "UI\u30e2\u30fc\u30c9",
        ["Basic"] = "\u57fa\u672c",
        ["Advanced"] = "\u8a73\u7d30",
        ["Send History"] = "\u9001\u4fe1\u5c65\u6b74",
        ["Send Log Settings"] = "\u9001\u4fe1\u30ed\u30b0\u8a2d\u5b9a",
        ["Starting CsvMail Sender..."] = "CsvMail Sender\u3092\u8d77\u52d5\u3057\u3066\u3044\u307e\u3059...",
        ["Preparing main window..."] = "\u30e1\u30a4\u30f3\u753b\u9762\u3092\u6e96\u5099\u3057\u3066\u3044\u307e\u3059...",
        ["Loading settings..."] = "\u8a2d\u5b9a\u3092\u8aad\u307f\u8fbc\u3093\u3067\u3044\u307e\u3059...",
        ["Restoring templates..."] = "\u30c6\u30f3\u30d7\u30ec\u30fc\u30c8\u3092\u5fa9\u5143\u3057\u3066\u3044\u307e\u3059...",
        ["Preparing UI..."] = "UI\u3092\u6e96\u5099\u3057\u3066\u3044\u307e\u3059...",
        ["Applying theme..."] = "\u30c6\u30fc\u30de\u3092\u9069\u7528\u3057\u3066\u3044\u307e\u3059...",
        ["Restoring CSV..."] = "CSV\u3092\u5fa9\u5143\u3057\u3066\u3044\u307e\u3059...",
        ["Ready"] = "\u6e96\u5099\u5b8c\u4e86",
        ["Startup failed"] = "\u8d77\u52d5\u306b\u5931\u6557\u3057\u307e\u3057\u305f",
        ["Settings"] = "\u8a2d\u5b9a",
        ["SMTP Settings"] = "SMTP\u8a2d\u5b9a",
        ["Language"] = "\u8a00\u8a9e",
        ["English"] = "\u82f1\u8a9e",
        ["Japanese"] = "\u65e5\u672c\u8a9e",
        ["Help"] = "\u30d8\u30eb\u30d7",
        ["About"] = "\u3053\u306e\u30a2\u30d7\u30ea\u306b\u3064\u3044\u3066",
        ["CSV and Send Settings"] = "CSV\u3068\u9001\u4fe1\u8a2d\u5b9a",
        ["Template Editor"] = "\u30c6\u30f3\u30d7\u30ec\u30fc\u30c8\u7de8\u96c6",
        ["Load Profile"] = "\u8aad\u307f\u8fbc\u307f\u30d7\u30ed\u30d5\u30a1\u30a4\u30eb",
        ["CSV File"] = "CSV\u30d5\u30a1\u30a4\u30eb",
        ["Delimiter"] = "\u533a\u5207\u308a\u6587\u5b57",
        ["CSV Info"] = "CSV\u60c5\u5831",
        ["Email Column"] = "\u30e1\u30fc\u30eb\u5217",
        ["Folder Watch"] = "\u30d5\u30a9\u30eb\u30c0\u30fc\u76e3\u8996",
        ["CSV Files"] = "CSV\u30d5\u30a1\u30a4\u30eb\u4e00\u89a7",
        ["Interval (sec)"] = "\u9001\u4fe1\u9593\u9694\uff08\u79d2\uff09",
        ["Max / Min"] = "1\u5206\u3042\u305f\u308a\u4e0a\u9650",
        ["Same Domain Wait"] = "\u540c\u4e00\u30c9\u30e1\u30a4\u30f3\u5f85\u6a5f",
        ["On Error"] = "\u30a8\u30e9\u30fc\u6642",
        ["Actions"] = "\u64cd\u4f5c",
        ["Browse"] = "\u53c2\u7167",
        ["Browse Folder"] = "\u30d5\u30a9\u30eb\u30c0\u30fc\u53c2\u7167",
        ["Save Profile"] = "\u30d7\u30ed\u30d5\u30a1\u30a4\u30eb\u4fdd\u5b58",
        ["Delete Profile"] = "\u30d7\u30ed\u30d5\u30a1\u30a4\u30eb\u524a\u9664",
        ["CSV Preview"] = "CSV\u30d7\u30ec\u30d3\u30e5\u30fc",
        ["CSV Folder Quality Check"] = "CSV\u30d5\u30a9\u30eb\u30c0\u30fc\u54c1\u8cea\u30c1\u30a7\u30c3\u30af",
        ["File Name"] = "\u30d5\u30a1\u30a4\u30eb\u540d",
        ["Missing Columns"] = "\u4e0d\u8db3\u5217",
        ["Extra Columns"] = "\u8ffd\u52a0\u5217",
        ["Row Format Issues"] = "\u884c\u30d5\u30a9\u30fc\u30de\u30c3\u30c8\u554f\u984c",
        ["Warnings"] = "\u8b66\u544a",
        ["CSV Load Warning"] = "CSV\u8aad\u307f\u8fbc\u307f\u8b66\u544a",
        ["All CSV files have matching basic structure."] = "\u3059\u3079\u3066\u306eCSV\u30d5\u30a1\u30a4\u30eb\u306e\u57fa\u672c\u69cb\u9020\u306f\u4e00\u81f4\u3057\u3066\u3044\u307e\u3059\u3002",
        ["{0} CSV file(s) need review. Check missing columns, extra columns, row format issues, and email column."] = "{0}\u500b\u306eCSV\u30d5\u30a1\u30a4\u30eb\u306e\u78ba\u8a8d\u304c\u5fc5\u8981\u3067\u3059\u3002\u4e0d\u8db3\u5217\u3001\u8ffd\u52a0\u5217\u3001\u884c\u30d5\u30a9\u30fc\u30de\u30c3\u30c8\u554f\u984c\u3001\u30e1\u30fc\u30eb\u5217\u3092\u78ba\u8a8d\u3057\u3066\u304f\u3060\u3055\u3044\u3002",
        ["Mail Preview"] = "\u30e1\u30fc\u30eb\u30d7\u30ec\u30d3\u30e5\u30fc",
        ["Preflight Check"] = "\u9001\u4fe1\u524d\u30c1\u30a7\u30c3\u30af",
        ["Start Send"] = "\u9001\u4fe1\u958b\u59cb",
        ["Template"] = "\u30c6\u30f3\u30d7\u30ec\u30fc\u30c8",
        ["New"] = "\u65b0\u898f",
        ["Save Template"] = "\u30c6\u30f3\u30d7\u30ec\u30fc\u30c8\u4fdd\u5b58",
        ["Duplicate"] = "\u8907\u88fd",
        ["Delete"] = "\u524a\u9664",
        ["History"] = "\u5c65\u6b74",
        ["Show Details"] = "\u8a73\u7d30\u3092\u8868\u793a",
        ["Hide Details"] = "\u8a73\u7d30\u3092\u96a0\u3059",
        ["Template Name"] = "\u30c6\u30f3\u30d7\u30ec\u30fc\u30c8\u540d",
        ["Subject"] = "\u4ef6\u540d",
        ["CC"] = "CC",
        ["CC Column"] = "CC\u5217",
        ["BCC"] = "BCC",
        ["BCC Column"] = "BCC\u5217",
        ["Body Format"] = "\u672c\u6587\u5f62\u5f0f",
        ["Required Tags"] = "\u5fc5\u9808\u30bf\u30b0",
        ["Attachment Column"] = "\u6dfb\u4ed8\u5217",
        ["Common Attachments"] = "\u5171\u901a\u6dfb\u4ed8",
        ["Add Files"] = "\u30d5\u30a1\u30a4\u30eb\u8ffd\u52a0",
        ["Remove"] = "\u524a\u9664",
        ["Clear"] = "\u30af\u30ea\u30a2",
        ["Body"] = "\u672c\u6587",
        ["Available Tags"] = "\u5229\u7528\u53ef\u80fd\u30bf\u30b0",
        ["Search tags"] = "\u30bf\u30b0\u691c\u7d22",
        ["Name, Company"] = "\u540d\u524d, \u4f1a\u793e\u540d",
        ["Watch folder and auto reload"] = "\u30d5\u30a9\u30eb\u30c0\u30fc\u3092\u76e3\u8996\u3057\u3066\u81ea\u52d5\u518d\u8aad\u307f\u8fbc\u307f",
        ["Tip: Click the separator to hide or show the left panel."] = "\u30d2\u30f3\u30c8: \u30bb\u30d1\u30ec\u30fc\u30bf\u30fc\u3092\u30af\u30ea\u30c3\u30af\u3059\u308b\u3068\u5de6\u30d1\u30cd\u30eb\u306e\u8868\u793a/\u975e\u8868\u793a\u3092\u5207\u308a\u66ff\u3048\u3089\u308c\u307e\u3059\u3002",
        ["Selection and Filters"] = "\u9078\u629e\u3068\u30d5\u30a3\u30eb\u30bf\u30fc",
        ["Filter"] = "\u30d5\u30a3\u30eb\u30bf\u30fc",
        ["Filter value"] = "\u30d5\u30a3\u30eb\u30bf\u30fc\u5024",
        ["Apply Filter"] = "\u30d5\u30a3\u30eb\u30bf\u30fc\u9069\u7528",
        ["Clear Filter"] = "\u30d5\u30a3\u30eb\u30bf\u30fc\u89e3\u9664",
        ["Check Visible"] = "\u8868\u793a\u884c\u3092\u9078\u629e",
        ["Uncheck Visible"] = "\u8868\u793a\u884c\u3092\u89e3\u9664",
        ["Test Selected Row"] = "\u9078\u629e\u884c\u3092\u30c6\u30b9\u30c8\u9001\u4fe1",
        ["Campaign Info"] = "\u30ad\u30e3\u30f3\u30da\u30fc\u30f3\u60c5\u5831",
        ["Schedule Send"] = "\u30b9\u30b1\u30b8\u30e5\u30fc\u30eb\u9001\u4fe1",
        ["Schedule"] = "\u4e88\u7d04",
        ["Close"] = "\u9589\u3058\u308b",
        ["Send Progress"] = "\u9001\u4fe1\u9032\u6357",
        ["Send Results"] = "\u9001\u4fe1\u7d50\u679c",
        ["Pause"] = "\u4e00\u6642\u505c\u6b62",
        ["Resume"] = "\u518d\u958b",
        ["Stop"] = "\u505c\u6b62",
        ["Skip and Continue"] = "\u30b9\u30ad\u30c3\u30d7\u3057\u3066\u7d9a\u884c",
        ["Ask"] = "\u78ba\u8a8d\u3059\u308b",
        ["Retry Failed"] = "\u5931\u6557\u5206\u3092\u518d\u9001",
        ["Export Results"] = "\u7d50\u679c\u3092\u30a8\u30af\u30b9\u30dd\u30fc\u30c8",
        ["Open Log"] = "\u30ed\u30b0\u3092\u958b\u304f",
        ["Sending"] = "\u9001\u4fe1\u4e2d",
        ["Row"] = "\u884c",
        ["To"] = "\u5b9b\u5148",
        ["Status"] = "\u72b6\u614b",
        ["Failure Reason"] = "\u5931\u6557\u7406\u7531",
        ["Send"] = "\u9001\u4fe1",
        ["Final Send Summary"] = "\u9001\u4fe1\u524d\u6700\u7d42\u78ba\u8a8d",
        ["Review this summary before starting the send."] = "\u9001\u4fe1\u958b\u59cb\u524d\u306b\u3053\u306e\u30b5\u30de\u30ea\u30fc\u3092\u78ba\u8a8d\u3057\u3066\u304f\u3060\u3055\u3044\u3002",
        ["Send count"] = "\u9001\u4fe1\u4ef6\u6570",
        ["Error issues"] = "\u30a8\u30e9\u30fc\u4ef6\u6570",
        ["Warning issues"] = "\u8b66\u544a\u4ef6\u6570",
        ["Duplicate issues"] = "\u91cd\u8907\u4ef6\u6570",
        ["No attachments"] = "\u6dfb\u4ed8\u306a\u3057\u4ef6\u6570",
        ["Top domains"] = "\u5b9b\u5148\u30c9\u30e1\u30a4\u30f3\u4e0a\u4f4d",
        ["Cancel"] = "\u30ad\u30e3\u30f3\u30bb\u30eb",
        ["Save"] = "\u4fdd\u5b58",
        ["Save mail body in send history"] = "\u9001\u4fe1\u5c65\u6b74\u306b\u30e1\u30fc\u30eb\u672c\u6587\u3092\u4fdd\u5b58\u3059\u308b",
        ["Save BCC addresses in send history"] = "\u9001\u4fe1\u5c65\u6b74\u306bBCC\u30a2\u30c9\u30ec\u30b9\u3092\u4fdd\u5b58\u3059\u308b",
        ["Save full attachment paths"] = "\u6dfb\u4ed8\u30d5\u30a1\u30a4\u30eb\u306e\u30d5\u30eb\u30d1\u30b9\u3092\u4fdd\u5b58\u3059\u308b",
        ["Save attachment file names when full paths are off"] = "\u30d5\u30eb\u30d1\u30b9\u3092\u4fdd\u5b58\u3057\u306a\u3044\u5834\u5408\u306f\u30d5\u30a1\u30a4\u30eb\u540d\u306e\u307f\u4fdd\u5b58\u3059\u308b",
        ["Automatically delete old send logs"] = "\u53e4\u3044\u9001\u4fe1\u30ed\u30b0\u3092\u81ea\u52d5\u524a\u9664\u3059\u308b",
        ["Retention days"] = "\u4fdd\u6301\u65e5\u6570",
        ["For privacy, mail bodies, BCC addresses, and full attachment paths are not saved by default. History rows without enough content cannot be resent."] = "\u30d7\u30e9\u30a4\u30d0\u30b7\u30fc\u4fdd\u8b77\u306e\u305f\u3081\u3001\u30e1\u30fc\u30eb\u672c\u6587\u3001BCC\u30a2\u30c9\u30ec\u30b9\u3001\u6dfb\u4ed8\u30d5\u30a1\u30a4\u30eb\u306e\u30d5\u30eb\u30d1\u30b9\u306f\u65e2\u5b9a\u3067\u4fdd\u5b58\u3055\u308c\u307e\u305b\u3093\u3002\u5185\u5bb9\u304c\u4e0d\u8db3\u3059\u308b\u5c65\u6b74\u884c\u306f\u518d\u9001\u3067\u304d\u307e\u305b\u3093\u3002",
        ["This log does not contain enough mail content to resend because privacy-safe logging is enabled."] = "\u30d7\u30e9\u30a4\u30d0\u30b7\u30fc\u512a\u5148\u306e\u30ed\u30b0\u8a2d\u5b9a\u304c\u6709\u52b9\u306a\u305f\u3081\u3001\u3053\u306e\u30ed\u30b0\u306b\u306f\u518d\u9001\u306b\u5fc5\u8981\u306a\u30e1\u30fc\u30eb\u5185\u5bb9\u304c\u542b\u307e\u308c\u3066\u3044\u307e\u305b\u3093\u3002",
        ["Test Send"] = "\u30c6\u30b9\u30c8\u9001\u4fe1",
        ["Profile"] = "\u30d7\u30ed\u30d5\u30a1\u30a4\u30eb",
        ["Host"] = "\u30db\u30b9\u30c8",
        ["Port"] = "\u30dd\u30fc\u30c8",
        ["Encryption"] = "\u6697\u53f7\u5316",
        ["Allow invalid server certificate"] = "\u7121\u52b9\u306a\u30b5\u30fc\u30d0\u30fc\u8a3c\u660e\u66f8\u3092\u8a31\u53ef",
        ["Warning: this disables SMTP server certificate validation and can allow interception or impersonation."] = "\u8b66\u544a: SMTP\u30b5\u30fc\u30d0\u30fc\u8a3c\u660e\u66f8\u306e\u691c\u8a3c\u3092\u7121\u52b9\u306b\u3059\u308b\u305f\u3081\u3001\u901a\u4fe1\u306e\u76d7\u8074\u3084\u306a\u308a\u3059\u307e\u3057\u3092\u8a31\u3059\u53ef\u80fd\u6027\u304c\u3042\u308a\u307e\u3059\u3002",
        ["Unsafe SMTP Setting"] = "\u5371\u967a\u306aSMTP\u8a2d\u5b9a",
        ["This setting disables SMTP server certificate validation.\n\nIt can allow interception or impersonation by a third party. Usually you should leave it off.\n\nEnable it anyway?"] = "\u3053\u306e\u8a2d\u5b9a\u306fSMTP\u30b5\u30fc\u30d0\u30fc\u8a3c\u660e\u66f8\u306e\u691c\u8a3c\u3092\u7121\u52b9\u306b\u3057\u307e\u3059\u3002\n\n\u7b2c\u4e09\u8005\u306b\u3088\u308b\u76d7\u8074\u3084\u306a\u308a\u3059\u307e\u3057\u306e\u5371\u967a\u304c\u3042\u308a\u307e\u3059\u3002\u901a\u5e38\u306f\u30aa\u30d5\u306e\u307e\u307e\u306b\u3057\u3066\u304f\u3060\u3055\u3044\u3002\n\n\u305d\u308c\u3067\u3082\u6709\u52b9\u306b\u3057\u307e\u3059\u304b?",
        ["Use Authentication"] = "\u8a8d\u8a3c\u3092\u4f7f\u7528",
        ["User"] = "\u30e6\u30fc\u30b6\u30fc",
        ["Password"] = "\u30d1\u30b9\u30ef\u30fc\u30c9",
        ["Show Password"] = "\u30d1\u30b9\u30ef\u30fc\u30c9\u3092\u8868\u793a",
        ["From Address"] = "\u5dee\u51fa\u4eba\u30a2\u30c9\u30ec\u30b9",
        ["From Name"] = "\u5dee\u51fa\u4eba\u540d",
        ["Test To"] = "\u30c6\u30b9\u30c8\u5b9b\u5148",
        ["Export CSV"] = "CSV\u51fa\u529b",
        ["Export HTML"] = "HTML\u51fa\u529b",
        ["Severity"] = "\u91cd\u8981\u5ea6",
        ["Category"] = "\u30ab\u30c6\u30b4\u30ea",
        ["Rows"] = "\u884c",
        ["Target"] = "\u5bfe\u8c61",
        ["Details"] = "\u8a73\u7d30",
        ["Cause"] = "\u539f\u56e0",
        ["Fix Suggestion"] = "\u4fee\u6b63\u6848",
        ["Contains"] = "\u542b\u3080",
        ["Equals"] = "\u4e00\u81f4",
        ["Starts With"] = "\u524d\u65b9\u4e00\u81f4",
        ["Ends With"] = "\u5f8c\u65b9\u4e00\u81f4",
        ["Is Empty"] = "\u7a7a",
        ["Is Not Empty"] = "\u7a7a\u3067\u306f\u306a\u3044",
        ["Rendered"] = "\u8868\u793a",
        ["Source"] = "\u30bd\u30fc\u30b9",
        ["None"] = "\u306a\u3057",
        ["OK"] = "OK",
        ["Project"] = "\u30d7\u30ed\u30b8\u30a7\u30af\u30c8",
        ["Campaign"] = "\u30ad\u30e3\u30f3\u30da\u30fc\u30f3",
        ["Memo"] = "\u30e1\u30e2",
        ["Progress"] = "\u9032\u6357",
        ["Current"] = "\u73fe\u5728",
        ["Success"] = "\u6210\u529f",
        ["Failed"] = "\u5931\u6557",
        ["Pending"] = "\u5f85\u6a5f",
        ["Next send in"] = "\u6b21\u306e\u9001\u4fe1\u307e\u3067",
        ["Estimated send time"] = "\u9001\u4fe1\u5b8c\u4e86\u307e\u3067\u306e\u76ee\u5b89",
        ["Estimated remaining"] = "\u6b8b\u308a\u6642\u9593\u306e\u76ee\u5b89",
        ["Estimated completion"] = "\u9001\u4fe1\u5b8c\u4e86\u4e88\u5b9a",
        ["Starting send now..."] = "\u9001\u4fe1\u3092\u958b\u59cb\u3057\u307e\u3059...",
        ["No blocking error issues were found in the selected mails."] = "\u9078\u629e\u3055\u308c\u305f\u30e1\u30fc\u30eb\u306b\u9001\u4fe1\u3092\u6b62\u3081\u308b\u30a8\u30e9\u30fc\u306f\u3042\u308a\u307e\u305b\u3093\u3002",
        ["Blocking error issues:"] = "\u9001\u4fe1\u3092\u6b62\u3081\u308b\u30a8\u30e9\u30fc:",
        ["Fix"] = "\u4fee\u6b63",
        ["Review this summary before scheduling the send at"] = "\u30b9\u30b1\u30b8\u30e5\u30fc\u30eb\u9001\u4fe1\u524d\u306b\u3053\u306e\u30b5\u30de\u30ea\u30fc\u3092\u78ba\u8a8d\u3057\u3066\u304f\u3060\u3055\u3044:",
        ["Campaign Info: none"] = "\u30ad\u30e3\u30f3\u30da\u30fc\u30f3\u60c5\u5831: \u306a\u3057",
        ["Body Format"] = "\u672c\u6587\u5f62\u5f0f",
        ["Attachments"] = "\u6dfb\u4ed8",
        ["Invalid Selected"] = "\u7121\u52b9\u306a\u9078\u629e",
        ["Visible"] = "\u8868\u793a",
        ["Selected"] = "\u9078\u629e",
        ["Total"] = "\u5408\u8a08",
        ["All"] = "\u3059\u3079\u3066",
        ["Search"] = "\u691c\u7d22",
        ["Search history"] = "\u5c65\u6b74\u3092\u691c\u7d22",
        ["Timestamp"] = "\u65e5\u6642",
        ["Error"] = "\u30a8\u30e9\u30fc",
        ["Resend Selected"] = "\u9078\u629e\u5206\u3092\u518d\u9001",
        ["Delete Selected"] = "\u9078\u629e\u5206\u3092\u524a\u9664",
        ["Delete All History"] = "\u5c65\u6b74\u3092\u3059\u3079\u3066\u524a\u9664",
        ["No history selected."] = "\u5c65\u6b74\u304c\u9078\u629e\u3055\u308c\u3066\u3044\u307e\u305b\u3093\u3002",
        ["This older log does not contain the mail body, so it can be searched and reviewed but cannot be resent."] = "\u3053\u306e\u53e4\u3044\u30ed\u30b0\u306b\u306f\u30e1\u30fc\u30eb\u672c\u6587\u304c\u542b\u307e\u308c\u3066\u3044\u306a\u3044\u305f\u3081\u3001\u691c\u7d22\u3068\u78ba\u8a8d\u306f\u3067\u304d\u307e\u3059\u304c\u518d\u9001\u306f\u3067\u304d\u307e\u305b\u3093\u3002",
        ["Delete {0} selected history item(s)?"] = "\u9078\u629e\u3057\u305f\u5c65\u6b74 {0} \u4ef6\u3092\u524a\u9664\u3057\u307e\u3059\u304b\uff1f",
        ["Delete all send history?"] = "\u9001\u4fe1\u5c65\u6b74\u3092\u3059\u3079\u3066\u524a\u9664\u3057\u307e\u3059\u304b\uff1f",
        ["Selected history items could not be deleted. Older CSV logs can only be removed with Delete All History."] = "\u9078\u629e\u3057\u305f\u5c65\u6b74\u3092\u524a\u9664\u3067\u304d\u307e\u305b\u3093\u3067\u3057\u305f\u3002\u53e4\u3044CSV\u30ed\u30b0\u306f\u300c\u5c65\u6b74\u3092\u3059\u3079\u3066\u524a\u9664\u300d\u3067\u306e\u307f\u524a\u9664\u3067\u304d\u307e\u3059\u3002",
        ["Choose when the selected mails should start sending."] = "\u9078\u629e\u3055\u308c\u305f\u30e1\u30fc\u30eb\u306e\u9001\u4fe1\u958b\u59cb\u6642\u523b\u3092\u9078\u3093\u3067\u304f\u3060\u3055\u3044\u3002",
        ["The app needs to stay open until the scheduled time. You can still start immediately or cancel while waiting."] = "\u6307\u5b9a\u6642\u523b\u307e\u3067\u30a2\u30d7\u30ea\u3092\u958b\u3044\u3066\u304a\u304f\u5fc5\u8981\u304c\u3042\u308a\u307e\u3059\u3002\u5f85\u6a5f\u4e2d\u3067\u3082\u5373\u6642\u958b\u59cb\u3084\u30ad\u30e3\u30f3\u30bb\u30eb\u304c\u3067\u304d\u307e\u3059\u3002",
        ["Start At"] = "\u958b\u59cb\u6642\u523b",
        ["Waiting To Send"] = "\u9001\u4fe1\u5f85\u6a5f\u4e2d",
        ["Keep this window open until the send starts. You can start immediately or cancel the scheduled send."] = "\u9001\u4fe1\u304c\u958b\u59cb\u3055\u308c\u308b\u307e\u3067\u3053\u306e\u30a6\u30a3\u30f3\u30c9\u30a6\u3092\u958b\u3044\u3066\u304a\u3044\u3066\u304f\u3060\u3055\u3044\u3002\u5373\u6642\u958b\u59cb\u307e\u305f\u306f\u4e88\u7d04\u9001\u4fe1\u306e\u30ad\u30e3\u30f3\u30bb\u30eb\u304c\u3067\u304d\u307e\u3059\u3002",
        ["Start Now"] = "\u4eca\u3059\u3050\u958b\u59cb",
        ["Cancel Schedule"] = "\u4e88\u7d04\u3092\u30ad\u30e3\u30f3\u30bb\u30eb",
        ["Scheduled Start"] = "\u4e88\u7d04\u958b\u59cb",
        ["Time Remaining"] = "\u6b8b\u308a\u6642\u9593",
        ["Save CSV Load Profile"] = "CSV\u8aad\u307f\u8fbc\u307f\u30d7\u30ed\u30d5\u30a1\u30a4\u30eb\u4fdd\u5b58",
        ["Profile Name"] = "\u30d7\u30ed\u30d5\u30a1\u30a4\u30eb\u540d",
        ["Source File"] = "\u30bd\u30fc\u30b9\u30d5\u30a1\u30a4\u30eb",
        ["Folder"] = "\u30d5\u30a9\u30eb\u30c0\u30fc",
        ["Files"] = "\u30d5\u30a1\u30a4\u30eb\u6570",
        ["Columns"] = "\u5217",
        ["Detected"] = "\u691c\u51fa",
        ["Mixed"] = "\u6df7\u5728",
        ["No CSV loaded."] = "CSV\u304c\u8aad\u307f\u8fbc\u307e\u308c\u3066\u3044\u307e\u305b\u3093\u3002",
        ["No matching tags."] = "\u4e00\u81f4\u3059\u308b\u30bf\u30b0\u306f\u3042\u308a\u307e\u305b\u3093\u3002",
        ["Tag"] = "\u30bf\u30b0",
        ["Sample"] = "\u30b5\u30f3\u30d7\u30eb",
        ["Empty %"] = "\u7a7a\u6b04 %",
        ["Email %"] = "\u30e1\u30fc\u30eb %",
        ["Duplicates"] = "\u91cd\u8907",
        ["Attachment Exists %"] = "\u6dfb\u4ed8\u5b58\u5728 %",
        ["Used In"] = "\u4f7f\u7528\u7b87\u6240",
        ["Saved password could not be restored. Please enter it again."] = "\u4fdd\u5b58\u6e08\u307f\u30d1\u30b9\u30ef\u30fc\u30c9\u3092\u5fa9\u5143\u3067\u304d\u307e\u305b\u3093\u3067\u3057\u305f\u3002\u518d\u5165\u529b\u3057\u3066\u304f\u3060\u3055\u3044\u3002",
        ["Restore Selected"] = "\u9078\u629e\u3057\u305f\u5c65\u6b74\u3092\u5fa9\u5143",
        ["Saved Before"] = "\u4fdd\u5b58\u524d\u306e\u65e5\u6642",
        ["Backup File"] = "\u30d0\u30c3\u30af\u30a2\u30c3\u30d7\u30d5\u30a1\u30a4\u30eb",
        ["Backup Preview"] = "\u30d0\u30c3\u30af\u30a2\u30c3\u30d7\u30d7\u30ec\u30d3\u30e5\u30fc",
        ["Current vs Backup"] = "\u73fe\u5728\u7248\u3068\u30d0\u30c3\u30af\u30a2\u30c3\u30d7\u306e\u5dee\u5206",
        ["No backup history for this template yet."] = "\u3053\u306e\u30c6\u30f3\u30d7\u30ec\u30fc\u30c8\u306e\u30d0\u30c3\u30af\u30a2\u30c3\u30d7\u5c65\u6b74\u306f\u307e\u3060\u3042\u308a\u307e\u305b\u3093\u3002",
        ["Sending stopped."] = "\u9001\u4fe1\u3092\u505c\u6b62\u3057\u307e\u3057\u305f\u3002",
        ["Sending completed."] = "\u9001\u4fe1\u304c\u5b8c\u4e86\u3057\u307e\u3057\u305f\u3002",
        ["Send Result"] = "\u9001\u4fe1\u7d50\u679c"
        ,
        ["Please choose a future date and time."] = "\u73fe\u5728\u3088\u308a\u5f8c\u306e\u65e5\u6642\u3092\u9078\u629e\u3057\u3066\u304f\u3060\u3055\u3044\u3002",
        ["CSV Load Profile"] = "CSV\u8aad\u307f\u8fbc\u307f\u30d7\u30ed\u30d5\u30a1\u30a4\u30eb",
        ["Please select a CSV load profile first."] = "\u5148\u306bCSV\u8aad\u307f\u8fbc\u307f\u30d7\u30ed\u30d5\u30a1\u30a4\u30eb\u3092\u9078\u629e\u3057\u3066\u304f\u3060\u3055\u3044\u3002",
        ["Delete CSV load profile '{0}'?"] = "CSV\u8aad\u307f\u8fbc\u307f\u30d7\u30ed\u30d5\u30a1\u30a4\u30eb '{0}' \u3092\u524a\u9664\u3057\u307e\u3059\u304b\uff1f",
        ["Please enter a profile name."] = "\u30d7\u30ed\u30d5\u30a1\u30a4\u30eb\u540d\u3092\u5165\u529b\u3057\u3066\u304f\u3060\u3055\u3044\u3002",
        ["Export Settings"] = "\u8a2d\u5b9a\u306e\u30a8\u30af\u30b9\u30dd\u30fc\u30c8",
        ["Import Settings"] = "\u8a2d\u5b9a\u306e\u30a4\u30f3\u30dd\u30fc\u30c8",
        ["Export Settings Error"] = "\u8a2d\u5b9a\u30a8\u30af\u30b9\u30dd\u30fc\u30c8\u30a8\u30e9\u30fc",
        ["Import Settings Error"] = "\u8a2d\u5b9a\u30a4\u30f3\u30dd\u30fc\u30c8\u30a8\u30e9\u30fc",
        ["Settings and templates were exported. SMTP settings were not included."] = "\u8a2d\u5b9a\u3068\u30c6\u30f3\u30d7\u30ec\u30fc\u30c8\u3092\u30a8\u30af\u30b9\u30dd\u30fc\u30c8\u3057\u307e\u3057\u305f\u3002SMTP\u8a2d\u5b9a\u306f\u542b\u307e\u308c\u3066\u3044\u307e\u305b\u3093\u3002",
        ["Import settings and templates from the selected file? Current templates and non-SMTP settings will be replaced."] = "\u9078\u629e\u3057\u305f\u30d5\u30a1\u30a4\u30eb\u304b\u3089\u8a2d\u5b9a\u3068\u30c6\u30f3\u30d7\u30ec\u30fc\u30c8\u3092\u30a4\u30f3\u30dd\u30fc\u30c8\u3057\u307e\u3059\u304b\uff1f\u73fe\u5728\u306e\u30c6\u30f3\u30d7\u30ec\u30fc\u30c8\u3068SMTP\u4ee5\u5916\u306e\u8a2d\u5b9a\u306f\u7f6e\u304d\u63db\u3048\u3089\u308c\u307e\u3059\u3002",
        ["Settings and templates were imported. SMTP settings were kept on this PC."] = "\u8a2d\u5b9a\u3068\u30c6\u30f3\u30d7\u30ec\u30fc\u30c8\u3092\u30a4\u30f3\u30dd\u30fc\u30c8\u3057\u307e\u3057\u305f\u3002SMTP\u8a2d\u5b9a\u306f\u3053\u306ePC\u306e\u8a2d\u5b9a\u3092\u7dad\u6301\u3057\u307e\u3057\u305f\u3002",
        ["CSV Load Error"] = "CSV\u8aad\u307f\u8fbc\u307f\u30a8\u30e9\u30fc",
        ["Please load a CSV file."] = "CSV\u30d5\u30a1\u30a4\u30eb\u3092\u8aad\u307f\u8fbc\u3093\u3067\u304f\u3060\u3055\u3044\u3002",
        ["Template Duplicate Error"] = "\u30c6\u30f3\u30d7\u30ec\u30fc\u30c8\u8907\u88fd\u30a8\u30e9\u30fc",
        ["Template Save Error"] = "\u30c6\u30f3\u30d7\u30ec\u30fc\u30c8\u4fdd\u5b58\u30a8\u30e9\u30fc",
        ["There is no saved template selected."] = "\u4fdd\u5b58\u6e08\u307f\u306e\u30c6\u30f3\u30d7\u30ec\u30fc\u30c8\u304c\u9078\u629e\u3055\u308c\u3066\u3044\u307e\u305b\u3093\u3002",
        ["Delete template '{0}'?"] = "\u30c6\u30f3\u30d7\u30ec\u30fc\u30c8 '{0}' \u3092\u524a\u9664\u3057\u307e\u3059\u304b\uff1f",
        ["Confirm"] = "\u78ba\u8a8d",
        ["Please select or name a template first."] = "\u5148\u306b\u30c6\u30f3\u30d7\u30ec\u30fc\u30c8\u3092\u9078\u629e\u3059\u308b\u304b\u3001\u540d\u524d\u3092\u5165\u529b\u3057\u3066\u304f\u3060\u3055\u3044\u3002",
        ["Backup restored into the editor. Click Save Template to keep it as the current version."] = "\u30d0\u30c3\u30af\u30a2\u30c3\u30d7\u3092\u30a8\u30c7\u30a3\u30bf\u306b\u5fa9\u5143\u3057\u307e\u3057\u305f\u3002\u73fe\u5728\u7248\u3068\u3057\u3066\u4fdd\u5b58\u3059\u308b\u306b\u306f\u300c\u30c6\u30f3\u30d7\u30ec\u30fc\u30c8\u4fdd\u5b58\u300d\u3092\u62bc\u3057\u3066\u304f\u3060\u3055\u3044\u3002",
        ["Template History"] = "\u30c6\u30f3\u30d7\u30ec\u30fc\u30c8\u5c65\u6b74",
        ["Template History - {0}"] = "\u30c6\u30f3\u30d7\u30ec\u30fc\u30c8\u5c65\u6b74 - {0}",
        ["Backup file could not be loaded."] = "\u30d0\u30c3\u30af\u30a2\u30c3\u30d7\u30d5\u30a1\u30a4\u30eb\u3092\u8aad\u307f\u8fbc\u3081\u307e\u305b\u3093\u3067\u3057\u305f\u3002",
        ["Restore backup from {0}?"] = "{0} \u306e\u30d0\u30c3\u30af\u30a2\u30c3\u30d7\u3092\u5fa9\u5143\u3057\u307e\u3059\u304b\uff1f",
        ["Name"] = "\u540d\u524d",
        ["Attachment settings"] = "\u6dfb\u4ed8\u8a2d\u5b9a",
        ["(empty)"] = "\uff08\u7a7a\uff09",
        ["No Change"] = "\u5909\u66f4\u306a\u3057",
        ["Info"] = "\u60c5\u5831",
        ["Warning"] = "\u8b66\u544a",
        ["Invalid Email"] = "\u4e0d\u6b63\u306a\u30e1\u30fc\u30eb\u30a2\u30c9\u30ec\u30b9",
        ["Empty Subject"] = "\u4ef6\u540d\u304c\u7a7a",
        ["Empty Body"] = "\u672c\u6587\u304c\u7a7a",
        ["Empty Required Tags"] = "\u5fc5\u9808\u30bf\u30b0\u304c\u7a7a",
        ["Unknown Tags"] = "\u672a\u77e5\u306e\u30bf\u30b0",
        ["Missing Attachments"] = "\u6dfb\u4ed8\u30d5\u30a1\u30a4\u30eb\u306a\u3057",
        ["Invalid CC"] = "\u4e0d\u6b63\u306aCC",
        ["Invalid BCC"] = "\u4e0d\u6b63\u306aBCC",
        ["Duplicate Mail"] = "\u91cd\u8907\u30e1\u30fc\u30eb",
        ["Duplicate Email Across CSV"] = "CSV\u9593\u306e\u91cd\u8907\u5b9b\u5148",
        ["Previously Sent Duplicate"] = "\u904e\u53bb\u9001\u4fe1\u6e08\u307f\u306e\u91cd\u8907",
        ["Same Domain Concentration"] = "\u540c\u4e00\u30c9\u30e1\u30a4\u30f3\u96c6\u4e2d",
        ["The To address is invalid."] = "\u5b9b\u5148\u30a2\u30c9\u30ec\u30b9\u304c\u4e0d\u6b63\u3067\u3059\u3002",
        ["Invalid email address."] = "\u30e1\u30fc\u30eb\u30a2\u30c9\u30ec\u30b9\u304c\u4e0d\u6b63\u3067\u3059\u3002",
        ["Subject is empty."] = "\u4ef6\u540d\u304c\u7a7a\u3067\u3059\u3002",
        ["Body is empty."] = "\u672c\u6587\u304c\u7a7a\u3067\u3059\u3002",
        ["The subject is empty."] = "\u4ef6\u540d\u304c\u7a7a\u3067\u3059\u3002",
        ["The body is empty."] = "\u672c\u6587\u304c\u7a7a\u3067\u3059\u3002",
        ["This mail will be sent without attachments."] = "\u3053\u306e\u30e1\u30fc\u30eb\u306f\u6dfb\u4ed8\u306a\u3057\u3067\u9001\u4fe1\u3055\u308c\u307e\u3059\u3002",
        ["Fix the recipient email address in the CSV. Example: user@example.com"] = "CSV\u306e\u5b9b\u5148\u30e1\u30fc\u30eb\u30a2\u30c9\u30ec\u30b9\u3092\u4fee\u6b63\u3057\u3066\u304f\u3060\u3055\u3044\u3002\u4f8b: user@example.com",
        ["Enter a subject in the template, or make sure any subject tags have values in the CSV."] = "\u30c6\u30f3\u30d7\u30ec\u30fc\u30c8\u306b\u4ef6\u540d\u3092\u5165\u529b\u3059\u308b\u304b\u3001\u4ef6\u540d\u5185\u306e\u30bf\u30b0\u306bCSV\u306e\u5024\u304c\u5165\u3063\u3066\u3044\u308b\u304b\u78ba\u8a8d\u3057\u3066\u304f\u3060\u3055\u3044\u3002",
        ["Enter body text in the template, or make sure body tags resolve to non-empty CSV values."] = "\u30c6\u30f3\u30d7\u30ec\u30fc\u30c8\u306b\u672c\u6587\u3092\u5165\u529b\u3059\u308b\u304b\u3001\u672c\u6587\u5185\u306e\u30bf\u30b0\u306bCSV\u306e\u5024\u304c\u5165\u3063\u3066\u3044\u308b\u304b\u78ba\u8a8d\u3057\u3066\u304f\u3060\u3055\u3044\u3002",
        ["No action is needed if attachments are optional. Otherwise add common attachments or an attachment column."] = "\u6dfb\u4ed8\u304c\u4efb\u610f\u306a\u3089\u5bfe\u5fdc\u4e0d\u8981\u3067\u3059\u3002\u5fc5\u8981\u306a\u5834\u5408\u306f\u5171\u901a\u6dfb\u4ed8\u307e\u305f\u306f\u6dfb\u4ed8\u5217\u3092\u8ffd\u52a0\u3057\u3066\u304f\u3060\u3055\u3044\u3002",
        ["Check that each attachment path exists and is accessible from this PC."] = "\u5404\u6dfb\u4ed8\u30d1\u30b9\u304c\u5b58\u5728\u3057\u3001\u3053\u306ePC\u304b\u3089\u30a2\u30af\u30bb\u30b9\u3067\u304d\u308b\u304b\u78ba\u8a8d\u3057\u3066\u304f\u3060\u3055\u3044\u3002",
        ["Fix the CC address format. Separate multiple addresses with comma, semicolon, or new lines."] = "CC\u30a2\u30c9\u30ec\u30b9\u306e\u5f62\u5f0f\u3092\u4fee\u6b63\u3057\u3066\u304f\u3060\u3055\u3044\u3002\u8907\u6570\u306e\u5834\u5408\u306f\u30ab\u30f3\u30de\u3001\u30bb\u30df\u30b3\u30ed\u30f3\u3001\u6539\u884c\u3067\u533a\u5207\u3063\u3066\u304f\u3060\u3055\u3044\u3002",
        ["Fix the BCC address format. Separate multiple addresses with comma, semicolon, or new lines."] = "BCC\u30a2\u30c9\u30ec\u30b9\u306e\u5f62\u5f0f\u3092\u4fee\u6b63\u3057\u3066\u304f\u3060\u3055\u3044\u3002\u8907\u6570\u306e\u5834\u5408\u306f\u30ab\u30f3\u30de\u3001\u30bb\u30df\u30b3\u30ed\u30f3\u3001\u6539\u884c\u3067\u533a\u5207\u3063\u3066\u304f\u3060\u3055\u3044\u3002",
        ["Review whether these rows are intentionally identical. If not, edit the CSV row or template content before sending."] = "\u3053\u308c\u3089\u306e\u884c\u304c\u610f\u56f3\u3057\u3066\u540c\u4e00\u5185\u5bb9\u304b\u78ba\u8a8d\u3057\u3066\u304f\u3060\u3055\u3044\u3002\u610f\u56f3\u3057\u3066\u3044\u306a\u3044\u5834\u5408\u306f\u9001\u4fe1\u524d\u306bCSV\u884c\u307e\u305f\u306f\u30c6\u30f3\u30d7\u30ec\u30fc\u30c8\u3092\u4fee\u6b63\u3057\u3066\u304f\u3060\u3055\u3044\u3002",
        ["Confirm whether the same recipient should receive multiple mails. If not, uncheck one CSV file or remove the duplicate row."] = "\u540c\u3058\u5b9b\u5148\u306b\u8907\u6570\u30e1\u30fc\u30eb\u3092\u9001\u308b\u5fc5\u8981\u304c\u3042\u308b\u304b\u78ba\u8a8d\u3057\u3066\u304f\u3060\u3055\u3044\u3002\u4e0d\u8981\u306a\u5834\u5408\u306fCSV\u306e\u9078\u629e\u3092\u5916\u3059\u304b\u3001\u91cd\u8907\u884c\u3092\u524a\u9664\u3057\u3066\u304f\u3060\u3055\u3044\u3002",
        ["Confirm this is an intentional resend. If not, remove this row or change the template/content."] = "\u610f\u56f3\u3057\u305f\u518d\u9001\u304b\u78ba\u8a8d\u3057\u3066\u304f\u3060\u3055\u3044\u3002\u610f\u56f3\u3057\u3066\u3044\u306a\u3044\u5834\u5408\u306f\u3053\u306e\u884c\u3092\u9664\u5916\u3059\u308b\u304b\u3001\u30c6\u30f3\u30d7\u30ec\u30fc\u30c8/\u5185\u5bb9\u3092\u5909\u66f4\u3057\u3066\u304f\u3060\u3055\u3044\u3002",
        ["Consider using a longer interval, Max / Min limit, or Same Domain Wait to reduce delivery risk."] = "\u914d\u4fe1\u30ea\u30b9\u30af\u3092\u4e0b\u3052\u308b\u305f\u3081\u3001\u9001\u4fe1\u9593\u9694\u3092\u9577\u304f\u3059\u308b\u30011\u5206\u3042\u305f\u308a\u4e0a\u9650\u3001\u307e\u305f\u306f\u540c\u4e00\u30c9\u30e1\u30a4\u30f3\u5f85\u6a5f\u306e\u5229\u7528\u3092\u691c\u8a0e\u3057\u3066\u304f\u3060\u3055\u3044\u3002",
        ["Checked {0} mail(s). No preflight issues were detected."] = "{0}\u4ef6\u306e\u30e1\u30fc\u30eb\u3092\u78ba\u8a8d\u3057\u307e\u3057\u305f\u3002\u9001\u4fe1\u524d\u30c1\u30a7\u30c3\u30af\u306e\u554f\u984c\u306f\u691c\u51fa\u3055\u308c\u307e\u305b\u3093\u3067\u3057\u305f\u3002",
        ["Checked {0} mail(s). Found {1} issue(s). {2}"] = "{0}\u4ef6\u306e\u30e1\u30fc\u30eb\u3092\u78ba\u8a8d\u3057\u307e\u3057\u305f\u3002{1}\u4ef6\u306e\u554f\u984c\u304c\u898b\u3064\u304b\u308a\u307e\u3057\u305f\u3002{2}",
        ["Dry run CSV report exported."] = "\u30c9\u30e9\u30a4\u30e9\u30f3CSV\u30ec\u30dd\u30fc\u30c8\u3092\u51fa\u529b\u3057\u307e\u3057\u305f\u3002",
        ["Dry run HTML report exported."] = "\u30c9\u30e9\u30a4\u30e9\u30f3HTML\u30ec\u30dd\u30fc\u30c8\u3092\u51fa\u529b\u3057\u307e\u3057\u305f\u3002",
        ["Export CSV Error"] = "CSV\u51fa\u529b\u30a8\u30e9\u30fc",
        ["Export HTML Error"] = "HTML\u51fa\u529b\u30a8\u30e9\u30fc",
        ["Please select at least one row to send."] = "\u9001\u4fe1\u3059\u308b\u884c\u30921\u4ef6\u4ee5\u4e0a\u9078\u629e\u3057\u3066\u304f\u3060\u3055\u3044\u3002",
        ["Preview Error"] = "\u30d7\u30ec\u30d3\u30e5\u30fc\u30a8\u30e9\u30fc",
        ["Preflight Check Error"] = "\u9001\u4fe1\u524d\u30c1\u30a7\u30c3\u30af\u30a8\u30e9\u30fc",
        ["Please select a row first."] = "\u5148\u306b\u884c\u3092\u9078\u629e\u3057\u3066\u304f\u3060\u3055\u3044\u3002",
        ["The selected row has validation errors. Resolve them before test sending."] = "\u9078\u629e\u884c\u306b\u691c\u8a3c\u30a8\u30e9\u30fc\u304c\u3042\u308a\u307e\u3059\u3002\u30c6\u30b9\u30c8\u9001\u4fe1\u524d\u306b\u89e3\u6c7a\u3057\u3066\u304f\u3060\u3055\u3044\u3002",
        ["Test mail for row {0} sent to: {1}"] = "{0}\u884c\u76ee\u306e\u30c6\u30b9\u30c8\u30e1\u30fc\u30eb\u3092 {1} \u306b\u9001\u4fe1\u3057\u307e\u3057\u305f\u3002",
        ["Test Selected Row Failed"] = "\u9078\u629e\u884c\u306e\u30c6\u30b9\u30c8\u9001\u4fe1\u5931\u6557",
        ["Please resolve {0} error(s), or uncheck those rows before sending."] = "\u9001\u4fe1\u524d\u306b {0} \u4ef6\u306e\u30a8\u30e9\u30fc\u3092\u89e3\u6c7a\u3059\u308b\u304b\u3001\u5bfe\u8c61\u884c\u306e\u9078\u629e\u3092\u5916\u3057\u3066\u304f\u3060\u3055\u3044\u3002",
        ["Validation"] = "\u691c\u8a3c",
        ["Please check at least one row to send."] = "\u9001\u4fe1\u3059\u308b\u884c\u30921\u4ef6\u4ee5\u4e0a\u9078\u629e\u3057\u3066\u304f\u3060\u3055\u3044\u3002",
        ["There are no failed mails to retry."] = "\u518d\u9001\u3059\u308b\u5931\u6557\u30e1\u30fc\u30eb\u306f\u3042\u308a\u307e\u305b\u3093\u3002",
        ["Results exported."] = "\u7d50\u679c\u3092\u51fa\u529b\u3057\u307e\u3057\u305f\u3002",
        ["Selected history rows do not contain enough data to resend."] = "\u9078\u629e\u3055\u308c\u305f\u5c65\u6b74\u884c\u306b\u306f\u518d\u9001\u306b\u5fc5\u8981\u306a\u30c7\u30fc\u30bf\u304c\u542b\u307e\u308c\u3066\u3044\u307e\u305b\u3093\u3002",
        ["Test mail sent to: {0}"] = "\u30c6\u30b9\u30c8\u30e1\u30fc\u30eb\u3092 {0} \u306b\u9001\u4fe1\u3057\u307e\u3057\u305f\u3002",
        ["SMTP Test Failed"] = "SMTP\u30c6\u30b9\u30c8\u5931\u6557",
        ["SMTP Profiles"] = "SMTP\u30d7\u30ed\u30d5\u30a1\u30a4\u30eb",
        ["At least one SMTP profile is required."] = "SMTP\u30d7\u30ed\u30d5\u30a1\u30a4\u30eb\u306f\u5c11\u306a\u304f\u3068\u30821\u3064\u5fc5\u8981\u3067\u3059\u3002",
        ["Delete SMTP profile '{0}'?"] = "SMTP\u30d7\u30ed\u30d5\u30a1\u30a4\u30eb '{0}' \u3092\u524a\u9664\u3057\u307e\u3059\u304b\uff1f",
        ["Test Send Error"] = "\u30c6\u30b9\u30c8\u9001\u4fe1\u30a8\u30e9\u30fc",
        ["Set Test To or From Address before sending a test email."] = "テストメール送信前に Test To または From Address を設定してください。",
        ["Set Test To or From Address before sending a preview test email."] = "プレビューテスト送信前に Test To または From Address を設定してください。",

        ["Empty To"] = "\u5b9b\u5148\u304c\u7a7a",
        ["The To address is empty."] = "\u5b9b\u5148\u30a2\u30c9\u30ec\u30b9\u304c\u7a7a\u3067\u3059\u3002",
        ["Fill the recipient email address in the CSV before sending."] = "\u9001\u4fe1\u524d\u306bCSV\u306e\u5b9b\u5148\u30e1\u30fc\u30eb\u30a2\u30c9\u30ec\u30b9\u3092\u5165\u529b\u3057\u3066\u304f\u3060\u3055\u3044\u3002",
        ["Template Syntax Error"] = "\u30c6\u30f3\u30d7\u30ec\u30fc\u30c8\u69cb\u6587\u30a8\u30e9\u30fc",
        ["Unsafe Attachment Path"] = "\u5b89\u5168\u3067\u306a\u3044\u6dfb\u4ed8\u30d1\u30b9",
        ["Check [[if:...]], [[else]], [[endif]], and [[tag]] brackets in the template."] = "\u30c6\u30f3\u30d7\u30ec\u30fc\u30c8\u5185\u306e [[if:...]]\u3001[[else]]\u3001[[endif]]\u3001\u304a\u3088\u3073 [[\u30bf\u30b0]] \u306e\u62ec\u5f27\u3092\u78ba\u8a8d\u3057\u3066\u304f\u3060\u3055\u3044\u3002",
        ["Place row attachments inside the CSV folder using a relative path, without '..' or UNC paths."] = "\u884c\u3054\u3068\u306e\u6dfb\u4ed8\u30d5\u30a1\u30a4\u30eb\u306f\u3001'..' \u3084UNC\u30d1\u30b9\u3092\u4f7f\u308f\u305aCSV\u30d5\u30a9\u30eb\u30c0\u30fc\u5185\u306e\u76f8\u5bfe\u30d1\u30b9\u3067\u914d\u7f6e\u3057\u3066\u304f\u3060\u3055\u3044\u3002",
        ["Uncheck or fix the {0} invalid selected row(s) before sending."] = "\u9001\u4fe1\u524d\u306b\u7121\u52b9\u306a\u9078\u629e\u884c\uff08{0}\u4ef6\uff09\u306e\u30c1\u30a7\u30c3\u30af\u3092\u5916\u3059\u304b\u3001\u4fee\u6b63\u3057\u3066\u304f\u3060\u3055\u3044\u3002",
        ["The imported file includes common attachment paths. Clear them for safety? (Choose No to keep the paths)"] = "\u30a4\u30f3\u30dd\u30fc\u30c8\u3059\u308b\u30d5\u30a1\u30a4\u30eb\u306b\u5171\u901a\u6dfb\u4ed8\u30d5\u30a1\u30a4\u30eb\u30d1\u30b9\u304c\u542b\u307e\u308c\u3066\u3044\u307e\u3059\u3002\u5b89\u5168\u306e\u305f\u3081\u30af\u30ea\u30a2\u3057\u307e\u3059\u304b\uff1f\uff08\u30d1\u30b9\u3092\u7dad\u6307\u3059\u308b\u5834\u5408\u306f\u300c\u3044\u3044\u3048\u300d\u3092\u9078\u629e\u3057\u3066\u304f\u3060\u3055\u3044\uff09",



        ["Check for Updates..."] = "アップデートを確認...",
        ["Software Update"] = "ソフトウェアアップデート",
        ["Update Status"] = "更新ステータス",
        ["Release Notes"] = "リリースノート",
        ["Download & Apply"] = "ダウンロードと適用",
        ["Update Settings"] = "アップデート設定",
        ["Check Now"] = "今すぐ確認",
        ["Download Update"] = "アップデートをダウンロード",
        ["Cancel Download"] = "ダウンロード中止",
        ["Update & Restart"] = "今すぐ更新して再起動",
        ["Apply downloaded update when exiting"] = "アプリ終了時にダウンロード済みアップデートを適用する",
        ["Skip This Version"] = "このバージョンをスキップ",
        ["Unskip Version"] = "スキップを解除",
        ["Open Release Page"] = "リリースページを開く",
        ["Open Updates Folder"] = "更新フォルダーを開く",
        ["Check for updates on startup"] = "起動時にアップデートを確認する",
        ["Automatically download updates in background"] = "バックグラウンドでアップデートを自動ダウンロードする",
        ["Check interval"] = "確認間隔",
        ["Startup only"] = "起動時のみ",
        ["Every 1 hour"] = "1時間ごと",
        ["Every 6 hours"] = "6時間ごと",
        ["Every 12 hours"] = "12時間ごと",
        ["Every 24 hours"] = "24時間ごと",
        ["Checking for updates..."] = "アップデートを確認しています...",
        ["Update v{0} is available."] = "新しいバージョン v{0} が利用可能です。",
        ["You are using the latest version (v{0})."] = "最新バージョン (v{0}) を使用しています。",
        ["Update check failed:"] = "アップデート確認に失敗しました:",
        ["Downloaded and verified (SHA-256): {0}"] = "ダウンロード・SHA-256検証完了: {0}",
        ["Downloaded: {0}"] = "ダウンロード完了: {0}",
        ["Download cancelled."] = "ダウンロードを中止しました。",
        ["Download failed:"] = "ダウンロードに失敗しました:",
        ["Download Failed"] = "ダウンロード失敗",
        ["In-place replacement is not available in this run mode."] = "この実行形式ではアプリの自動置き換えが利用できません。",
        ["Opening the updates folder so you can launch the new binary manually."] = "手動で新しい実行ファイルを起動できるよう、更新フォルダーを開きます。",
        ["Update Failed"] = "更新失敗",
        ["Update status: Not checked yet"] = "更新状況: 未確認",
        ["Current version"] = "現在のバージョン",
        ["Latest version"] = "最新バージョン",
        ["Checked"] = "確認日時",
        ["Update available (v{0}) - Skipped"] = "更新あり (v{0}) - スキップ中",
        ["New version available: v{0}"] = "新しいバージョンがあります: v{0}",
        ["Up to date"] = "最新の状態です",
        ["Package"] = "パッケージ",
        ["No Windows binary asset found for this release."] = "このリリースにWindows用バイナリが見つかりません。",
        ["No release notes provided."] = "リリースノートはありません。",
        ["Check & Update"] = "確認・更新",
        ["Dismiss"] = "閉じる",
        ["A new version (v{0}) is available."] = "新しいバージョン (v{0}) が利用可能です。",
        ["Update v{0} is downloaded and ready to install."] = "アップデート v{0} のダウンロードが完了し、更新の準備ができました。"
    };

    public static AppLanguage CurrentLanguage { get; private set; } = AppLanguage.English;

    public static void SetLanguage(string? language)
    {
        CurrentLanguage = string.Equals(language, "ja", StringComparison.OrdinalIgnoreCase) ||
                          string.Equals(language, nameof(AppLanguage.Japanese), StringComparison.OrdinalIgnoreCase)
            ? AppLanguage.Japanese
            : AppLanguage.English;
    }

    public static string LanguageCode => CurrentLanguage == AppLanguage.Japanese ? "ja" : "en";

    public static string T(string text)
    {
        return CurrentLanguage == AppLanguage.Japanese && JapaneseTexts.TryGetValue(text, out var translated)
            ? translated
            : text;
    }

    public static string SendErrorModeText(SendErrorMode mode)
    {
        return T(mode switch
        {
            SendErrorMode.Stop => "Stop",
            SendErrorMode.SkipAndContinue => "Skip and Continue",
            SendErrorMode.Ask => "Ask",
            _ => mode.ToString()
        });
    }

    public static string UserMessage(string text)
    {
        if (CurrentLanguage != AppLanguage.Japanese || string.IsNullOrWhiteSpace(text))
        {
            return text;
        }

        if (JapaneseTexts.TryGetValue(text, out var translated))
        {
            return translated;
        }

        foreach (var (prefix, japanesePrefix) in DynamicMessagePrefixes)
        {
            if (text.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                return japanesePrefix + text[prefix.Length..];
            }
        }

        return text;
    }

    public static string ToEnglish(string text)
    {
        var englishMatch = JapaneseTexts.FirstOrDefault(pair => string.Equals(pair.Value, text, StringComparison.Ordinal));
        return string.IsNullOrEmpty(englishMatch.Key) ? text : englishMatch.Key;
    }

    public static void Apply(Control root)
    {
        ApplyControl(root);
        if (root is Form form && form.MainMenuStrip is not null)
        {
            ApplyToolStrip(form.MainMenuStrip);
        }
    }

    private static void ApplyControl(Control control)
    {
        if (!string.IsNullOrEmpty(control.Text))
        {
            control.Text = TranslateKnownText(control.Text);
        }

        if (control is TextBox textBox && !string.IsNullOrEmpty(textBox.PlaceholderText))
        {
            textBox.PlaceholderText = TranslateKnownText(textBox.PlaceholderText);
        }

        if (control is ComboBox { DataSource: null } comboBox)
        {
            for (var index = 0; index < comboBox.Items.Count; index++)
            {
                if (comboBox.Items[index] is string itemText)
                {
                    comboBox.Items[index] = TranslateKnownText(itemText);
                }
            }
        }

        if (control is DataGridView grid)
        {
            foreach (DataGridViewColumn column in grid.Columns)
            {
                column.HeaderText = TranslateKnownText(column.HeaderText);
            }
        }

        if (control is TabControl tabControl)
        {
            foreach (TabPage page in tabControl.TabPages)
            {
                page.Text = TranslateKnownText(page.Text);
            }
        }

        if (control is ToolStrip toolStrip)
        {
            ApplyToolStrip(toolStrip);
        }

        foreach (Control child in control.Controls)
        {
            ApplyControl(child);
        }
    }

    private static void ApplyToolStrip(ToolStrip toolStrip)
    {
        foreach (ToolStripItem item in toolStrip.Items)
        {
            ApplyToolStripItem(item);
        }
    }

    private static void ApplyToolStripItem(ToolStripItem item)
    {
        if (!string.IsNullOrEmpty(item.Text))
        {
            item.Text = TranslateKnownText(item.Text);
        }

        if (item is ToolStripDropDownItem dropDownItem)
        {
            foreach (ToolStripItem child in dropDownItem.DropDownItems)
            {
                ApplyToolStripItem(child);
            }
        }
    }

    private static string TranslateKnownText(string text)
    {
        if (CurrentLanguage == AppLanguage.English)
        {
            var englishMatch = JapaneseTexts.FirstOrDefault(pair => string.Equals(pair.Value, text, StringComparison.Ordinal));
            return string.IsNullOrEmpty(englishMatch.Key) ? text : englishMatch.Key;
        }

        return JapaneseTexts.TryGetValue(text, out var translated) ? translated : text;
    }

    private static readonly (string English, string Japanese)[] DynamicMessagePrefixes =
    [
        ("Unknown CSV tags:", "\u672a\u77e5\u306eCSV\u30bf\u30b0:"),
        ("Required tag values are empty:", "\u5fc5\u9808\u30bf\u30b0\u306e\u5024\u304c\u7a7a\u3067\u3059:"),
        ("Blocked unsafe attachment path(s):", "\u5b89\u5168\u3067\u306a\u3044\u6dfb\u4ed8\u30d5\u30a1\u30a4\u30eb\u30d1\u30b9\u3092\u30d6\u30ed\u30c3\u30af\u3057\u307e\u3057\u305f:"),
        ("Template syntax error:", "\u30c6\u30f3\u30d7\u30ec\u30fc\u30c8\u69cb\u6587\u30a8\u30e9\u30fc:"),
        ("Attachment files not found:", "\u6dfb\u4ed8\u30d5\u30a1\u30a4\u30eb\u304c\u898b\u3064\u304b\u308a\u307e\u305b\u3093:"),
        ("Invalid CC address(es):", "\u4e0d\u6b63\u306aCC\u30a2\u30c9\u30ec\u30b9:"),
        ("Invalid BCC address(es):", "\u4e0d\u6b63\u306aBCC\u30a2\u30c9\u30ec\u30b9:")
    ];
}
