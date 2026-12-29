namespace DubIKlen.Models;

public sealed class UpdateInfo
{
    public Version Version { get; set; } = new(1, 0, 0);
    public string VersionText { get; set; } = string.Empty;
    public string ReleaseNotes { get; set; } = string.Empty;
    public string DownloadUrl { get; set; } = string.Empty;
    public string AssetName { get; set; } = "dub-i-klen.exe";
}
