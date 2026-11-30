using BosonZ.Dados;
using BosonZ.Fisica;

namespace BosonZ;

/// <summary>Uma partícula marcada no espectro: nome, massa oficial (GeV) e onde escrever o nome (deslocamento em pontos).</summary>
public sealed record PicoMarcado(string Nome, double Massa, (double Dx, double Dy) Deslocamento);

/// <summary>Massa medida comparada à oficial.</summary>
public sealed record Comparacao(string Particula, MassaMedida Medida, double Oficial, int Casas)
{
    /// <summary>Diferença relativa, em %.</summary>
    public double Desvio => 100 * (Medida.Valor - Oficial) / Oficial;
}

/// <summary>
/// A análise inteira, na ordem do texto: dados, massa invariante, espectro, massas do J/ψ e do ϒ,
/// o pico do Z e a comparação com os valores oficiais. Carrega a cópia congelada uma vez e calcula
/// tudo o que a linha de comando, as figuras e os testes usam.
/// </summary>
public sealed class Analise
{
    /// <summary>Picos marcados no espectro, com as massas do Particle Data Group.</summary>
    public static readonly IReadOnlyList<PicoMarcado> Picos =
    [
        new("ρ, ω", 0.780, (-14, 22)),
        new("φ", 1.019, (8, 22)),
        new("J/ψ", 3.097, (-12, 20)),
        new("ψ(2S)", 3.686, (20, 30)),
        new("ϒ(1S, 2S, 3S)", 9.460, (0, 22)),
        new("Z", 91.19, (0, 22)),
    ];

    /// <summary>500 bordas logarítmicas de 0,3 a 300 GeV (499 intervalos).</summary>
    public static readonly double[] BordasEspectro = Histograma.Logspace(0.3, 300, 500);

    public Analise(IReadOnlyList<Colisao> colisoes)
    {
        Colisoes = colisoes;
        Massas = colisoes.Select(MassaInvariante.Calcular).ToArray();

        PercentualQueBateComCern = 100.0 *
            colisoes.Select((c, i) => Math.Abs(Massas[i] - c.MassaCern) < 0.01 ? 1 : 0).Sum() / colisoes.Count;
        PercentualCargasOpostas = 100.0 * colisoes.Count(c => c.Muon1.Q * c.Muon2.Q < 0) / colisoes.Count;

        ContagemEspectro = Histograma.Contar(Massas, BordasEspectro);
        CentrosEspectro = Histograma.CentrosGeometricos(BordasEspectro);

        Jpsi = PicoGaussiano.Ajustar(Massas, 2.8, 3.4, 3.1);
        Upsilon = PicoGaussiano.Ajustar(Massas, 9.0, 9.9, 9.46);
        Z = PicoZ.Ajustar(Massas);

        Comparacoes =
        [
            new("J/ψ", Jpsi.Massa, Constantes.MassaJpsi, 4),
            new("ϒ(1S)", Upsilon.Massa, Constantes.MassaUpsilon1S, 3),
            new("Z", Z.Massa, Constantes.MassaZ, 2),
        ];
    }

    public static Analise Carregar() => new(DadosCern.Carregar());

    // ---------- 1. Dados e 2. massa invariante ----------
    public IReadOnlyList<Colisao> Colisoes { get; }
    public double[] Massas { get; }

    /// <summary>% das colisões em que a massa calculada aqui difere menos de 0,01 GeV da coluna M do CERN.</summary>
    public double PercentualQueBateComCern { get; }

    public double PercentualCargasOpostas { get; }

    // ---------- 3. Espectro ----------
    public int[] ContagemEspectro { get; }
    public double[] CentrosEspectro { get; }

    /// <summary>Maior contagem do espectro a menos de 3% de <paramref name="massa"/>.</summary>
    public int AlturaDoPico(double massa) =>
        Enumerable.Range(0, ContagemEspectro.Length)
            .Where(i => CentrosEspectro[i] > massa * 0.97 && CentrosEspectro[i] < massa * 1.03)
            .Max(i => ContagemEspectro[i]);

    // ---------- 4. Massas do J/ψ e do ϒ(1S) ----------
    public PicoGaussiano Jpsi { get; }
    public PicoGaussiano Upsilon { get; }

    // ---------- 5. Bóson Z ----------
    public PicoZ Z { get; }

    // ---------- 6. Valores oficiais ----------
    public IReadOnlyList<Comparacao> Comparacoes { get; }

    /// <summary>Quantas vezes o Z é mais pesado que o próton.</summary>
    public static double ZEmProtons => Constantes.MassaZ / Constantes.MassaProton;

    /// <summary>Distância percorrida pela luz durante a vida do Z, em % do raio do próton.</summary>
    public static double LuzEmRaiosDoProton => 100 * Constantes.DistanciaDaLuz / Constantes.RaioProton;
}
