using Microsoft.Extensions.AI;

namespace SupportDesk;

public class PolicyStore(
    IEmbeddingGenerator<string, Embedding<float>> embedder,
    IWebHostEnvironment env)
{
    private List<(string Text, float[] Vector)>? _chunks;

    public async Task<List<string>> SearchAsync(string question)
    {
        if (_chunks is null)
        {
            var path = Path.Combine(env.ContentRootPath, "Policies", "returns.txt");
            var text = await File.ReadAllTextAsync(path);

            var parts = text.ReplaceLineEndings("\n")
                .Split("\n\n", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            var vectors = await embedder.GenerateAsync(parts);
            _chunks = parts.Select((p, i) => (p, vectors[i].Vector.ToArray())).ToList();
        }

        var query = (await embedder.GenerateVectorAsync(question)).ToArray();

        return _chunks
            .OrderByDescending(c => Cosine(query, c.Vector))
            .Take(1)
            .Select(c => c.Text)
            .ToList();
    }

    private static double Cosine(float[] a, float[] b)
    {
        double dot = 0, magA = 0, magB = 0;
        for (var i = 0; i < a.Length; i++)
        {
            dot += a[i] * b[i];
            magA += a[i] * a[i];
            magB += b[i] * b[i];
        }
        return dot / (Math.Sqrt(magA) * Math.Sqrt(magB));
    }
}