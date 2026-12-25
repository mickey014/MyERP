namespace MyERP.Application.ReadModels.Reports;

/// <summary>A generated CSV download: the bytes, content type, and file name.</summary>
public sealed record ReportExportFile(byte[] Content, string ContentType, string FileName);
