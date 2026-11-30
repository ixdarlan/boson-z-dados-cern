using System.Globalization;
using System.IO.Compression;

namespace BosonZ.Dados;

/// <summary>
/// Lê o CSV Dimuon_DoubleMu do CERN Open Data. As colunas são procuradas pelo nome no cabeçalho;
/// as que a análise não usa (pt, eta, phi, type) são ignoradas.
/// </summary>
public static class LeitorCsv
{
    private static readonly string[] Colunas =
        ["Run", "Event", "E1", "px1", "py1", "pz1", "Q1", "E2", "px2", "py2", "pz2", "Q2", "M"];

    public static IReadOnlyList<Colisao> LerArquivo(string caminho)
    {
        using var arquivo = File.OpenRead(caminho);
        using Stream entrada = caminho.EndsWith(".gz", StringComparison.OrdinalIgnoreCase)
            ? new GZipStream(arquivo, CompressionMode.Decompress)
            : arquivo;
        using var leitor = new StreamReader(entrada);
        return Ler(leitor);
    }

    public static IReadOnlyList<Colisao> Ler(string texto) => Ler(new StringReader(texto));

    public static IReadOnlyList<Colisao> Ler(TextReader leitor)
    {
        var cabecalho = leitor.ReadLine() ?? throw new FormatException("CSV vazio");
        var nomes = cabecalho.Trim().Split(',');
        var indice = Colunas.ToDictionary(c => c, c =>
        {
            var i = Array.IndexOf(nomes, c);
            return i >= 0 ? i : throw new FormatException($"O CSV não tem a coluna {c}");
        });

        var colisoes = new List<Colisao>(100_000);
        string? linha;
        while ((linha = leitor.ReadLine()) is not null)
        {
            if (linha.Trim().Length == 0)
            {
                continue;
            }

            var campos = linha.Trim().Split(',');
            colisoes.Add(new Colisao(
                long.Parse(campos[indice["Run"]], CultureInfo.InvariantCulture),
                long.Parse(campos[indice["Event"]], CultureInfo.InvariantCulture),
                LerMuon(campos, indice, "1"),
                LerMuon(campos, indice, "2"),
                Numero(campos[indice["M"]])));
        }

        return colisoes;
    }

    private static Muon LerMuon(string[] campos, Dictionary<string, int> indice, string n) =>
        new(Numero(campos[indice["E" + n]]),
            Numero(campos[indice["px" + n]]),
            Numero(campos[indice["py" + n]]),
            Numero(campos[indice["pz" + n]]),
            int.Parse(campos[indice["Q" + n]], CultureInfo.InvariantCulture));

    private static double Numero(string texto) => double.Parse(texto, CultureInfo.InvariantCulture);
}
