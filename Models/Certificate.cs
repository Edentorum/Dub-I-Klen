namespace DubIKlen.Models;

public sealed class Certificate
{
    public int Id { get; set; }
    public int RecordId { get; set; }
    public string Title { get; set; } = string.Empty;
    public byte[] ImageData { get; set; } = Array.Empty<byte>();
    public DateTime ImportedAt { get; set; }
}
