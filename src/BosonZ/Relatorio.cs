using System.Globalization;
using System.Text;
using BosonZ.Dados;
using BosonZ.Fisica;
using static BosonZ.Formatacao.NumeroBr;

namespace BosonZ;

/// <summary>Os resultados da análise em texto, na ordem e com os números do README.</summary>
public static class Relatorio
{
    public static void Escrever(Analise a, TextWriter saida)
    {
        Secao(saida, "1. Os dados");
        if (BaixadoEm() is { } data)
        {
            saida.WriteLine($"Dados baixados do CERN Open Data em {data:dd/MM/yyyy}");
        }

        saida.WriteLine($"{Br(a.Colisoes.Count)} colisões com dois múons");

        Secao(saida, "2. A massa invariante");
        saida.WriteLine($"Batem com a coluna M (diferença < 0,01 GeV): {Br(a.PercentualQueBateComCern, 2)}% das colisões");
        saida.WriteLine($"Pares com cargas opostas (+ e −): {Br(a.PercentualCargasOpostas)}%");

        Secao(saida, "3. O espectro");
        Tabela(saida, ["partícula", "massa oficial (GeV)", "colisões no pico"],
            Analise.Picos.Select(p => new[] { p.Nome, Br(p.Massa, 3), Br(a.AlturaDoPico(p.Massa)) }),
            [false, true, true]);

        Secao(saida, "4. Medindo as massas");
        saida.WriteLine($"J/ψ:   {Br(a.Jpsi.Massa.Valor, 4)} ± {Br(a.Jpsi.Massa.Erro, 4)} GeV");
        saida.WriteLine($"ϒ(1S): {Br(a.Upsilon.Massa.Valor, 3)} ± {Br(a.Upsilon.Massa.Erro, 3)} GeV");

        Secao(saida, "5. Zoom no bóson Z");
        var z = a.Z;
        saida.WriteLine($"Massa do Z:            {Br(z.Massa.Valor, 2)} ± {Br(z.Massa.Erro, 2)} GeV");
        saida.WriteLine($"Largura natural (Γ):   {Br(z.LarguraNatural.Valor, 2)} ± {Br(z.LarguraNatural.Erro, 2)} GeV");
        saida.WriteLine($"Resolução do CMS (σ):  {Br(z.Resolucao.Valor, 2)} ± {Br(z.Resolucao.Erro, 2)} GeV");
        saida.WriteLine($"Colisões com Z:        {Br(z.Eventos)} (de {Br(z.Janela.Total)} entre 70 e 110 GeV)");
        saida.WriteLine($"χ² por grau de liberdade: {Br(z.Ajuste.Qui2Reduzido, 2)} " +
                        "(perto de 1 = a curva descreve bem os dados)");

        Secao(saida, "6. Comparando com os valores oficiais");
        Tabela(saida, ["partícula", "massa medida (GeV)", "valor oficial (GeV)", "diferença"],
            a.Comparacoes.Select(c => new[]
            {
                c.Particula, $"{Br(c.Medida.Valor, c.Casas)} ± {Br(c.Medida.Erro, c.Casas)}", Br(c.Oficial, 4),
                $"{Br(c.Desvio, 2)}%",
            }), [false, true, true, true]);
        saida.WriteLine();
        saida.WriteLine($"O Z pesa {Br(Analise.ZEmProtons)} prótons");
        saida.WriteLine($"Vida média do Z: {Br(Constantes.VidaMediaZ * 1e25, 1)} × 10⁻²⁵ segundo");
        saida.WriteLine($"Nesse tempo, a luz percorre só {Br(Analise.LuzEmRaiosDoProton)}% do raio de um próton");
    }

    public static string Texto(Analise a)
    {
        var saida = new StringWriter(CultureInfo.InvariantCulture);
        Escrever(a, saida);
        return saida.ToString();
    }

    private static DateTimeOffset? BaixadoEm()
    {
        try
        {
            return Manifesto.BaixadoEm(DadosCern.Arquivo);
        }
        catch (Exception erro) when (erro is KeyNotFoundException or NullReferenceException or FormatException
                                         or InvalidOperationException)
        {
            return null;
        }
    }

    private static void Secao(TextWriter saida, string titulo)
    {
        saida.WriteLine();
        saida.WriteLine(titulo);
        saida.WriteLine(new string('─', titulo.Length));
    }

    private static void Tabela(TextWriter saida, string[] cabecalho, IEnumerable<string[]> linhas, bool[] aDireita)
    {
        var todas = new List<string[]> { cabecalho };
        todas.AddRange(linhas);
        var larguras = Enumerable.Range(0, cabecalho.Length).Select(c => todas.Max(l => l[c].Length)).ToArray();
        foreach (var linha in todas)
        {
            var texto = new StringBuilder();
            for (var c = 0; c < linha.Length; c++)
            {
                if (c > 0)
                {
                    texto.Append("   ");
                }

                texto.Append(aDireita[c] ? linha[c].PadLeft(larguras[c]) : linha[c].PadRight(larguras[c]));
            }

            saida.WriteLine(texto.ToString().TrimEnd());
        }
    }
}
