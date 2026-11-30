using BosonZ.Fisica;
using BosonZ.Graficos;
using SkiaSharp;
using static BosonZ.Formatacao.NumeroBr;

namespace BosonZ.Testes;

/// <summary>Carrega a cópia congelada uma vez para todos os testes de resultados.</summary>
public sealed class AnaliseCompartilhada
{
    public Analise Analise { get; } = Analise.Carregar();
}

/// <summary>
/// Os números que o README (e o relatório) afirmam, recalculados a partir da cópia congelada dos dados.
/// Os valores esperados são os da versão em Python (notebook analise.ipynb, tag v1-python). Se uma
/// mudança no código alterar um resultado publicado, estes testes falham e mostram qual.
/// </summary>
public class ResultadosTestes(AnaliseCompartilhada compartilhada) : IClassFixture<AnaliseCompartilhada>
{
    private readonly Analise _a = compartilhada.Analise;

    [Fact]
    public void CemMilColisoes() => Assert.Equal("100.000", Br(_a.Colisoes.Count));

    [Fact]
    public void MassaInvarianteConfereComADoCern()
    {
        Assert.Equal("99,80", Br(_a.PercentualQueBateComCern, 2));
        Assert.Equal(100, _a.PercentualCargasOpostas);
    }

    [Fact]
    public void PicosAparecemNoEspectro()
    {
        // cada pico marcado tem mais colisões que o fundo de pelo menos um dos lados (10% abaixo ou acima)
        foreach (var pico in Analise.Picos)
        {
            var noPico = _a.AlturaDoPico(pico.Massa);
            var aoLado = Math.Min(_a.AlturaDoPico(pico.Massa * 0.9), _a.AlturaDoPico(pico.Massa * 1.1));
            Assert.True(noPico > 1.5 * aoLado, $"{pico.Nome}: {noPico} no pico, {aoLado} ao lado");
        }

        Assert.Equal(_a.Massas.Count(m => m >= 0.3 && m <= 300), _a.ContagemEspectro.Sum());
    }

    [Fact]
    public void MassasDoJpsiEDoUpsilon()
    {
        Assert.Equal("3,0931 ± 0,0004", $"{Br(_a.Jpsi.Massa.Valor, 4)} ± {Br(_a.Jpsi.Massa.Erro, 4)}");
        Assert.Equal("9,443 ± 0,003", $"{Br(_a.Upsilon.Massa.Valor, 3)} ± {Br(_a.Upsilon.Massa.Erro, 3)}");
    }

    [Fact]
    public void BosonZ()
    {
        var z = _a.Z;
        Assert.Equal("90,75 ± 0,04", $"{Br(z.Massa.Valor, 2)} ± {Br(z.Massa.Erro, 2)}");
        Assert.Equal("2,83 ± 0,25", $"{Br(z.LarguraNatural.Valor, 2)} ± {Br(z.LarguraNatural.Erro, 2)}");
        Assert.Equal("1,17 ± 0,13", $"{Br(z.Resolucao.Valor, 2)} ± {Br(z.Resolucao.Erro, 2)}");
        Assert.Equal("5.351", Br(z.Eventos));
        Assert.Equal("5.716", Br(z.Janela.Total));
        Assert.Equal("1,64", Br(z.Ajuste.Qui2Reduzido, 2));
        Assert.Equal(74, z.Ajuste.GrausDeLiberdade);
    }

    [Fact]
    public void ComparacaoComOsValoresOficiais()
    {
        Assert.Equal(["−0,12", "−0,18", "−0,48"], _a.Comparacoes.Select(c => Br(c.Desvio, 2)));

        // README: "0,5% abaixo do valor oficial (91,19 GeV)", "J/ψ e ϒ(1S) a 0,1% e 0,2%"
        Assert.Equal(["0,1", "0,2", "0,5"], _a.Comparacoes.Select(c => Br(Math.Abs(c.Desvio), 1)));
        Assert.Equal("91,19", Br(Constantes.MassaZ, 2));
        Assert.Equal("2,50", Br(Constantes.LarguraZ, 2));
    }

    [Fact]
    public void VidaDoZ()
    {
        Assert.Equal("97", Br(Analise.ZEmProtons));
        Assert.Equal("2,6", Br(Constantes.VidaMediaZ * 1e25, 1));
        Assert.Equal("9", Br(Analise.LuzEmRaiosDoProton));
    }

    [Fact]
    public void RelatorioTrazOsNumerosDoReadme()
    {
        var texto = Relatorio.Texto(_a);
        Assert.Contains("100.000 colisões com dois múons", texto);
        Assert.Contains("J/ψ:   3,0931 ± 0,0004 GeV", texto);
        Assert.Contains("ϒ(1S): 9,443 ± 0,003 GeV", texto);
        Assert.Contains("Massa do Z:            90,75 ± 0,04 GeV", texto);
        Assert.Contains("Largura natural (Γ):   2,83 ± 0,25 GeV", texto);
        Assert.Contains("Vida média do Z: 2,6 × 10⁻²⁵ segundo", texto);
    }

    [Fact]
    public void FigurasSaemNosDoisTemas()
    {
        var pasta = Directory.CreateTempSubdirectory("figuras-").FullName;
        var salvas = Figuras.DesenharTodas(_a, pasta);
        Assert.Equal(4, salvas.Count);
        foreach (var (nome, largura) in new[] { ("espectro", 1536), ("boson-z", 1409) })
        {
            foreach (var tema in new[] { "claro", "escuro" })
            {
                using var imagem = SKBitmap.Decode(Path.Combine(pasta, $"{nome}-{tema}.png"));
                Assert.NotNull(imagem);
                Assert.Equal(largura, imagem.Width);
            }
        }
    }
}
