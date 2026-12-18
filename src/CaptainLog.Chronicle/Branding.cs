namespace CaptainLog.Chronicle;

internal static class Branding
{
    public static readonly byte[] Product = Load("Product.png");
    public static readonly byte[] Developer = Load("Developer.png");

    private static byte[] Load(string name)
    {
        using Stream resource = typeof(Branding).Assembly.GetManifestResourceStream(name)
            ?? throw new InvalidOperationException($"Missing embedded artwork {name}.");
        using MemoryStream buffer = new();
        resource.CopyTo(buffer);
        return buffer.ToArray();
    }

    public static string DataUri(byte[] image) => "data:image/png;base64," + Convert.ToBase64String(image);
}
