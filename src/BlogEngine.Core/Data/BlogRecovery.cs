using BlogEngine.Models;

namespace BlogEngine.Core.Data;

/// <summary>Dati di un blog trovati senza la sua voce nell'elenco dei blog.</summary>
/// <param name="Id">Id del blog (nome della cartella, colonna BlogId).</param>
/// <param name="Items">Post e pagine: il blog che ne ha di più è il principale.</param>
public sealed record OrphanBlogData(Guid Id, int Items);

/// <summary>
/// Elenco dei blog ricostruito dai dati quando manca (file blogs.xml cancellato, tabella Blogs vuota).
/// Senza questa ricostruzione il sito, non trovando blog, ne creerebbe uno nuovo e vuoto con un altro id:
/// post, pagine e impostazioni resterebbero sul disco ma sparirebbero dal sito.
/// Il blog con più contenuti diventa il principale (indirizzo "~/"); gli altri restano disattivati,
/// perché percorso e nome host non si possono ricavare dai dati: vanno controllati nell'amministrazione.
/// </summary>
public static class BlogRecovery
{
    public static IReadOnlyList<Blog> Rebuild(IReadOnlyList<OrphanBlogData> found, DateTime utcNow)
    {
        var ordered = found
            .Where(f => f.Id != Guid.Empty)
            .GroupBy(f => f.Id)
            .Select(g => new OrphanBlogData(g.Key, g.Sum(f => f.Items)))
            .OrderByDescending(f => f.Items)
            .ThenBy(f => f.Id)
            .ToList();

        return ordered.Select((data, index) =>
        {
            var shortId = data.Id.ToString("N")[..8];
            return new Blog
            {
                Id = data.Id,
                Name = index == 0 ? "Primary" : $"Recuperato {shortId}",
                IsPrimary = index == 0,
                IsActive = index == 0,
                VirtualPath = index == 0 ? "~/" : $"~/recuperato-{shortId}/",
                DateCreated = utcNow,
                DateModified = utcNow,
            };
        }).ToList();
    }
}
