using TodayFilesCmdPal;
using Xunit;

namespace TodayFilesCmdPal.Tests;

public class EverythingClientTests
{
    [Fact]
    public void BuildEverythingQuery_DefaultsTo24HoursAndIncludesUserRoots()
    {
        var q = EverythingFilter.BuildEverythingQuery("", "24h");
        Assert.Contains("dm:last24hours", q);
        Assert.Contains("Downloads\\", q);
        Assert.Contains("ext:pdf;png;jpg;jpeg;webp;svg;mp4;mkv;mov;webm;avi", q);
    }

    [Fact]
    public void BuildEverythingQuery_IncludesCustomWatchedRoots()
    {
        var q = EverythingFilter.BuildEverythingQuery("", "24h", [@"C:\dev\", @"G:\", @"H:\", @"B:\"]);
        Assert.Contains("dm:last24hours", q);
        Assert.Contains("\"C:\\dev\\\"", q);
        Assert.Contains("\"G:\\\"", q);
        Assert.Contains("\"H:\\\"", q);
        Assert.Contains("\"B:\\\"", q);
    }

    [Fact]
    public void BuildEverythingQuery_AppliesPdfFilterAndSearchText()
    {
        var q = EverythingFilter.BuildEverythingQuery("duramax", "pdfs");
        Assert.Contains("ext:pdf", q);
        Assert.Contains("dm:last24hours", q);
        Assert.EndsWith("duramax", q);
    }

    [Fact]
    public void ParseJsonResponse_FiltersJunkAndParsesFileTime()
    {
        var fileTime = new DateTime(2026, 12, 27, 9, 0, 0, DateTimeKind.Local).ToFileTime();
        var json = $$"""
        {
          "totalResults": 4,
          "results": [
            {
              "type": "file",
              "name": "Finance_icon.png",
              "path": "C:\\Users\\John\\AppData\\Local\\Microsoft\\Windows\\INetCache",
              "size": "4306",
              "date_modified": "{{fileTime}}"
            },
            {
              "type": "file",
              "name": "abc.tmp.svg",
              "path": "C:\\dev\\temp",
              "size": "512",
              "date_modified": "{{fileTime}}"
            },
            {
              "type": "file",
              "name": "gm_duramax_83_l6p_2027_jd022_v1.pdf",
              "path": "C:\\dev\\carsandtrucks\\vehicles\\gm_duramax_83_l6p_2027",
              "size": "3184937",
              "date_modified": "{{fileTime}}"
            },
            {
              "type": "file",
              "name": "shop_demo.mp4",
              "path": "B:\\Videos\\Clips",
              "size": "15728640",
              "date_modified": "{{fileTime}}"
            }
          ]
        }
        """;

        var items = EverythingFilter.ParseJsonResponse(json);
        Assert.Equal(2, items.Count);

        Assert.Equal("gm_duramax_83_l6p_2027_jd022_v1.pdf", items[0].Name);
        Assert.Equal(MediaKind.Pdf, items[0].Kind);
        Assert.Equal(3184937, items[0].SizeBytes);
        Assert.Equal(2026, items[0].ModifiedLocal.Year);

        Assert.Equal("shop_demo.mp4", items[1].Name);
        Assert.Equal(MediaKind.Video, items[1].Kind);
    }

    [Fact]
    public void ResolveLaunchCommand_RoutesPdfAndImageToChromeAndVideoToVlc()
    {
        var (pdfBin, pdfArgs) = FileLauncher.ResolveLaunchCommand(@"C:\dev\test.pdf", MediaKind.Pdf);
        Assert.Equal(FileLauncher.ChromePath, pdfBin);
        Assert.Equal("\"C:\\dev\\test.pdf\"", pdfArgs);

        var (imgBin, imgArgs) = FileLauncher.ResolveLaunchCommand(@"G:\site.png", MediaKind.Image);
        Assert.Equal(FileLauncher.ChromePath, imgBin);
        Assert.Equal("\"G:\\site.png\"", imgArgs);

        var (vidBin, vidArgs) = FileLauncher.ResolveLaunchCommand(@"B:\clip.mp4", MediaKind.Video);
        Assert.Equal(FileLauncher.VlcPath, vidBin);
        Assert.Equal("\"B:\\clip.mp4\"", vidArgs);
    }

    [Fact]
    public void FormatSize_FormatsHumanReadableUnits()
    {
        Assert.Equal("512 B", EverythingFilter.FormatSize(512));
        Assert.Equal("2 KB", EverythingFilter.FormatSize(2048));
        Assert.Equal("3 MB", EverythingFilter.FormatSize(3 * 1024 * 1024));
    }

    [Fact]
    public void ParseRoots_NormalizesSemicolonSeparatedPaths()
    {
        var roots = EverythingFilter.ParseRoots(@"C:\dev; G:\ ; ""H:\My Drive""");
        Assert.Equal([@"C:\dev\", @"G:\", @"H:\My Drive\"], roots);
    }

    [Fact]
    public void ResolveLaunchCommand_HonorsSystemDefaultSetting()
    {
        var (pdfBin, pdfArgs) = FileLauncher.ResolveLaunchCommand(@"C:\dev\test.pdf", MediaKind.Pdf, pdfImageViewer: "default");
        Assert.Equal(@"C:\dev\test.pdf", pdfBin);
        Assert.Equal(string.Empty, pdfArgs);

        var (vidBin, vidArgs) = FileLauncher.ResolveLaunchCommand(@"B:\clip.mp4", MediaKind.Video, videoPlayer: "default");
        Assert.Equal(@"B:\clip.mp4", vidBin);
        Assert.Equal(string.Empty, vidArgs);
    }
}
