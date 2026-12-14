using PrintStudio.Domain.Common;
namespace PrintStudio.Domain.Orders;

public sealed record ModelFile
{
    public static readonly IReadOnlyList<string> AllowedExtensions = [".stl", ".3mf", ".obj"];

    public string Name { get; }

    public ModelFile(string? name)
    {
        var n = name?.Trim() ?? "";
        if (n.Length is < 5 or > 100)
            throw new DomainException("Назва файлу моделі: від 5 до 100 символів.");
        if (!AllowedExtensions.Contains(Path.GetExtension(n).ToLowerInvariant()))
            throw new DomainException("Підтримуються лише файли .stl, .3mf та .obj.");
        Name = n;
    }

    public override string ToString() => Name;
}
